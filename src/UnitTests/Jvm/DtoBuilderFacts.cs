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

    [Fact]
    public void OptionalCollectionsAreNullable()
    {
        var properties = new DtoGenerator(new KotlinGenerationOptions("MyService").NamingStrategy())
                        .Generate(new Dictionary<string, IOpenApiSchema> {["myType"] = _collectionSchema})
                        .OfType<JvmDto>()
                        .Single()
                        .Properties;

        // Unset optional collections are omitted from requests rather than sent as empty
        properties.Single(x => x.WireName == "notes").Type.Nullable.Should().BeTrue();
        properties.Single(x => x.WireName == "tags").Type.Nullable.Should().BeFalse();
    }

    [Fact]
    public void KotlinDefaultsRequiredCollectionsToEmpty()
    {
        string source = Kotlin(_collectionSchema, JvmSerializer.Kotlinx);

        source.Should().Contain("val notes: List<String>? = null");
        source.Should().Contain("val tags: Map<String, String> = emptyMap()");

        // kotlinx.serialization would otherwise omit an empty required collection
        source.Should().Contain("@SerialName(\"tags\")\n    @OptIn(ExperimentalSerializationApi::class)\n    @EncodeDefault\n    val tags");
        source.Should().Contain("import kotlinx.serialization.EncodeDefault");
        source.Should().Contain("import kotlinx.serialization.ExperimentalSerializationApi");
        source.Should().NotContain("import kotlin.OptIn");
    }

    [Fact]
    public void KotlinEncodesDefaultsOnlyForKotlinx()
    {
        string source = Kotlin(_collectionSchema, JvmSerializer.Jackson);

        source.Should().Contain("val tags: Map<String, String> = emptyMap()");
        source.Should().NotContain("EncodeDefault");
    }

    private static string Kotlin(IOpenApiSchema schema, string serializer)
    {
        var dto = new DtoGenerator(new KotlinGenerationOptions("MyService") {Serializer = serializer}.NamingStrategy())
                 .Generate(new Dictionary<string, IOpenApiSchema> {["myType"] = schema})
                 .OfType<JvmDto>()
                 .Single();
        var output = new StringWriter();
        new KotlinWriter(JvmSerializer.For(serializer)).WriteFile(output, dto);
        return output.ToString().Replace("\r\n", "\n");
    }

    private static readonly OpenApiSchema _collectionSchema = new()
    {
        Type = JsonSchemaType.Object,
        Required = new HashSet<string> {"tags"},
        Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["notes"] = new OpenApiSchema {Type = JsonSchemaType.Array, Items = new OpenApiSchema {Type = JsonSchemaType.String}},
            ["tags"] = new OpenApiSchema {Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema {Type = JsonSchemaType.String}}
        }
    };

    private static OpenApiSchema Variant(JsonSchemaType type)
        => new()
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {["value"] = new OpenApiSchema {Type = type}}
        };
}
