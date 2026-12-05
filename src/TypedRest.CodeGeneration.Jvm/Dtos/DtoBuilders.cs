using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Jvm.Model;

namespace TypedRest.CodeGeneration.Jvm.Dtos;

/// <summary>
/// Builds the type for one schema in an OpenAPI/Swagger document.
/// </summary>
/// <param name="key">The key of the schema in the document.</param>
/// <param name="schema">The schema to build a type for.</param>
/// <param name="naming">Decides what the generated type is called.</param>
/// <param name="typeNames">Keeps the generated names from colliding.</param>
public abstract class DtoBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
{
    /// <summary>The name and package of the generated type.</summary>
    protected readonly JvmIdentifier Identifier = typeNames?.Register(naming.DtoType(key)) ?? naming.DtoType(key);

    /// <summary>The schema being generated for.</summary>
    protected readonly IOpenApiSchema Schema = schema;

    /// <summary>Decides what the generated types are called.</summary>
    protected readonly INamingStrategy Naming = naming;

    /// <summary>Keeps the names of types generated for inline schemas from colliding with other generated types.</summary>
    protected readonly TypeNameRegistry? TypeNames = typeNames;

    /// <summary>Types generated for schemas inlined into this one.</summary>
    protected readonly List<IJvmType> ChildTypes = [];

    /// <summary>Collects messages about aspects of the schema that the generated type cannot express.</summary>
    public IGenerationLog Log { get; set; } = NullGenerationLog.Instance;

