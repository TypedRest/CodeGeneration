using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.TypeScript.Model;

namespace TypedRest.CodeGeneration.TypeScript.Dtos;

/// <summary>
/// Builds a TypeScript interface for an object schema.
/// </summary>
/// <inheritdoc cref="DtoBuilder"/>
public class DtoInterfaceBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
    : DtoBuilder(key, schema, naming, typeNames)
{
    /// <summary>
    /// The properties of this type, including any merged in from inline <c>allOf</c> schemas.
    /// </summary>
    protected readonly IReadOnlyDictionary<string, IOpenApiSchema> Properties = GetProperties(schema);

    /// <summary>
    /// The keys of the required properties, including any from inline <c>allOf</c> schemas.
    /// </summary>
    protected readonly ICollection<string> RequiredProperties = GetRequiredProperties(schema);

    /// <inheritdoc/>
    protected override ITsType BuildTypeInner()
    {
        var type = new TsInterface(Identifier);

        var union = SchemaUnion.Of(Schema);
        foreach (string conflict in union?.Conflicts ?? [])
            Log.Report(DtoMessages.UnionPropertyConflict(Identifier.Name, conflict));
        if (union?.HasUnsupportedVariants == true)
            Log.Report(DtoMessages.UnsupportedUnionVariants(Identifier.Name));

        // Unlike C# classes, TypeScript interfaces can extend more than one type
        foreach (var baseSchema in GetBaseSchemas(Schema))
            type.BaseTypes.Add(Naming.DtoType(baseSchema.GetReferenceId()!));

        foreach ((string propKey, var propSchema) in Properties)
            type.Properties.Add(BuildProperty(propKey, propSchema));

        return type;
    }

    /// <summary>
    /// Returns the <c>allOf</c> entries that reference another schema and therefore become base types.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetBaseSchemas(IOpenApiSchema schema)
        => (schema.AllOf ?? []).Where(x => x.GetReferenceId() is {Length: > 0});

    /// <summary>
    /// Returns the schemas contributing properties to this type: the schema itself, every inline <c>allOf</c> entry
    /// and the merged <c>oneOf</c>/<c>anyOf</c> variants. Referenced <c>allOf</c> entries contribute through <c>extends</c> instead.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetSources(IOpenApiSchema schema)
    {
        yield return schema;

        foreach (var source in schema.AllOf ?? [])
        {
            if (source.GetReferenceId() is not {Length: > 0}) yield return source;
        }

        if (SchemaUnion.Of(schema) is {} union) yield return union.Schema;
    }

    private static IReadOnlyDictionary<string, IOpenApiSchema> GetProperties(IOpenApiSchema schema)
    {
        var result = new Dictionary<string, IOpenApiSchema>();
        foreach (var source in GetSources(schema))
        {
            foreach ((string key, var value) in source.Properties ?? new Dictionary<string, IOpenApiSchema>())
                result[key] = value;
        }
        return result;
    }

    private static ICollection<string> GetRequiredProperties(IOpenApiSchema schema)
        => new HashSet<string>(GetSources(schema).SelectMany(x => x.Required ?? new HashSet<string>()));

    /// <summary>
    /// Builds a property, keeping the exact key used on the wire as its name.
    /// </summary>
    protected virtual TsProperty BuildProperty(string key, IOpenApiSchema? schema)
    {
        var type = GetPropertyType(Words.ToPascalCase(key), schema);
        if (schema.IsNullable()) type = type.ToNullable();

        return new TsProperty(key, type)
        {
            // Absent and null are distinct in TypeScript, so "not required" and "nullable" stay separate
            Optional = !RequiredProperties.Contains(key),
            Summary = schema?.Description,
            Deprecated = schema is {Deprecated: true}
        };
    }

    private TsIdentifier GetPropertyType(string nameHint, IOpenApiSchema? schema)
    {
        if (schema == null) return Naming.TypeFor(schema);

        // A oneOf/anyOf wrapping an inline schema, e.g. a nullable inline enum, gets the type of what it wraps
        if (schema.GetInlineWrappedSchema() is {} wrapped)
        {
            var wrappedType = GetPropertyType(nameHint, wrapped);
            return schema.IsNullable() ? wrappedType.ToNullable() : wrappedType;
        }

        // Inline enum
        if (schema.IsInlineEnum())
            return AddChildType(new DtoEnumBuilder(ChildKey(nameHint), schema, Naming, TypeNames));

        // Inline object, inline allOf composition, or inline oneOf/anyOf whose variants get merged into one interface
        if (schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineUnion())
            return AddChildType(new DtoInterfaceBuilder(ChildKey(nameHint), schema, Naming, TypeNames));

        // Array of inline enums/objects
        if (schema.Is(JsonSchemaType.Array) && schema.Items is {} items && NeedsChildType(items))
            return TsIdentifier.ArrayOf(GetPropertyType(nameHint.Depluralize(), items));

        // Record of inline enums/objects
        if (schema.AdditionalProperties is {} values && NeedsChildType(values))
            return TsIdentifier.RecordOf(TsIdentifier.String, GetPropertyType(nameHint, values));

        return Naming.TypeFor(schema);
    }

    /// <summary>
    /// Indicates whether a schema is inlined rather than referenced and therefore needs a type generated for it.
    /// </summary>
    private static bool NeedsChildType(IOpenApiSchema schema)
        => schema.IsInlineEnum() || schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineUnion()
        || (schema.GetInlineWrappedSchema() is {} wrapped && NeedsChildType(wrapped));

    /// <summary>
    /// Prefixes a child type's key with this type's name, so that e.g. two interfaces with an inline
    /// <c>status</c> enum do not both generate a type called <c>Status</c>.
    /// </summary>
    private string ChildKey(string nameHint)
        => Identifier.Name + nameHint;

    private TsIdentifier AddChildType(DtoBuilder builder)
    {
        builder.Log = Log;
        var types = builder.BuildTypes().ToList();
        ChildTypes.AddRange(types);
        return types[0].Identifier;
    }
}
