using Microsoft.CodeAnalysis.CSharp;
using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.CSharp.Dtos;

public class DtoClassBuilder : DtoBuilder
{
    /// <summary>
    /// Collects messages about aspects of the schema that the generated type cannot express.
    /// </summary>
    protected readonly IGenerationLog Log;

    /// <summary>
    /// The merged <c>oneOf</c>/<c>anyOf</c> variants of this type, if any.
    /// </summary>
    protected readonly SchemaUnion? Union;

    /// <summary>
    /// The properties of this type, including any merged in from inline <c>allOf</c> schemas.
    /// </summary>
    protected readonly IReadOnlyDictionary<string, IOpenApiSchema> Properties;

    /// <summary>
    /// The keys of the required properties, including any from inline <c>allOf</c> schemas.
    /// </summary>
    protected readonly ICollection<string> RequiredProperties;

    public DtoClassBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, LanguageVersion languageVersion = LanguageVersion.Latest, TypeNameRegistry? typeNames = null, JsonAttributes? jsonAttributes = null, IGenerationLog? log = null)
        : base(key, schema, naming, languageVersion, typeNames, jsonAttributes)
    {
        Log = log ?? NullGenerationLog.Instance;
        Union = SchemaUnion.Of(schema);

        var sources = GetSources(schema, Union).ToList();
        Properties = GetProperties(schema, sources);
        RequiredProperties = new HashSet<string>(sources.SelectMany(x => x.Required ?? new HashSet<string>()));
    }

    protected override ICSharpType BuildTypeInner()
    {
        var type = new CSharpClass(Identifier);

        Union?.ReportTo(Log, Identifier.Name);

        // A single $ref in allOf becomes the base class; its properties are inherited rather than repeated
        if (GetBaseSchema(Schema).GetReferenceId() is {} baseId)
            type.BaseConstructor = new CSharpObjectCreation(Naming.DtoType(baseId));

        foreach ((string propKey, var propSchema) in Properties)
        {
            var property = BuildProperty(propKey, propSchema);

            if (RequiredProperties.Contains(propKey))
                property.Attributes.Add(Attributes.Required);

            if (propKey.Equals("id", StringComparison.InvariantCultureIgnoreCase))
                property.Attributes.Add(Attributes.Key);

            type.Properties.Add(property);
        }

        return type;
    }

    /// <summary>
    /// Returns the <c>allOf</c> entry to use as the base class. C# has no multiple inheritance, so any
    /// additional <c>$ref</c> entries are flattened into this type instead.
    /// </summary>
    /// <remarks>A reference to a component that only wraps another one (e.g. to make it nullable) gets no class of its own, so the class it wraps becomes the base.</remarks>
    private static IOpenApiSchema? GetBaseSchema(IOpenApiSchema schema)
        => GetAllOf(schema).FirstOrDefault(x => x.IsObjectTypeReference());

    /// <summary>
    /// Returns the <c>allOf</c> entries of the <paramref name="schema"/>, with references to wrapper components resolved to what they wrap.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetAllOf(IOpenApiSchema schema)
        => (schema.AllOf ?? []).Select(x => x.ResolveWrapperReference());

    /// <summary>
    /// Returns the schemas contributing properties to this type: the schema itself, every <c>allOf</c> entry
    /// except the one used as the base class, and the merged <c>oneOf</c>/<c>anyOf</c> variants.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetSources(IOpenApiSchema schema, SchemaUnion? union)
    {
        var baseSchema = GetBaseSchema(schema);

        yield return schema;
        foreach (var source in GetAllOf(schema))
        {
            if (source != baseSchema) yield return source;
        }

        if (union != null) yield return union.Schema;
    }

    private static IReadOnlyDictionary<string, IOpenApiSchema> GetProperties(IOpenApiSchema schema, IEnumerable<IOpenApiSchema> sources)
    {
        var inherited = GetInheritedPropertyKeys(schema);

        var result = new Dictionary<string, IOpenApiSchema>();
        foreach (var source in sources)
        {
            foreach ((string key, var value) in source.Properties ?? new Dictionary<string, IOpenApiSchema>())
            {
                // Redeclaring a property the base class already has would hide it (CS0108)
                if (!inherited.Contains(key)) result[key] = value;
            }
        }
        return result;
    }

    /// <summary>
    /// Returns the keys of all properties declared by the base class chain of this type.
    /// </summary>
    private static ISet<string> GetInheritedPropertyKeys(IOpenApiSchema schema)
    {
        var result = new HashSet<string>();
        var visited = new HashSet<string>();
        for (var baseSchema = GetBaseSchema(schema);
             baseSchema != null && visited.Add(baseSchema.GetReferenceId()!);
             baseSchema = GetBaseSchema(baseSchema))
        {
            foreach (var source in GetSources(baseSchema, SchemaUnion.Of(baseSchema)))
                result.UnionWith(source.Properties?.Keys ?? []);
        }
        return result;
    }

    protected virtual CSharpProperty BuildProperty(string key, IOpenApiSchema? schema)
    {
        string propertyName = Naming.Property(key);
        if (propertyName == Identifier.Name)
            propertyName += "Value";

        var type = GetPropertyType(propertyName, schema);
        bool required = RequiredProperties.Contains(key);

        // Below C# 8 reference types cannot be annotated as nullable at all
        bool canBeNullable = NullableReferenceTypes || !IsReferenceType(schema);

        // A required collection is always instantiated, so it is never null.
        bool requiredCollection = required && IsCollection(schema);

        var property = new CSharpProperty(
            requiredCollection ? type.ToNonNullable() : (required || !canBeNullable ? type : type.ToNullable()),
            propertyName)
        {
            Summary = XmlDocConverter.ToSummary(schema?.Description),
            Attributes = {Json.PropertyName(key)},
            HasSetter = true
        };

        if (requiredCollection)
            property.Initializer = new CSharpObjectCreation(property.Type);
        else if (required && property.Type is {Nullable: false})
        {
            if (LanguageVersion >= LanguageVersion.CSharp11)
                property.IsRequired = true;
            else if (NullableReferenceTypes && IsReferenceType(schema))
                property.InitializerExpression = "null!";
        }

        if (schema is {Deprecated: true})
            property.Attributes.Add(Attributes.Obsolete);

        return property;
    }

    private CSharpIdentifier GetPropertyType(string nameHint, IOpenApiSchema? schema)
    {
        if (schema == null) return Naming.TypeFor(schema, NullableReferenceTypes);

        // A oneOf/anyOf wrapping an inline schema, e.g. a nullable inline enum, gets the type of what it wraps
        if (schema.GetInlineWrappedSchema() is {} wrapped)
        {
            var wrappedType = GetPropertyType(nameHint, wrapped);
            return schema.IsNullable() && (NullableReferenceTypes || !IsReferenceType(wrapped)) ? wrappedType.ToNullable() : wrappedType;
        }

        // Inline enum
        if (schema.IsInlineEnum())
            return AddChildType(new DtoEnumBuilder(ChildKey(nameHint), schema, Naming, LanguageVersion, TypeNames, Json));

        // Inline object, inline allOf composition, or inline oneOf/anyOf whose variants get merged into one class
        if (schema.NeedsOwnType())
            return AddChildType(new DtoClassBuilder(ChildKey(nameHint), schema, Naming, LanguageVersion, TypeNames, Json, Log));

        // Array of inline enums/objects
        if (schema.Is(JsonSchemaType.Array) && schema.Items is {} items && NeedsChildType(items))
            return CSharpIdentifier.ListOf(GetPropertyType(nameHint.Depluralize(), items));

        // Dictionary of inline enums/objects
        if (schema.AdditionalProperties is {} values && NeedsChildType(values))
            return CSharpIdentifier.DictionaryOf(CSharpIdentifier.String, GetPropertyType(nameHint, values));

        return Naming.TypeFor(schema, NullableReferenceTypes);
    }

    /// <summary>
    /// Indicates whether a schema is inlined rather than referenced and therefore needs a type generated for it.
    /// </summary>
    private static bool NeedsChildType(IOpenApiSchema schema)
        => schema.NeedsOwnType() || (schema.GetInlineWrappedSchema() is {} wrapped && NeedsChildType(wrapped));

    /// <summary>
    /// Prefixes a child type's key with this type's name, so that e.g. two classes with an inline
    /// <c>status</c> enum do not both generate a type called <c>Status</c>.
    /// </summary>
    private string ChildKey(string nameHint)
        => Identifier.Name + nameHint;

    private CSharpIdentifier AddChildType(DtoBuilder builder)
    {
        var types = builder.BuildTypes().ToList();
        ChildTypes.AddRange(types);
        return types[0].Identifier;
    }

    private static bool IsCollection(IOpenApiSchema? schema)
        => schema.Is(JsonSchemaType.Array) || schema?.AdditionalProperties != null;

    /// <summary>
    /// Indicates whether <see cref="INamingStrategy.TypeFor"/> maps this schema to a reference type,
    /// i.e. one that needs a <c>null!</c> initializer to satisfy nullable reference type analysis.
    /// </summary>
    private static bool IsReferenceType(IOpenApiSchema? schema)
    {
        // A wrapper such as allOf: [$ref: Status] maps to the type of what it wraps
        var target = schema?.GetWrappedSchema() ?? schema;
        return target.GetTypeIdentifier() switch
        {
            null or "object" => !target.IsEnumReference(), // $ref to a generated class, or the JObject/JsonObject fallback
            "string" => target!.Enum is not {Count: > 0} && !target.HasValueTypeFormat(), // string/Uri, unless it is an enum or a format that maps to a value type (e.g. uuid)
            "array" => true, // List<T>, e.g. a nullable list wrapped in anyOf: [{type: array, ...}, {type: 'null'}]
            _ => false // integer/number/boolean map to value types
        };
    }
}
