using TypedRest.CodeGeneration.Jvm.Dtos;
using TypedRest.CodeGeneration.Jvm.Model;
using TypedRest.CodeGeneration.Kotlin;

namespace TypedRest.CodeGeneration.Jvm;

public class DtoBuilderFacts
{
    [Fact]
    public void KotlinxUnionConflictsUseJsonElement()
    {
        var schema = new OpenApiSchema
        {
            OneOf =
            [
                Variant(JsonSchemaType.String),
                Variant(JsonSchemaType.Integer)
            ]
        };
        var generated = new DtoGenerator(new KotlinGenerationOptions("MyService").NamingStrategy())
            .Generate(new Dictionary<string, IOpenApiSchema> {["conflict"] = schema})
            .OfType<JvmDto>()
            .Single();

        generated.Properties.Single().Type.Name.Should().Be("JsonElement");
    }

    [Fact]
    public void KotlinxMultipleTypesUseJsonElement()
    {
        var schema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                // What the OpenAPI reader turns oneOf: [{type: string}, {type: integer}] into
                ["value"] = new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Integer}
            }
        };
        var generated = new DtoGenerator(new KotlinGenerationOptions("MyService").NamingStrategy())
            .Generate(new Dictionary<string, IOpenApiSchema> {["status"] = schema})
            .OfType<JvmDto>()
            .Single();

        // JsonObject would fail to deserialize a string or a number
        generated.Properties.Single().Type.Name.Should().Be("JsonElement");
    }

    [Fact]
    public void FlattensWhatAWrapperComponentInAllOfWraps()
        => new DtoGenerator(new KotlinGenerationOptions("MyService").NamingStrategy())
          .Generate(new Dictionary<string, IOpenApiSchema> {["kitten"] = PetSample.Kitten})
          .OfType<JvmDto>()
          .Single()
          .Properties.Select(x => x.WireName).Should().BeEquivalentTo("petType", "name", "lives", "age");

    [Fact]
    public void FlattensUnionsOfReferencedAllOfSources()
    {
        var doc = new OpenApiDocument
        {
            Components = new OpenApiComponents
            {
                Schemas = new Dictionary<string, IOpenApiSchema>
                {
                    ["pair"] = new OpenApiSchema
                    {
                        OneOf = [Variant(JsonSchemaType.String), new OpenApiSchema {Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema> {["other"] = new OpenApiSchema {Type = JsonSchemaType.Boolean}}}]
                    }
                }
            }
        };
        doc.RegisterComponents();
        var derived = new OpenApiSchema
        {
            AllOf =
            [
                new OpenApiSchemaReference("pair", doc),
                new OpenApiSchema {Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema> {["own"] = new OpenApiSchema {Type = JsonSchemaType.Integer}}}
            ]
        };

        var generated = new DtoGenerator(new KotlinGenerationOptions("MyService").NamingStrategy())
                       .Generate(new Dictionary<string, IOpenApiSchema> {["derived"] = derived})
                       .OfType<JvmDto>()
                       .Single();

        generated.Properties.Select(x => x.WireName).Should().BeEquivalentTo("value", "other", "own");
    }

    private static OpenApiSchema Variant(JsonSchemaType type)
        => new()
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {["value"] = new OpenApiSchema {Type = type}}
        };
}
