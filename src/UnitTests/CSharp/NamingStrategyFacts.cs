using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;

namespace TypedRest.CodeGeneration.CSharp;

public class NamingStrategyFacts
{
    private readonly INamingStrategy _namingStrategy = new NamingStrategy("MyService", "MyNamespace", "MyNamespace");

    [Fact]
    public void PropertyEmptyString()
    {
        _namingStrategy
           .Property("")
           .Should().Be("");
    }

    [Fact]
    public void PropertyFromSnakeCase()
    {
        _namingStrategy
           .Property("my_property")
           .Should().Be("MyProperty");
    }

    [Fact]
    public void PropertyFromCamelCase()
    {
        _namingStrategy
           .Property("myProperty")
           .Should().Be("MyProperty");
    }

    [Theory]
    [InlineData("n/a", "NA")]
    [InlineData("a+b", "AB")]
    [InlineData("$ref", "Ref")]
    [InlineData("my property", "MyProperty")]
    public void PropertyStripsCharactersInvalidInIdentifiers(string key, string expected)
    {
        _namingStrategy
           .Property(key)
           .Should().Be(expected);
    }

    [Fact]
    public void PropertyEscapesLeadingDigit()
    {
        _namingStrategy
           .Property("1st")
           .Should().Be("_1st");
    }