    /// <summary>
    /// Returns the builder for <paramref name="schema"/>, or <c>null</c> if it needs no type of its own.
    /// </summary>
    public static DtoBuilder? For(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
        => schema.GetComponentTypeSchema() is not {} target ? null : (target.GetTypeIdentifier() ?? "object") switch
        {
            "object" => new DtoClassBuilder(key, target, naming, typeNames),
            "string" or "integer" when target.Enum is {Count: > 0} => new DtoEnumBuilder(key, target, naming, typeNames),
            _ => null
        };

    /// <summary>
    /// Builds the type for the schema, followed by any types generated for schemas inlined into it.
    /// </summary>
    public IEnumerable<IJvmType> BuildTypes()
    {
        ChildTypes.Clear();
        yield return BuildType();

        foreach (var type in ChildTypes)
            yield return type;
    }

    private IJvmType BuildType()
    {
        var type = BuildTypeInner();
        type.Summary = Schema.Description;
        type.Deprecated = Schema.Deprecated;
        return type;
    }

    /// <summary>
    /// Builds the type itself, without the parts every kind of DTO has in common.
    /// </summary>
    protected abstract IJvmType BuildTypeInner();
}

/// <summary>
/// Builds a DTO for an object schema.
/// </summary>
public class DtoClassBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
    : DtoBuilder(key, schema, naming, typeNames)
{
    /// <summary>
    /// The properties of this type, including any merged in from <c>allOf</c> schemas.
    /// </summary>
    protected readonly IReadOnlyDictionary<string, IOpenApiSchema> Properties = GetProperties(schema);

    /// <summary>
    /// The keys of the required properties, including any from <c>allOf</c> schemas.
    /// </summary>
    protected readonly ICollection<string> RequiredProperties = GetRequiredProperties(schema);

    /// <inheritdoc/>
    protected override IJvmType BuildTypeInner()
    {
        var type = new JvmDto(Identifier);

        var union = SchemaUnion.Of(Schema);
        foreach (string conflict in union?.Conflicts ?? [])
            Log.Report(DtoMessages.UnionPropertyConflict(Identifier.Name, conflict));
        if (union?.HasUnsupportedVariants == true)
            Log.Report(DtoMessages.UnsupportedUnionVariants(Identifier.Name));

        foreach ((string propKey, var propSchema) in Properties)
            type.Properties.Add(BuildProperty(propKey, propSchema));

        return type;
    }

    /// <summary>
    /// Returns every schema contributing properties to this type: the schema itself, the sources of every <c>allOf</c>
    /// entry and the merged <c>oneOf</c>/<c>anyOf</c> variants.
    /// </summary>
    /// <param name="schema">The schema to get the sources of.</param>
    /// <param name="visited">The referenced components already flattened, to guard against cycles.</param>
    private static IEnumerable<IOpenApiSchema> GetSources(IOpenApiSchema schema, ISet<string>? visited = null)
    {
        yield return schema;
        // A reference to a component that only wraps another one (e.g. to make it nullable) flattens what it wraps
        foreach (var source in (schema.AllOf ?? []).Select(x => x.ResolveWrapperReference()))
        {
            if (source.GetReferenceId() is {Length: > 0} id)
            {
                visited ??= new HashSet<string>();
                if (!visited.Add(id)) continue;
                foreach (var nested in GetSources(source, visited))
                    yield return nested;
            }
            else yield return source;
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
    /// Builds one property of the DTO.
    /// </summary>
    protected virtual JvmDtoProperty BuildProperty(string key, IOpenApiSchema? schema)
    {
        string propertyName = Naming.Property(key);
        if (propertyName == Identifier.Name)
            propertyName += "Value";

        var type = GetPropertyType(propertyName, schema);
        bool required = RequiredProperties.Contains(key);

        // A property the document does not require may simply be absent from a response, so it has to be nullable.
        // Collections are the exception: they default to an empty one rather than to null.
        if (!required && !IsCollection(schema)) type = type.ToNullable();

        return new JvmDtoProperty(propertyName, key, type)
        {
            Summary = schema?.Description,
            Deprecated = schema is {Deprecated: true},
            Required = required
        };
    }

    private JvmIdentifier GetPropertyType(string nameHint, IOpenApiSchema? schema)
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

        // Inline object, inline allOf composition, or inline oneOf/anyOf whose variants get merged into one class
        if (schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineUnion())
            return AddChildType(new DtoClassBuilder(ChildKey(nameHint), schema, Naming, TypeNames));

        // Array of inline enums/objects
        if (schema.Is(JsonSchemaType.Array) && schema.Items is {} items && NeedsChildType(items))
            return JvmIdentifier.ListOf(GetPropertyType(nameHint.Depluralize(), items));

        // Map of inline enums/objects
        if (schema.AdditionalProperties is {} values && NeedsChildType(values))
            return JvmIdentifier.MapOf(GetPropertyType(nameHint, values));

        return Naming.TypeFor(schema);
    }

    /// <summary>
    /// Indicates whether a schema is inlined rather than referenced and therefore needs a type generated for it.
    /// </summary>
    private static bool NeedsChildType(IOpenApiSchema schema)
        => schema.IsInlineEnum() || schema.IsInlineObject() || schema.IsInlineObjectComposition() || schema.IsInlineUnion()
        || (schema.GetInlineWrappedSchema() is {} wrapped && NeedsChildType(wrapped));

    /// <summary>
    /// Prefixes a child type's key with this type's name, so that e.g. two DTOs with an inline <c>status</c> enum
    /// do not both generate a type called <c>Status</c>.
    /// </summary>
    private string ChildKey(string nameHint)
        => Identifier.Name + Words.ToPascalCase(nameHint);

    private JvmIdentifier AddChildType(DtoBuilder builder)
    {
        builder.Log = Log;
        var types = builder.BuildTypes().ToList();
        ChildTypes.AddRange(types);
        return types[0].Identifier;
    }

    private static bool IsCollection(IOpenApiSchema? schema)
        => schema.Is(JsonSchemaType.Array) || schema?.AdditionalProperties != null;
}

/// <summary>
/// Builds an enum for a schema with an <c>enum</c>.
/// </summary>
public class DtoEnumBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
    : DtoBuilder(key, schema, naming, typeNames)
{
    /// <inheritdoc/>
    protected override IJvmType BuildTypeInner()
    {
        var type = new JvmEnum(Identifier);
        var usedNames = new HashSet<string>();

        foreach (var value in Schema.Enum ?? [])
        {
            if (value.AsString() is {} str)
                type.Values.Add(new JvmEnumValue(UniqueName(usedNames, ValueName(str)), str));
            else if (value.AsInteger() is {} num)
                type.Values.Add(new JvmEnumValue(UniqueName(usedNames, NumericName(num)), num.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        return type;
    }

    /// <summary>
    /// Builds the name of an enum value.
    /// </summary>
    private static string ValueName(string value)
    {
        var words = Words.Split(value);
        return words.Count == 0
            ? ""
            : JvmSyntax.Identifier(string.Join("_", words.Select(word => word.ToUpperInvariant())));
    }

    /// <summary>
    /// Builds a name for a numeric value, avoiding the minus sign which may not appear in an identifier.
    /// </summary>
    private static string NumericName(long value)
        => value < 0
            ? "VALUE_MINUS_" + -value
            : "VALUE_" + value;

    /// <summary>
    /// Ensures the <paramref name="name"/> is usable as an identifier and unique within the enum.
    /// </summary>
    private static string UniqueName(HashSet<string> usedNames, string name)
    {
        // Schemas may contain an empty string as an enum value
        if (name.Length == 0) name = "EMPTY";

        string result = name;
        for (int i = 2; !usedNames.Add(result); i++)
            result = name + i;
        return result;
    }
}
