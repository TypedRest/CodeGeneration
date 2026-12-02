namespace TypedRest.CodeGeneration;

/// <summary>
/// Merges the variants of a <c>oneOf</c>/<c>anyOf</c> schema into a single object schema, so that target languages
/// without a portable way to express polymorphism can still generate one type holding every variant's properties.
/// </summary>
public sealed class SchemaUnion
{
    /// <summary>
    /// An object schema with the properties of every variant. A property is only required if every variant requires it.
    /// </summary>
    public OpenApiSchema Schema { get; } = new() {Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema>(), Required = new HashSet<string>()};

    /// <summary>
    /// The keys of properties whose type differs between variants. These are replaced with a schema accepting any JSON value.
    /// </summary>
    public IList<string> Conflicts { get; } = [];

    /// <summary>
    /// Indicates whether any union alternative cannot be represented by the merged object type.
    /// </summary>
    public bool HasUnsupportedVariants { get; private set; }

    /// <summary>
    /// The keys of properties that hold the discriminator of a merged union. Their enum of possible values takes
    /// precedence over any other declaration of the same property, e.g. a plain <c>string</c> on the union schema itself.
    /// </summary>
    private readonly HashSet<string> _discriminators = [];

    private SchemaUnion() {}

    /// <summary>
    /// Merges the variants of <paramref name="schema"/> and any unions nested in its <c>allOf</c> sources.
    /// </summary>
    /// <returns>The merged variants; <c>null</c> if <paramref name="schema"/> contains no union that needs merging.</returns>
    public static SchemaUnion? Of(IOpenApiSchema schema)
        => ContainsUnion(schema) ? Normalize(schema, new HashSet<string>()) : null;

    /// <summary>
    /// Indicates whether <paramref name="schema"/> is a union or has one among its inline <c>allOf</c> sources.
    /// Referenced sources are not followed, since they get types of their own. Inline schemas cannot form cycles.
    /// </summary>
    private static bool ContainsUnion(IOpenApiSchema schema)
        => schema.IsUnion() || (schema.AllOf ?? []).Any(x => x.GetReferenceId() == null && ContainsUnion(x));

    private static SchemaUnion Normalize(IOpenApiSchema schema, ISet<string> activeReferences, bool includeAllOfReferences = false)
    {
        var result = new SchemaUnion();
        string? referenceId = schema.GetReferenceId();
        if (referenceId != null && !activeReferences.Add(referenceId)) return result;

        try
        {
            foreach ((string key, var property) in schema.Properties ?? new Dictionary<string, IOpenApiSchema>())
                result.Add(key, property);
            result.Schema.Required!.UnionWith(schema.Required ?? new HashSet<string>());

            foreach (var source in schema.AllOf ?? [])
            {
                if (includeAllOfReferences || source.GetReferenceId() == null)
                    result.MergeConjunctive(Normalize(source, activeReferences, includeAllOfReferences));
            }

            if (schema.IsUnion())
                result.MergeConjunctive(MergeVariants(schema, activeReferences));

            return result;
        }
        finally
        {
            if (referenceId != null) activeReferences.Remove(referenceId);
        }
    }

    private static SchemaUnion MergeVariants(IOpenApiSchema schema, ISet<string> activeReferences)
    {
        var result = new SchemaUnion();
        var variants = schema.GetUnionVariants();
        HashSet<string>? required = null;

        foreach (var variant in variants)
        {
            SchemaUnion normalized;
            if (IsObject(variant))
                normalized = Normalize(variant, activeReferences, includeAllOfReferences: true);
            else
            {
                normalized = new SchemaUnion();
                normalized.HasUnsupportedVariants = true;
            }

            result.MergeProperties(normalized);
            if (required == null)
                required = new HashSet<string>(normalized.Schema.Required!);
            else
                required.IntersectWith(normalized.Schema.Required!);
        }

        result.Schema.Required!.UnionWith(required ?? new HashSet<string>());

        if (schema.Discriminator is {PropertyName: {Length: > 0} discriminator})
        {
            result.SetDiscriminator(discriminator, DiscriminatorSchema(schema, variants.Where(IsObject), discriminator));
            result.Schema.Required!.Add(discriminator);
        }

        return result;
    }