    [Fact]
    public void EndpointFromTypeSnakeCase()
    {
        _namingStrategy
           .EndpointType("my_type", new Endpoint())
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "MyTypeEndpoint"));
    }

    [Fact]
    public void EndpointTypeFromCamelCase()
    {
        _namingStrategy
           .EndpointType("myType", new Endpoint())
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "MyTypeEndpoint"));
    }

    [Fact]
    public void EndpointTypeFromPlural()
    {
        _namingStrategy
           .EndpointType("myTypes", new IndexerEndpoint())
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "MyTypeCollectionEndpoint"));
    }

    [Fact]
    public void DtoTypeFromTypeSnakeCase()
    {
        _namingStrategy
           .DtoType("my_type")
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "MyType"));
    }

    [Fact]
    public void DtoTypeFromCamelCase()
    {
        _namingStrategy
           .DtoType("myType")
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "MyType"));
    }

    [Fact]
    public void DtoTypeFromDottedKey()
    {
        _namingStrategy
           .DtoType("foo.bar.Baz")
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace.Foo.Bar", "Baz"));
    }

    [Fact]
    public void DtoTypeFromSlashedKey()
    {
        _namingStrategy
           .DtoType("foo/bar/Baz")
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace.Foo.Bar", "Baz"));
    }

    [Fact]
    public void TypeForString()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.String})
           .Should().BeEquivalentTo(CSharpIdentifier.String);
    }

    [Fact]
    public void TypeForNullableString()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Null})
           .Should().BeEquivalentTo(CSharpIdentifier.String.ToNullable());
    }

    [Fact]
    public void TypeForNullableStringWithoutNullableReferenceTypes()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Array, Items = new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Null}}, nullableReferenceTypes: false)
           .Should().BeEquivalentTo(CSharpIdentifier.ListOf(CSharpIdentifier.String));
    }

    [Fact]
    public void TypeForNullableIntegerWithoutNullableReferenceTypes()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Integer | JsonSchemaType.Null}, nullableReferenceTypes: false)
           .Should().BeEquivalentTo(CSharpIdentifier.Int.ToNullable());
    }

    [Theory]
    [InlineData("string", "uuid", "System", "Guid")]
    [InlineData("string", "guid", "System", "Guid")]
    [InlineData("string", "date-time", "System", "DateTimeOffset")]
    [InlineData("string", "date", "System", "DateTime")]
    [InlineData("string", "time", "System", "TimeSpan")]
    [InlineData("string", "duration", "System", "TimeSpan")]
    [InlineData("number", "decimal", null, "decimal")]
    public void TypeForFormat(string type, string format, string? ns, string name)
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = type.ToJsonSchemaType(), Format = format})
           .Should().BeEquivalentTo(new CSharpIdentifier(ns, name));
    }

    [Fact]
    public void TypeForNullableGuidWithoutNullableReferenceTypes()
    {
        // Formats that map to value types stay nullable even without nullable reference types
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Null, Format = "uuid"}, nullableReferenceTypes: false)
           .Should().BeEquivalentTo(new CSharpIdentifier("System", "Guid").ToNullable());
    }

    [Fact]
    public void TypeForInteger()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Integer})
           .Should().BeEquivalentTo(CSharpIdentifier.Int);
    }

    [Fact]
    public void TypeForArrayOfUri()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Array, Items = new OpenApiSchema {Type = JsonSchemaType.String, Format = "uri"}})
           .Should().BeEquivalentTo(CSharpIdentifier.ListOf(CSharpIdentifier.Uri));
    }

    [Fact]
    public void TypeForReference()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchemaReference("myType"))
           .Should().BeEquivalentTo(_namingStrategy.DtoType("myType"));
    }

    [Fact]
    public void TypeForSingleReferenceAllOf()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {AllOf = [new OpenApiSchemaReference("myType")], Description = "Documented."})
           .Should().BeEquivalentTo(_namingStrategy.DtoType("myType"));
    }

    [Fact]
    public void TypeForEnumReference()
    {
        var (_, reference) = EnumReference();
        _namingStrategy
           .TypeFor(reference)
           .Should().BeEquivalentTo(_namingStrategy.DtoType("myEnum"));
    }

    [Fact]
    public void TypeForNullableEnumReferenceWithoutNullableReferenceTypes()
    {
        // Enums are value types, so they stay nullable even without nullable reference types
        var (_, reference) = EnumReference();
        _namingStrategy
           .TypeFor(new OpenApiSchema {OneOf = [reference, new OpenApiSchema {Type = JsonSchemaType.Null}]}, nullableReferenceTypes: false)
           .Should().BeEquivalentTo(_namingStrategy.DtoType("myEnum").ToNullable());
    }

    [Fact]
    public void TypeForNullableAnyJsonValue()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = OpenApiSchemaExtensions.AnyJsonType | JsonSchemaType.Null})
           .Should().BeEquivalentTo(new CSharpIdentifier("Newtonsoft.Json.Linq", "JToken").ToNullable());
    }

    [Fact]
    public void TypeForNullableAnyJsonValueWithoutNullableReferenceTypes()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = OpenApiSchemaExtensions.AnyJsonType | JsonSchemaType.Null}, nullableReferenceTypes: false)
           .Should().BeEquivalentTo(new CSharpIdentifier("Newtonsoft.Json.Linq", "JToken"));
    }

    [Fact]
    public void TypeForMultipleTypes()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Integer | JsonSchemaType.Null})
           .Should().BeEquivalentTo(new CSharpIdentifier("Newtonsoft.Json.Linq", "JToken").ToNullable());
    }

    [Fact]
    public void TypeForParsedUnionOfPrimitives()
    {
        // The OpenAPI reader turns this oneOf into type: [string, integer]
        var (doc, _) = OpenApiDocumentReader.Parse("""
            openapi: 3.0.3
            info: {title: Test, version: "1"}
            paths: {}
            components:
              schemas:
                Value:
                  oneOf:
                    - type: string
                    - type: integer
            """);
        var reference = new OpenApiSchemaReference("Value", doc);

        _namingStrategy.TypeFor(reference, nullableReferenceTypes: false)
                       .Should().BeEquivalentTo(new CSharpIdentifier("Newtonsoft.Json.Linq", "JToken"));
        reference.GetComponentTypeSchema().Should().BeNull("the component gets no type of its own");
    }

    [Fact]
    public void TypeForNumberEnumReferenceKeepsPrimitiveType()
    {
        // Only string and integer enums get types of their own
        var doc = new OpenApiDocument {Components = new OpenApiComponents {Schemas = new Dictionary<string, IOpenApiSchema>()}};
        doc.AddComponent("ratio", new OpenApiSchema {Type = JsonSchemaType.Number, Enum = new List<JsonNode> {0.5, 1.0}});
        doc.AddComponent("flag", new OpenApiSchema {Type = JsonSchemaType.Boolean, Enum = new List<JsonNode> {true}});

        _namingStrategy.TypeFor(new OpenApiSchemaReference("ratio", doc)).Should().BeEquivalentTo(CSharpIdentifier.Double);
        _namingStrategy.TypeFor(new OpenApiSchemaReference("flag", doc)).Should().BeEquivalentTo(CSharpIdentifier.Bool);
    }

    [Fact]
    public void TypeForNullableInlineEnum()
    {
        // Without a DTO type to refer to, the enum falls back to its primitive type rather than an untyped value
        _namingStrategy
           .TypeFor(new OpenApiSchema {AnyOf = [new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"a"}}, new OpenApiSchema {Type = JsonSchemaType.Null}]})
           .Should().BeEquivalentTo(CSharpIdentifier.String.ToNullable());
    }

    [Theory]
    [InlineData("Newtonsoft.Json.Linq", "JObject", "Newtonsoft.Json.Linq", "JToken")]
    [InlineData("System.Text.Json.Nodes", "JsonObject", "System.Text.Json.Nodes", "JsonNode")]
    [InlineData("MyNamespace", "MyObject", null, "object")]
    public void UntypedValueMatchesUntypedObjectSerializer(string objectNamespace, string objectName, string? valueNamespace, string valueName)
    {
        new NamingStrategy("MyService", "MyNamespace", "MyNamespace", new CSharpIdentifier(objectNamespace, objectName))
           .TypeFor(new OpenApiSchema {OneOf = [new OpenApiSchema {Type = JsonSchemaType.String}, new OpenApiSchema {Type = JsonSchemaType.Integer}]})
           .Should().BeEquivalentTo(new CSharpIdentifier(valueNamespace, valueName));
    }

    private static (OpenApiDocument, OpenApiSchemaReference) EnumReference()
    {
        var doc = new OpenApiDocument {Components = new OpenApiComponents {Schemas = new Dictionary<string, IOpenApiSchema>()}};
        doc.AddComponent("myEnum", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"a", "b"}});
        return (doc, new OpenApiSchemaReference("myEnum", doc));
    }

    [Fact]
    public void TypeForReferenceToWrappedInlineEnumKeepsComponentType()
    {
        var doc = new OpenApiDocument {Components = new OpenApiComponents {Schemas = new Dictionary<string, IOpenApiSchema>()}};
        doc.AddComponent("Status", new OpenApiSchema
        {
            AnyOf = [new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"on", "off"}}, new OpenApiSchema {Type = JsonSchemaType.Null}]
        });

        _namingStrategy
           .TypeFor(new OpenApiSchemaReference("Status", doc), nullableReferenceTypes: false)
           .Should().BeEquivalentTo(new CSharpIdentifier("MyNamespace", "Status").ToNullable());
    }

    [Fact]
    public void TypeForUntypedObjectDefaultsToJObject()
    {
        _namingStrategy
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Object})
           .Should().BeEquivalentTo(new CSharpIdentifier("Newtonsoft.Json.Linq", "JObject"));
    }

    [Theory]
    [InlineData(null, "Newtonsoft.Json.Linq", "JObject")]
    [InlineData(JsonAttributes.Newtonsoft, "Newtonsoft.Json.Linq", "JObject")]
    [InlineData(JsonAttributes.SystemTextJson, "System.Text.Json.Nodes", "JsonObject")]
    public void TypeForUntypedObjectMatchesSerializer(string? serializer, string ns, string name)
    {
        new GenerationOptions("MyService") {Serializer = serializer}
           .NamingStrategy()
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Object})
           .Should().BeEquivalentTo(new CSharpIdentifier(ns, name));
    }

    [Fact]
    public void TypeForDictionaryOfUntypedObjectsWithSystemTextJson()
    {
        new GenerationOptions("MyService") {Serializer = JsonAttributes.SystemTextJson}
           .NamingStrategy()
           .TypeFor(new OpenApiSchema {Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema {Type = JsonSchemaType.Object}})
           .Should().BeEquivalentTo(CSharpIdentifier.DictionaryOf(CSharpIdentifier.String, new CSharpIdentifier("System.Text.Json.Nodes", "JsonObject")));
    }
}
