namespace TypedRest.CodeGeneration;

/// <summary>
/// Provides extension methods for <see cref="IOpenApiSchema"/>s.
/// </summary>
public static class OpenApiSchemaExtensions
{
    private static readonly string[] ComponentPrefixes = ["#/components/schemas/", "#/definitions/"];

    /// <summary>
    /// Every non-null JSON value type. A schema with this type accepts any JSON value (see <see cref="IsAnyJsonType"/>).
    /// </summary>
    public const JsonSchemaType AnyJsonType = JsonSchemaType.Boolean | JsonSchemaType.Integer | JsonSchemaType.Number
                                            | JsonSchemaType.String | JsonSchemaType.Object | JsonSchemaType.Array;

    /// <summary>
    /// Extracts the component name from a local schema <c>$ref</c> (OpenAPI 3.x or Swagger 2.0 style).
    /// </summary>
    /// <returns>The name of the component; <c>null</c> if <paramref name="reference"/> does not point to a local schema component.</returns>
    public static string? TryGetComponentId(string reference)
    {
        foreach (string prefix in ComponentPrefixes)
        {
            if (reference.StartsWith(prefix, StringComparison.Ordinal))
                return reference.Substring(prefix.Length);
        }
        return null;
    }

    extension(IOpenApiSchema? schema)
    {
        /// <summary>
        /// Indicates whether the <paramref name="schema"/> has the specified <paramref name="type"/>, ignoring whether <c>null</c> is also allowed.
        /// </summary>
        public bool Is(JsonSchemaType type)
            => schema?.Type is {} schemaType && (schemaType & ~JsonSchemaType.Null) == type;

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> allows <c>null</c> values (<c>nullable: true</c> in OpenAPI 3.0, <c>type: [..., "null"]</c> in OpenAPI 3.1+).
        /// </summary>
        public bool IsNullable()
        {
            if (schema?.Type is {} schemaType)
                return schemaType.HasFlag(JsonSchemaType.Null);

            return (schema?.OneOf ?? []).Concat(schema?.AnyOf ?? []).Any(x => x.Type == JsonSchemaType.Null);
        }

        /// <summary>
        /// Indicates whether the schema accepts any non-null JSON value type.
        /// </summary>
        public bool IsAnyJsonType()
            => schema?.Type is {} schemaType && (schemaType & ~JsonSchemaType.Null) == AnyJsonType;

        /// <summary>
        /// Indicates whether the schema accepts more than one non-null JSON value type, e.g. <c>type: [string, integer]</c>,
        /// and is therefore best represented as an untyped JSON value. Includes <see cref="IsAnyJsonType"/>.
        /// </summary>
        /// <remarks>The OpenAPI reader also turns a <c>oneOf</c>/<c>anyOf</c> of plain types, e.g. <c>oneOf: [{type: string}, {type: integer}]</c>, into such a type.</remarks>
        public bool IsMultiType()
        {
            if (schema?.Type is not {} schemaType) return false;
            int types = (int)(schemaType & ~JsonSchemaType.Null);
            return (types & (types - 1)) != 0; // More than one bit set
        }

        /// <summary>
        /// Gets the name of the schema component the <paramref name="schema"/> refers to, if it is a reference.
        /// </summary>
        public string? GetReferenceId()
            => (schema as OpenApiSchemaReference)?.Reference.Id;

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is a reference to an enum component, which gets a type of its own
        /// rather than being mapped to the primitive type it is based on.
        /// </summary>
        public bool IsEnumReference()
            => schema.GetReferenceId() is {Length: > 0}
            && schema!.GetComponentTypeSchema() is {Enum.Count: > 0} target
            && target.GetTypeIdentifier() is "string" or "integer";

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is a <c>oneOf</c>/<c>anyOf</c> of multiple values that cannot be merged into an
        /// object type, e.g. <c>oneOf: [{type: string}, {type: integer}]</c>, and is therefore best represented as an untyped JSON value.
        /// </summary>
        public bool IsScalarUnion()
            => schema is {Type: null or JsonSchemaType.Null, Properties: not {Count: > 0}, AllOf: not {Count: > 0}}
            && schema.GetUnionVariants() is {Count: > 0} variants
            && schema.GetSingleUnionVariant() == null
            && !variants.Any(x => x.IsObjectVariant());

        /// <summary>
        /// Gets the <c>type</c> of the <paramref name="schema"/> as a single identifier (e.g. <c>string</c>), ignoring whether <c>null</c> is also allowed.
        /// </summary>
        /// <returns>The identifier; <c>null</c> if the type is not set or is a combination of multiple types.</returns>
        public string? GetTypeIdentifier()
            => schema?.Type is {} schemaType
                ? (schemaType & ~JsonSchemaType.Null) switch
                {
                    JsonSchemaType.Boolean => "boolean",
                    JsonSchemaType.Integer => "integer",
                    JsonSchemaType.Number => "number",
                    JsonSchemaType.String => "string",
                    JsonSchemaType.Object => "object",
                    JsonSchemaType.Array => "array",
                    _ => null
                }
                : null;
    }

