namespace TypedRest.CodeGeneration.Rust.Dtos;

/// <summary>
/// A property of an object schema and the field it is mapped to.
/// </summary>
public sealed class DtoProperty
{
    private DtoProperty(string key, string fieldName, IOpenApiSchema schema, bool required)
    {
        Key = key;
        FieldName = fieldName;
        Schema = schema;
        Required = required;
    }

    /// <summary>
    /// The name of the property in JSON.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// The name of the field.
    /// </summary>
    public string FieldName { get; }

    /// <summary>
    /// The schema of the property.
    /// </summary>
    public IOpenApiSchema Schema { get; }

    /// <summary>
    /// Indicates whether the property has to be present.
    /// </summary>
    public bool Required { get; }

    /// <summary>
    /// Returns the properties of an object schema, including any merged in from <c>allOf</c> schemas and <c>oneOf</c>/<c>anyOf</c> variants.
    /// </summary>
    /// <param name="schema">The object schema.</param>
    /// <param name="naming">Decides what the fields are called.</param>
    public static IReadOnlyList<DtoProperty> Of(IOpenApiSchema schema, INamingStrategy naming)
    {
        var sources = GetSources(schema).ToList();
        var required = new HashSet<string>(sources.SelectMany(x => x.Required ?? new HashSet<string>()));

        var properties = new Dictionary<string, IOpenApiSchema>();
        foreach (var source in sources)
        {
            foreach ((string key, var value) in source.Properties ?? new Dictionary<string, IOpenApiSchema>())
                properties[key] = value;
        }

        var result = new List<DtoProperty>();
        var fieldNames = new HashSet<string>();
        foreach ((string key, var property) in properties)
        {
            // Properties that only differ in casing or separators, e.g. fooBar and foo_bar, map to the same name
            string baseName = naming.Field(key), name = baseName;
            for (int i = 2; !fieldNames.Add(name); i++) name = baseName + i;

            result.Add(new DtoProperty(key, name, property, required.Contains(key)));
        }
        return result;
    }

    /// <summary>
    /// Returns every schema contributing properties to a type: the schema itself, the sources of every <c>allOf</c> entry and the
    /// merged <c>oneOf</c>/<c>anyOf</c> variants. Rust has no inheritance, so referenced entries are flattened as well.
    /// </summary>
    /// <param name="schema">The schema to get the sources of.</param>
    /// <param name="visited">The referenced components already flattened, to guard against cycles.</param>
    private static IEnumerable<IOpenApiSchema> GetSources(IOpenApiSchema schema, ISet<string>? visited = null)
    {
        visited ??= new HashSet<string>();

        yield return schema;

        // A reference to a component that only wraps another one (e.g. to make it nullable) flattens what it wraps
        foreach (var source in (schema.AllOf ?? []).Select(x => x.ResolveWrapperReference()))
        {
            if (source.GetReferenceId() is {Length: > 0} id)
            {
                if (!visited.Add(id)) continue;
                foreach (var nested in GetSources(source, visited))
                    yield return nested;
            }
            else yield return source;
        }

        if (SchemaUnion.Of(schema) is {} union) yield return union.Schema;
    }
}
