using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.TypeScript.Model;

namespace TypedRest.CodeGeneration.TypeScript.Dtos;

/// <summary>
/// Builds a TypeScript interface for an object schema.
/// </summary>
public class DtoInterfaceBuilder : DtoBuilder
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

    /// <summary>
    /// Creates a builder for an object schema.
    /// </summary>
    /// <param name="key">The key identifying the schema.</param>
    /// <param name="schema">The schema to generate a type for.</param>
    /// <param name="naming">Decides what the generated type is called.</param>
    /// <param name="typeNames">Keeps the names of types generated for inline schemas from colliding with other generated types.</param>
    /// <param name="log">Collects messages about aspects of the schema that the generated type cannot express.</param>
    public DtoInterfaceBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null, IGenerationLog? log = null)
        : base(key, schema, naming, typeNames)
    {
        Log = log ?? NullGenerationLog.Instance;
        Union = SchemaUnion.Of(schema);

        var inheritedSources = GetInheritedSources(schema).ToList();
        Properties = GetProperties(schema, Union, inheritedSources);

        var required = new HashSet<string>(GetSources(schema, Union).SelectMany(x => x.Required ?? new HashSet<string>()));

        // A property redeclared here, e.g. to document it, must stay required if a base interface requires it (TS2430)
        required.UnionWith(inheritedSources.SelectMany(x => x.Required ?? new HashSet<string>()).Where(Properties.ContainsKey));
        RequiredProperties = required;
    }

    /// <inheritdoc/>
    protected override ITsType BuildTypeInner()
    {
        var type = new TsInterface(Identifier);

        Union?.ReportTo(Log, Identifier.Name);

        // Unlike C# classes, TypeScript interfaces can extend more than one type
        foreach (var baseSchema in GetBaseSchemas(Schema))
            type.BaseTypes.Add(Naming.DtoType(baseSchema.GetReferenceId()!));

        foreach ((string propKey, var propSchema) in Properties)
            type.Properties.Add(BuildProperty(propKey, propSchema));

        return type;
    }

    /// <summary>
    /// Returns the <c>allOf</c> entries that reference another object schema and therefore become base types.
    /// </summary>
    /// <remarks>A reference to a component that only wraps another one (e.g. to make it nullable) gets no interface of its own, so the interface it wraps becomes the base.</remarks>
    private static IEnumerable<IOpenApiSchema> GetBaseSchemas(IOpenApiSchema schema)
        => (schema.AllOf ?? []).Select(x => x.ResolveWrapperReference()).Where(x => x.IsObjectTypeReference());

    /// <summary>
    /// Returns the schemas contributing properties to this type: the schema itself, every inline <c>allOf</c> entry
    /// and the merged <c>oneOf</c>/<c>anyOf</c> variants. Referenced <c>allOf</c> entries contribute through <c>extends</c> instead.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetSources(IOpenApiSchema schema, SchemaUnion? union)
    {
        foreach (var source in GetDeclaredSources(schema))
            yield return source;

        if (union != null) yield return union.Schema;
    }

    /// <summary>
    /// Returns the schema itself and every inline <c>allOf</c> entry, i.e. the sources of <see cref="GetSources"/> other than the merged variants.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetDeclaredSources(IOpenApiSchema schema)
    {
        yield return schema;

        foreach (var source in schema.AllOf ?? [])
        {
            if (source.GetReferenceId() is not {Length: > 0}) yield return source;
        }
    }

    /// <param name="schema">The schema to get the properties of.</param>
    /// <param name="union">The merged <c>oneOf</c>/<c>anyOf</c> variants of the <paramref name="schema"/>, if any.</param>
    /// <param name="inheritedSources">The schemas contributing properties to the interfaces this type extends (see <see cref="GetInheritedSources"/>).</param>
    private static IReadOnlyDictionary<string, IOpenApiSchema> GetProperties(IOpenApiSchema schema, SchemaUnion? union, IEnumerable<IOpenApiSchema> inheritedSources)
    {
        var result = new Dictionary<string, IOpenApiSchema>();
        foreach (var source in GetDeclaredSources(schema))
        {
            foreach ((string key, var value) in source.Properties ?? new Dictionary<string, IOpenApiSchema>())
                result[key] = value;
        }

        if (union != null)
        {
            var inherited = new HashSet<string>(inheritedSources.SelectMany(x => x.Properties?.Keys ?? []));
            foreach ((string key, var value) in union.Schema.Properties!)
            {
                // A property only the merged variants declare must not clash with the one a base interface declares (TS2430),
                // e.g. by being optional where the base requires it
                if (inherited.Contains(key) && !result.ContainsKey(key)) continue;
                result[key] = value;
            }
        }

        return result;
    }

    /// <summary>
    /// Returns the schemas contributing properties to the interfaces this type extends, directly or indirectly.
    /// </summary>
    private static IEnumerable<IOpenApiSchema> GetInheritedSources(IOpenApiSchema schema)
    {
        var visited = new HashSet<string>();
        var pending = new Queue<IOpenApiSchema>(GetBaseSchemas(schema));
        while (pending.Count != 0)
        {
            var baseSchema = pending.Dequeue();
            if (!visited.Add(baseSchema.GetReferenceId()!)) continue;

            foreach (var source in GetSources(baseSchema, SchemaUnion.Of(baseSchema)))
                yield return source;
            foreach (var next in GetBaseSchemas(baseSchema))
                pending.Enqueue(next);
        }
    }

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
        if (schema.NeedsOwnType())
            return AddChildType(new DtoInterfaceBuilder(ChildKey(nameHint), schema, Naming, TypeNames, Log));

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
        => schema.NeedsOwnType() || (schema.GetInlineWrappedSchema() is {} wrapped && NeedsChildType(wrapped));

    /// <summary>
    /// Prefixes a child type's key with this type's name, so that e.g. two interfaces with an inline
    /// <c>status</c> enum do not both generate a type called <c>Status</c>.
    /// </summary>
    private string ChildKey(string nameHint)
        => Identifier.Name + nameHint;

    private TsIdentifier AddChildType(DtoBuilder builder)
    {
        var types = builder.BuildTypes().ToList();
        ChildTypes.AddRange(types);
        return types[0].Identifier;
    }
}
