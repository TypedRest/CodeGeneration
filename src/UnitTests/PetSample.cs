namespace TypedRest.CodeGeneration;

/// <summary>
/// A <c>oneOf</c> with a discriminator, as used to describe polymorphic types.
/// </summary>
public static class PetSample
{
    private static readonly OpenApiDocument Document = CreateDocument();

    private static OpenApiDocument CreateDocument()
    {
        var doc = new OpenApiDocument
        {
            Info = new OpenApiInfo {Title = "Pets", Version = "1.0.0"},
            Components = new OpenApiComponents
            {
                Schemas = new Dictionary<string, IOpenApiSchema>
                {
                    ["Cat"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> {"petType", "name", "lives"},
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["petType"] = new OpenApiSchema {Type = JsonSchemaType.String, Description = "The kind of pet."},
                            ["name"] = new OpenApiSchema {Type = JsonSchemaType.String},
                            ["lives"] = new OpenApiSchema {Type = JsonSchemaType.Integer}
                        }
                    },
                    ["Dog"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> {"petType", "name"},
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["petType"] = new OpenApiSchema {Type = JsonSchemaType.String},
                            ["name"] = new OpenApiSchema {Type = JsonSchemaType.String},
                            ["barks"] = new OpenApiSchema {Type = JsonSchemaType.Boolean}
                        }
                    }
                }
            }
        };
        doc.Components.Schemas["NullableCat"] = new OpenApiSchema
        {
            AnyOf = [new OpenApiSchemaReference("Cat", doc), new OpenApiSchema {Type = JsonSchemaType.Null}]
        };
        doc.Components.Schemas["MaybeName"] = new OpenApiSchema
        {
            AnyOf = [new OpenApiSchema {Type = JsonSchemaType.String}, new OpenApiSchema {Type = JsonSchemaType.Null}]
        };
        doc.RegisterComponents();
        return doc;
    }

    public static IOpenApiSchema Cat => new OpenApiSchemaReference("Cat", Document);

    /// <summary>
    /// A <see cref="Cat"/> or <c>null</c>. Gets no type of its own; references to it map to <c>Cat</c>.
    /// </summary>
    public static IOpenApiSchema NullableCat => new OpenApiSchemaReference("NullableCat", Document);

    /// <summary>
    /// A string or <c>null</c>, as a component of its own.
    /// </summary>
    public static IOpenApiSchema MaybeName => new OpenApiSchemaReference("MaybeName", Document);

    /// <summary>
    /// A schema extending <see cref="NullableCat"/> with an extra property.
    /// </summary>
    public static OpenApiSchema Kitten => new()
    {
        AllOf =
        [
            NullableCat,
            new OpenApiSchema {Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema> {["age"] = new OpenApiSchema {Type = JsonSchemaType.Integer}}}
        ]
    };

    public static IOpenApiSchema Dog => new OpenApiSchemaReference("Dog", Document);

    /// <summary>
    /// Either a <see cref="Cat"/> or a <see cref="Dog"/>, told apart by <c>petType</c>. The mapping only covers
    /// <c>cat</c>, so <c>Dog</c> falls back to the implicit mapping by component name.
    /// </summary>
    public static OpenApiSchema Pet => new()
    {
        Description = "A pet.",
        OneOf = new List<IOpenApiSchema> {Cat, Dog},
        Discriminator = new OpenApiDiscriminator
        {
            PropertyName = "petType",
            Mapping = new Dictionary<string, OpenApiSchemaReference> {["cat"] = new("Cat", Document)}
        }
    };
}