    extension(IOpenApiSchema schema)
    {
        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is a string or integer enum defined inline rather than referenced from a component.
        /// </summary>
        public bool IsInlineEnum()
            => schema is not OpenApiSchemaReference
            && (schema.Is(JsonSchemaType.String) || schema.Is(JsonSchemaType.Integer))
            && schema.Enum is {Count: > 0};

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is an object with properties defined inline rather than referenced from a component.
        /// </summary>
        public bool IsInlineObject()
            => schema is not OpenApiSchemaReference && schema.Properties is {Count: > 0};

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is an inline <c>allOf</c> composition of object schemas.
        /// </summary>
        public bool IsInlineObjectComposition()
            => schema is not OpenApiSchemaReference
            && schema.GetTypeIdentifier() is null or "object"
            && schema.AllOf is {Count: > 0} allOf
            && allOf.Any(x => x.GetTypeIdentifier() is null or "object")
            && schema.GetAllOfReference() == null;

        /// <summary>
        /// Returns the <c>oneOf</c> and <c>anyOf</c> entries of the <paramref name="schema"/>, leaving out <c>{type: null}</c>
        /// entries, which only make the value nullable.
        /// </summary>
        public IReadOnlyList<IOpenApiSchema> GetUnionVariants()
            => (schema.OneOf ?? []).Concat(schema.AnyOf ?? [])
                                   .Where(x => x.Type != JsonSchemaType.Null)
                                   .ToList();

        /// <summary>
        /// Returns the only variant of a <c>oneOf</c>/<c>anyOf</c> that is a <c>$ref</c> or a primitive type, an idiom for a
        /// nullable or documented value (e.g. <c>anyOf: [{type: string}, {type: 'null'}]</c>) that is best treated as the variant itself.
        /// </summary>
        /// <returns>The variant; <c>null</c> if the <paramref name="schema"/> is not such a union.</returns>
        public IOpenApiSchema? GetSingleUnionVariant()
        {
            if (schema.Properties is {Count: > 0} || schema.AllOf is {Count: > 0}) return null;

            var variants = schema.GetUnionVariants();
            if (variants.Count != 1) return null;

            var variant = variants[0];
            if (variant.GetReferenceId() is {Length: > 0}) return variant;

            // A primitive only stands in for the union if the union does not constrain the type itself (e.g. type: string, oneOf: [{format: date}, ...])
            bool hasOwnType = schema.Type is {} type && (type & ~JsonSchemaType.Null) != 0;
            return !hasOwnType && variant.GetTypeIdentifier() is "string" or "integer" or "number" or "boolean" or "array"
                ? variant
                : null;
        }

        /// <summary>
        /// Indicates whether the <paramref name="schema"/>, as a <c>oneOf</c>/<c>anyOf</c> variant, can contribute properties to a merged object type.
        /// </summary>
        /// <remarks>
        /// A schema without a type of its own only counts if it wraps an object, e.g. <c>anyOf: [{$ref: Pet}, {type: 'null'}]</c>,
        /// or has an object among its own variants. One wrapping a primitive or a union of primitives does not, inline or as a component.
        /// </remarks>
        public bool IsObjectVariant()
            => IsObjectVariantCore(schema, new HashSet<string>());

        /// <summary>
        /// Returns the only entry of an inline <c>allOf</c> with a single <c>$ref</c> and nothing else, an idiom for a
        /// documented reference that is best treated as the reference itself.
        /// </summary>
        /// <returns>The reference; <c>null</c> if the <paramref name="schema"/> is not such a composition.</returns>
        public IOpenApiSchema? GetAllOfReference()
        {
            if (schema is OpenApiSchemaReference || schema.Properties is {Count: > 0} || schema.GetUnionVariants().Count != 0) return null;

            return schema.AllOf is {Count: 1} allOf && allOf[0].GetReferenceId() is {Length: > 0}
                ? allOf[0]
                : null;
        }

        /// <summary>
        /// Returns the schema wrapped by a single-variant <c>oneOf</c>/<c>anyOf</c> (see <see cref="GetSingleUnionVariant"/>)
        /// or single-<c>$ref</c> <c>allOf</c> (see <see cref="GetAllOfReference"/>).
        /// </summary>
        /// <returns>The wrapped schema; <c>null</c> if the <paramref name="schema"/> does not just wrap another one.</returns>
        public IOpenApiSchema? GetWrappedSchema()
            => schema.GetSingleUnionVariant() is {} variant
                ? schema is OpenApiSchemaReference && variant.IsInlineEnum() ? null : variant
                : schema.GetAllOfReference();

