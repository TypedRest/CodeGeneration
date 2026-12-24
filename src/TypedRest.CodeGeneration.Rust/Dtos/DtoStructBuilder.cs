using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Dtos;

/// <summary>
/// Builds a Rust struct for an object schema.
/// </summary>
/// <param name="key">The key identifying the schema.</param>
/// <param name="schema">The schema to generate a type for.</param>
/// <param name="naming">Decides what the generated type is called.</param>
/// <param name="typeNames">Keeps the names of types generated for inline schemas from colliding with other generated types.</param>
/// <param name="log">Collects messages about aspects of the schema that the generated type cannot express.</param>
public class DtoStructBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null, IGenerationLog? log = null)
    : DtoBuilder(key, schema, naming, typeNames)
{
    /// <summary>Collects messages about aspects of the schema that the generated type cannot express.</summary>
    protected readonly IGenerationLog Log = log ?? NullGenerationLog.Instance;

    /// <inheritdoc/>
    protected override IRsType BuildTypeInner()
    {
        SchemaUnion.Of(Schema)?.ReportTo(Log, Identifier.Name);

        var type = new RsStruct(Identifier);
        type.Fields.AddRange(DtoProperty.Of(Schema, Naming).Select(BuildField));
        return type;
    }

    /// <summary>
    /// Builds a field for a property.
    /// </summary>
    protected virtual RsField BuildField(DtoProperty property)
    {
        var type = GetFieldType(Words.ToPascalCase(property.Key), property.Schema);

        return new RsField(property.FieldName, property.Key, property.Required ? type : type.ToOption())
        {
            Required = property.Required,
            Summary = property.Schema.Description,
            Deprecated = property.Schema.Deprecated
        };
    }

    private RsIdentifier GetFieldType(string nameHint, IOpenApiSchema schema)
    {
        // A oneOf/anyOf wrapping an inline schema, e.g. a nullable inline enum, gets the type of what it wraps
        if (schema.GetInlineWrappedSchema() is {} wrapped)
        {
            var wrappedType = GetFieldType(nameHint, wrapped);
            return schema.IsNullable() ? wrappedType.ToOption() : wrappedType;
        }

        if (GetChildType(nameHint, schema) is not {} childType) return Naming.TypeFor(schema);
        return schema.IsNullable() ? childType.ToOption() : childType;
    }

    /// <summary>
    /// Generates types for enums and objects defined inline in the <paramref name="schema"/>.
    /// </summary>
    /// <returns>The type to use for the <paramref name="schema"/>; <c>null</c> if it contains no such definitions.</returns>
    private RsIdentifier? GetChildType(string nameHint, IOpenApiSchema schema)
    {
        // Inline enum
        if (schema.IsInlineEnum())
            return AddChildType(new DtoEnumBuilder(ChildKey(nameHint), schema, Naming, TypeNames));

        // Inline object, inline allOf composition, or inline oneOf/anyOf whose variants get merged into one struct
        if (schema.NeedsOwnType())
            return AddChildType(new DtoStructBuilder(ChildKey(nameHint), schema, Naming, TypeNames, Log));

        // Array of inline enums/objects
        if (schema.Is(JsonSchemaType.Array) && schema.Items is {} items && NeedsChildType(items))
            return RsIdentifier.VecOf(GetFieldType(nameHint.Depluralize(), items));

        // Map of inline enums/objects
        if (schema.AdditionalProperties is {} values && NeedsChildType(values))
            return RsIdentifier.MapOf(GetFieldType(nameHint, values));

        return null;
    }

    /// <summary>
    /// Indicates whether a schema is or contains an inline definition that needs a type generated for it.
    /// </summary>
    private static bool NeedsChildType(IOpenApiSchema schema)
        => schema.NeedsOwnType() || (schema.GetInlineWrappedSchema() is {} wrapped && NeedsChildType(wrapped));

    /// <summary>
    /// Prefixes a child type's key with this type's name, so that e.g. two structs with an inline
    /// <c>status</c> enum do not both generate a type called <c>Status</c>.
    /// </summary>
    private string ChildKey(string nameHint)
        => Identifier.Name + nameHint;

    private RsIdentifier AddChildType(DtoBuilder builder)
    {
        var types = builder.BuildTypes().ToList();
        ChildTypes.AddRange(types);
        return types[0].Identifier;
    }
}