    private void Add(string key, IOpenApiSchema property)
    {
        var properties = Schema.Properties!;
        if (!properties.TryGetValue(key, out var existing))
            properties[key] = property;
        else if (Conflicts.Contains(key))
        {
            if (existing.IsAnyJsonType() && property.IsNullable() && !existing.IsNullable())
                properties[key] = new OpenApiSchema {Type = existing.Type | JsonSchemaType.Null, Description = existing.Description, Deprecated = existing.Deprecated};
        }
        else if (SameType(existing, property))
            properties[key] = MergeCompatible(existing, property);
        else if (MergeEnums(existing, property) is {} merged)
            properties[key] = merged;
        else
        {
            var type = OpenApiSchemaExtensions.AnyJsonType;
            if (existing.IsNullable() || property.IsNullable()) type |= JsonSchemaType.Null;
            properties[key] = new OpenApiSchema {Type = type, Description = existing.Description, Deprecated = existing.Deprecated};
            Conflicts.Add(key);
        }
    }

    private void MergeProperties(SchemaUnion other)
    {
        foreach ((string key, var property) in other.Schema.Properties!)
        {
            if (other._discriminators.Contains(key))
                SetDiscriminator(key, property);
            else if (!_discriminators.Contains(key)) // A discriminator keeps its enum over other declarations of the property
                Add(key, property);
        }

        foreach (string conflict in other.Conflicts)
        {
            if (!Conflicts.Contains(conflict) && !_discriminators.Contains(conflict)) Conflicts.Add(conflict);
        }
        HasUnsupportedVariants |= other.HasUnsupportedVariants;
    }

    /// <summary>
    /// Makes <paramref name="key"/> a discriminator property, replacing any other declaration of it.
    /// Keeps the documentation of the replaced declaration if the discriminator has none of its own.
    /// </summary>
    private void SetDiscriminator(string key, IOpenApiSchema schema)
    {
        var properties = Schema.Properties!;
        if (properties.TryGetValue(key, out var existing) && schema.Description == null && existing.Description != null)
        {
            var copy = Copy(schema);
            copy.Description = existing.Description;
            schema = copy;
        }

        properties[key] = schema;
        _discriminators.Add(key);
        Conflicts.Remove(key);
    }

    private void MergeConjunctive(SchemaUnion other)
    {
        MergeProperties(other);
        Schema.Required!.UnionWith(other.Schema.Required!);
    }

    /// <summary>
    /// Builds a string enum of the values the discriminator may take: the keys of the <c>mapping</c> plus the
    /// component names of any variants the mapping does not cover, which is the implicit mapping the spec defines.
    /// </summary>
    private static OpenApiSchema DiscriminatorSchema(IOpenApiSchema schema, IEnumerable<IOpenApiSchema> variants, string propertyName)
    {
        var mapping = schema.Discriminator?.Mapping ?? new Dictionary<string, OpenApiSchemaReference>();
        var mappedIds = new HashSet<string?>(mapping.Values.Select(x => x.GetReferenceId()));

        var values = mapping.Keys.ToList();
        foreach (var variant in variants)
        {
            // A variant wrapped inline to make it nullable, e.g. anyOf: [{$ref: Cat}, {type: 'null'}], is still named after the component it wraps
            if ((variant.GetReferenceId() ?? variant.GetWrappedSchema()?.GetReferenceId()) is {} id && !mappedIds.Contains(id) && !values.Contains(id))
                values.Add(id);
        }

        string? description = variants.Select(x =>
        {
            var properties = Normalize(x, new HashSet<string>(), includeAllOfReferences: true).Schema.Properties!;
            return properties.TryGetValue(propertyName, out var property) ? property.Description : null;
        }).FirstOrDefault(x => x != null);

        return values.Count == 0
            ? new OpenApiSchema {Type = JsonSchemaType.String, Description = description}
            : new OpenApiSchema {Type = JsonSchemaType.String, Description = description, Enum = values.Select(x => (JsonNode)JsonValue.Create(x)!).ToList()};
    }

    /// <summary>
    /// Indicates whether a variant can contribute properties. Variants with a primitive type cannot be represented by the merged type.
    /// </summary>
    private static bool IsObject(IOpenApiSchema variant)
        => variant.GetTypeIdentifier() is null or "object";

    /// <summary>
    /// Indicates whether two property schemas map to the same type in every target language.
    /// </summary>
    private static bool SameType(IOpenApiSchema a, IOpenApiSchema b)
    {
        if (ReferenceEquals(a, b)) return true;

        a = a.GetWrappedSchema() ?? a;
        b = b.GetWrappedSchema() ?? b;

        if (a.GetReferenceId() is {} idA) return idA == b.GetReferenceId();
        if (b.GetReferenceId() is not null) return false;

        // Inline objects, compositions, unions and enums get a type of their own, so two of them never share one
        if (a.Properties is {Count: > 0} || b.Properties is {Count: > 0}) return false;
        if (a.IsInlineObjectComposition() || b.IsInlineObjectComposition() || a.IsInlineUnion() || b.IsInlineUnion()) return false;
        if (a.Enum is {Count: > 0} || b.Enum is {Count: > 0}) return false;

        if (a.GetTypeIdentifier() != b.GetTypeIdentifier() || a.Format != b.Format) return false;

        return (a.Items, b.Items) switch
        {
            (null, null) => (a.AdditionalProperties, b.AdditionalProperties) switch
            {
                (null, null) => true,
                ({} x, {} y) => SameType(x, y),
                _ => false
            },
            ({} x, {} y) => SameType(x, y),
            _ => false
        };
    }