        /// <summary>
        /// Returns the schema to generate the type of a component from, or <c>null</c> if references to the component map to another type
        /// instead, e.g. one wrapping a <c>$ref</c> or primitive in <c>anyOf: [..., {type: 'null'}]</c>, a union of primitives or one with multiple types.
        /// </summary>
        /// <returns>The component schema itself, the inline enum it wraps or <c>null</c>.</returns>
        public IOpenApiSchema? GetComponentTypeSchema()
        {
            if (schema.IsMultiType() || schema.IsScalarUnion()) return null;
            if (schema.GetSingleUnionVariant() is not {} variant) return schema;
            return variant.IsInlineEnum() ? variant : null;
        }

        /// <summary>
        /// Returns the schema wrapped by the <paramref name="schema"/> (see <see cref="GetWrappedSchema"/>) if it is defined inline,
        /// e.g. the enum in <c>anyOf: [{type: string, enum: [a, b]}, {type: 'null'}]</c>, which may need a type generated for it.
        /// </summary>
        /// <returns>The wrapped schema; <c>null</c> if the <paramref name="schema"/> does not wrap another one or wraps a reference.</returns>
        public IOpenApiSchema? GetInlineWrappedSchema()
            => schema.GetWrappedSchema() is {} wrapped && wrapped.GetReferenceId() == null ? wrapped : null;

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is an object-typed <c>oneOf</c>/<c>anyOf</c> with at least one object variant,
        /// whose variants have to be merged into a type of their own (see <see cref="SchemaUnion"/>), rather than one that wraps a single variant.
        /// </summary>
        public bool IsUnion()
            => schema.GetTypeIdentifier() is null or "object"
            && schema.GetUnionVariants() is {Count: > 0} variants
            && variants.Any(x => x.IsObjectVariant())
            && schema.GetSingleUnionVariant() == null;

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is a union (see <see cref="IsUnion"/>) defined inline rather than referenced from a component.
        /// </summary>
        public bool IsInlineUnion()
            => schema is not OpenApiSchemaReference && schema.IsUnion();

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is defined inline and needs a type generated for it: an enum, an object,
        /// an <c>allOf</c> composition of objects or a <c>oneOf</c>/<c>anyOf</c> whose variants get merged.
        /// </summary>
        public bool NeedsOwnType()
            => schema.IsInlineEnum() || schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineUnion();

        /// <summary>
        /// Follows a schema that only wraps a reference (e.g. <c>anyOf: [{$ref: Pet}, {type: 'null'}]</c>), inline or as a component
        /// that gets no type of its own (see <see cref="GetComponentTypeSchema"/>), to the reference it wraps.
        /// </summary>
        /// <returns>The wrapped reference; the <paramref name="schema"/> itself if it does not just wrap a reference.</returns>
        public IOpenApiSchema ResolveWrapperReference()
        {
            var result = schema.GetReferenceId() == null && schema.GetWrappedSchema() is {} inlineWrapped && inlineWrapped.GetReferenceId() != null
                ? inlineWrapped
                : schema;
            var visited = new HashSet<string>();
            while (result.GetReferenceId() is {} id && visited.Add(id)
                && result.GetComponentTypeSchema() == null
                && result.GetWrappedSchema() is {} wrapped && wrapped.GetReferenceId() != null)
                result = wrapped;
            return result;
        }

        /// <summary>
        /// Indicates whether the <paramref name="schema"/> is a reference to a component that gets an object type of its own,
        /// which other types can extend or have flattened into them.
        /// </summary>
        public bool IsObjectTypeReference()
            => schema.GetReferenceId() is {Length: > 0}
            && schema.GetComponentTypeSchema() is {} target
            && target.GetTypeIdentifier() is null or "object";

        /// <summary>
        /// Re-creates a reference so that it resolves against <paramref name="document"/>. Schemas that are not references are returned as is.
        /// </summary>
        public IOpenApiSchema Resolve(OpenApiDocument document)
            => schema.GetReferenceId() is {} id
                ? new OpenApiSchemaReference(id, document)
                : schema;
    }

    /// <param name="schema">The schema to check.</param>
    /// <param name="visited">The referenced components already checked, to guard against cycles.</param>
    private static bool IsObjectVariantCore(IOpenApiSchema schema, ISet<string> visited)
    {
        switch (schema.GetTypeIdentifier())
        {
            case "object":
                return true;

            case null when schema.Type is null or JsonSchemaType.Null:
                if (schema.Properties is {Count: > 0} || schema.AllOf is {Count: > 0}) return true;
                if (schema.GetReferenceId() is {} id && !visited.Add(id)) return false;
                return schema.GetWrappedSchema() is {} wrapped
                    ? IsObjectVariantCore(wrapped, visited)
                    : schema.GetUnionVariants().Any(x => IsObjectVariantCore(x, visited));

            default:
                return false;
        }
    }
}
