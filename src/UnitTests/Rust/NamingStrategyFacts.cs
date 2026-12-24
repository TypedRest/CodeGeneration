using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;

namespace TypedRest.CodeGeneration.Rust;

public class NamingStrategyFacts
{
    private readonly INamingStrategy _namingStrategy = new RustGenerationOptions("my-service") {GenerateDtos = true}.NamingStrategy();

    [Fact]
    public void NamesEntryEndpointAfterService()
        => _namingStrategy.EndpointType("entry", new EntryEndpoint()).Name.Should().Be("MyServiceClient");

    [Fact]
    public void NamesIndexerEndpointAfterSingularKey()
        => _namingStrategy.EndpointType("contacts", new IndexerEndpoint()).Name.Should().Be("ContactCollectionEndpoint");

    [Fact]
    public void KeepsMethodsFromCollidingWithConstructor()
    {
        _namingStrategy.Method("new").Should().Be("new_");
        _namingStrategy.Field("new").Should().Be("new");
    }

    [Fact]
    public void TurnsDottedDtoKeysIntoModules()
    {
        var identifier = _namingStrategy.DtoType("io.k8s.type.Pod");

        identifier.Name.Should().Be("Pod");
        identifier.Module!.Directory.Should().Be("dtos/io/k8s/type");
    }

    [Theory]
    [InlineData(JsonSchemaType.String, null, "String")]
    [InlineData(JsonSchemaType.String, "date-time", "DateTime<FixedOffset>")]
    [InlineData(JsonSchemaType.String, "date", "NaiveDate")]
    [InlineData(JsonSchemaType.String, "uuid", "Uuid")]
    [InlineData(JsonSchemaType.String | JsonSchemaType.Null, "uuid", "Option<Uuid>")]
    [InlineData(JsonSchemaType.Integer, null, "i64")]
    [InlineData(JsonSchemaType.Integer, "int32", "i32")]
    [InlineData(JsonSchemaType.Number, null, "f64")]
    [InlineData(JsonSchemaType.Number, "float", "f32")]
    [InlineData(JsonSchemaType.Boolean, null, "bool")]
    [InlineData(JsonSchemaType.Object, null, "Value")]
    [InlineData(JsonSchemaType.String | JsonSchemaType.Integer, null, "Value")]
    public void MapsPrimitiveTypes(JsonSchemaType type, string? format, string expected)
        => _namingStrategy.TypeFor(new OpenApiSchema {Type = type, Format = format}).ToString().Should().Be(expected);

    [Fact]
    public void MapsNestedTypes()
        => _namingStrategy.TypeFor(new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            AdditionalProperties = new OpenApiSchema {Type = JsonSchemaType.Array, Items = Sample.ContactSchema}
        }).ToString().Should().Be("HashMap<String, Vec<Contact>>");
}