    /// <summary>
    /// Merges two property schemas for which <see cref="SameType"/> holds. Keeps <paramref name="a"/> with all its
    /// metadata (e.g. <c>deprecated</c>), only widening it to accept <c>null</c> if <paramref name="b"/> does.
    /// </summary>
    private static IOpenApiSchema MergeCompatible(IOpenApiSchema a, IOpenApiSchema b)
    {
        bool nullable = a.IsNullable() || b.IsNullable();
        var aTarget = a.GetWrappedSchema() ?? a;
        var bTarget = b.GetWrappedSchema() ?? b;

        if (aTarget.GetReferenceId() is {} id && id == bTarget.GetReferenceId())
        {
            if (nullable == a.IsNullable()) return a;

            // A reference cannot carry null itself, so wrap it, keeping the documentation of the original property
            return new OpenApiSchema
            {
                OneOf = [aTarget, new OpenApiSchema {Type = JsonSchemaType.Null}],
                Description = a.Description ?? b.Description,
                Deprecated = a.Deprecated
            };
        }

        IOpenApiSchema? items = a.Items is {} aItems && b.Items is {} bItems
            ? MergeCompatible(aItems, bItems)
            : a.Items;
        IOpenApiSchema? additionalProperties = a.AdditionalProperties is {} aValues && b.AdditionalProperties is {} bValues
            ? MergeCompatible(aValues, bValues)
            : a.AdditionalProperties;

        bool nestedChanged = !ReferenceEquals(items, a.Items) || !ReferenceEquals(additionalProperties, a.AdditionalProperties);
        if (!nestedChanged && nullable == a.IsNullable()) return a;

        var merged = Copy(a);
        if (nullable && merged.Type is {} type) merged.Type = type | JsonSchemaType.Null;
        merged.Description ??= b.Description;
        merged.Items = items;
        merged.AdditionalProperties = additionalProperties;
        return merged;
    }

    /// <summary>
    /// Creates a copy of <paramref name="schema"/> that can be modified without affecting the original.
    /// </summary>
    private static OpenApiSchema Copy(IOpenApiSchema schema)
        => schema is OpenApiSchema concrete
            ? (OpenApiSchema)concrete.CreateShallowCopy()
            : new OpenApiSchema {Type = schema.Type, Format = schema.Format, Description = schema.Description, Deprecated = schema.Deprecated, Enum = schema.Enum?.ToList(), Items = schema.Items, AdditionalProperties = schema.AdditionalProperties};

    /// <summary>
    /// Merges two inline enums of the same type, e.g. a <c>kind</c> property that is <c>[cat]</c> in one variant and <c>[dog]</c> in another.
    /// </summary>
    /// <remarks>Either enum may be wrapped to make it nullable, e.g. <c>anyOf: [{type: string, enum: [cat]}, {type: 'null'}]</c>.</remarks>
    /// <returns>An enum with the values of both; <c>null</c> if they are not both inline enums of the same type.</returns>
    private static OpenApiSchema? MergeEnums(IOpenApiSchema a, IOpenApiSchema b)
    {
        var aTarget = a.GetInlineWrappedSchema() ?? a;
        var bTarget = b.GetInlineWrappedSchema() ?? b;
        if (!aTarget.IsInlineEnum() || !bTarget.IsInlineEnum() || aTarget.GetTypeIdentifier() != bTarget.GetTypeIdentifier()) return null;

        var values = new List<JsonNode>();
        var seen = new HashSet<string>();
        foreach (var value in aTarget.Enum!.Concat(bTarget.Enum!))
        {
            if (seen.Add(value.ToJsonString())) values.Add(value);
        }

        var merged = Copy(aTarget);
        if ((a.IsNullable() || b.IsNullable()) && merged.Type is {} type) merged.Type = type | JsonSchemaType.Null;
        merged.Description = a.Description ?? aTarget.Description ?? b.Description ?? bTarget.Description;
        merged.Deprecated = a.Deprecated || aTarget.Deprecated;
        merged.Enum = values;
        return merged;
    }
}
