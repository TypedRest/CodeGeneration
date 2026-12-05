namespace TypedRest.CodeGeneration;

/// <summary>
/// A <c>oneOf</c> with a discriminator whose variants extend the union schema itself via <c>allOf</c>,
/// a common way to describe polymorphic types that forms a cycle between the union and its variants.
/// </summary>
public static class AnimalSample
{
    public static readonly OpenApiDocument Document = CreateDocument();

    private static OpenApiDocument CreateDocument()
    {
        var doc = new OpenApiDocument {Info = new OpenApiInfo {Title = "Animals", Version = "1.0.0"}};
        doc.Components = new OpenApiComponents
        {
            Schemas = new Dictionary<string, IOpenApiSchema>
            {
                ["Animal"] = new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    Required = new HashSet<string> {"kind", "name"},
                    Properties = new Dictionary<string, IOpenApiSchema>
                    {
                        ["kind"] = new OpenApiSchema {Type = JsonSchemaType.String, Description = "The kind of animal."},
                        ["name"] = new OpenApiSchema {Type = JsonSchemaType.String}
                    },
                    OneOf = [new OpenApiSchemaReference("Bird", doc), new OpenApiSchemaReference("Fish", doc)],
                    Discriminator = new OpenApiDiscriminator {PropertyName = "kind"}
                },
                ["Bird"] = new OpenApiSchema
                {
                    AllOf =
                    [
                        new OpenApiSchemaReference("Animal", doc),
                        new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Required = new HashSet<string> {"wingspan"},
                            Properties = new Dictionary<string, IOpenApiSchema> {["wingspan"] = new OpenApiSchema {Type = JsonSchemaType.Integer}}
                        }
                    ]
                },
                ["Fish"] = new OpenApiSchema
                {
                    AllOf =
                    [
                        new OpenApiSchemaReference("Animal", doc),
                        new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema> {["fins"] = new OpenApiSchema {Type = JsonSchemaType.Integer}}
                        }
                    ]
                }
            }
        };
        doc.RegisterComponents();
        return doc;
    }

    /// <summary>
    /// Either a <c>Bird</c> or a <c>Fish</c>, told apart by <c>kind</c>, as the component schema itself rather than a reference to it.
    /// </summary>
    public static IOpenApiSchema Animal => Document.Components!.Schemas!["Animal"];
}
