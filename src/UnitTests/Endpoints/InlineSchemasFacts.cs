using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Endpoints.Rpc;

namespace TypedRest.CodeGeneration.Endpoints;

public class InlineSchemasFacts
{
    private static OpenApiDocument Parse(string paths, string components = "{}")
        => OpenApiDocumentReader.Parse(
            "openapi: 3.0.4\ninfo: {title: Test, version: 1.0.0}\n"
          + "paths: " + paths.Replace("OBJ", InlineObject) + "\n"
          + "components: " + components.Replace("OBJ", InlineObject) + "\n").Document!;

    private static (OpenApiDocument doc, EntryEndpoint entry) Run(string paths, string components = "{}")
    {
        var doc = Parse(paths, components);
        var entry = doc.MatchTypedRestPatterns();
        doc.NameInlineSchemas(entry);
        return (doc, entry);
    }

    private const string InlineObject = "{type: object, properties: {name: {type: string}}}";

    [Fact]
    public void NamesFunctionRequestAndResponse()
    {
        var (doc, entry) = Run(
            """
            {
              /invite-contact: {post: {
                requestBody: {content: {application/json: {schema: OBJ}}},
                responses: {'200': {description: OK, content: {application/json: {schema: OBJ}}}}
              }}
            }
            """);

        var function = (FunctionEndpoint)entry.Children["invite-contact"];
        function.RequestSchema.GetReferenceId().Should().Be("InviteContactRequest");
        function.ResponseSchema.GetReferenceId().Should().Be("InviteContactResponse");
        doc.Components!.Schemas!.Keys.Should().Equal("InviteContactRequest", "InviteContactResponse");
        doc.Components.Schemas["InviteContactRequest"].Properties.Should().ContainKey("name");
    }

    [Fact]
    public void NamesSchemaWrappedInAnyOf()
    {
        var (doc, entry) = Run(
            """
            {
              /check-status: {post: {
                requestBody: {content: {application/json: {schema: OBJ}}},
                responses: {'200': {description: OK, content: {application/json: {schema: {anyOf: [{type: string, enum: [open, closed]}], description: The status.}}}}}
              }}
            }
            """);

        var function = (FunctionEndpoint)entry.Children["check-status"];
        function.ResponseSchema!.Description.Should().Be("The status.");
        function.ResponseSchema.GetWrappedSchema().GetReferenceId().Should().Be("CheckStatusResponse");
        doc.Components!.Schemas!["CheckStatusResponse"].Enum.Should().HaveCount(2);
    }

    [Fact]
    public void ReferencesResolve()
    {
        var (_, entry) = Run(
            """
            {/check: {post: {requestBody: {content: {application/json: {schema: OBJ}}}, responses: {'204': {description: OK}}}}}
            """);

        var consumer = (ConsumerEndpoint)entry.Children["check"];
        consumer.Schema.GetReferenceId().Should().Be("CheckRequest");
        consumer.Schema!.Properties.Should().ContainKey("name");
    }

    [Fact]
    public void NamesCollectionElementsInSingular()
    {
        var (doc, entry) = Run(
            """
            {
              /contacts: {get: {responses: {'200': {description: OK, content: {application/json: {schema: {type: array, items: OBJ}}}}}}},
              '/contacts/{id}': {get: {
                parameters: [{name: id, in: path, required: true, schema: {type: string}}],
                responses: {'200': {description: OK, content: {application/json: {schema: OBJ}}}}
              }}
            }
            """);

        ((CollectionEndpoint)entry.Children["contacts"]).Schema.GetReferenceId().Should().Be("Contact");
        doc.Components!.Schemas!.Keys.Should().Equal("Contact");
    }

    [Fact]
    public void ElementWithInlineSchemaFollowsCollection()
    {
        // As declared via x-typedrest, where the element keeps an inline schema of its own
        static OpenApiSchema Contact() => new() {Type = JsonSchemaType.Object, Properties = new Dictionary<string, IOpenApiSchema> {["name"] = new OpenApiSchema {Type = JsonSchemaType.String}}};
        var collection = new CollectionEndpoint
        {
            Uri = "./contacts",
            Schema = Contact(),
            Element = new ElementEndpoint {Schema = Contact(), Children = {["note"] = new ActionEndpoint {Uri = "./note"}}}
        };
        var doc = new OpenApiDocument();

        doc.NameInlineSchemas(new EntryEndpoint {Children = {["contacts"] = collection}});

        collection.Schema.GetReferenceId().Should().Be("Contact");
        collection.Element.Schema.GetReferenceId().Should().Be("Contact");
        doc.Components!.Schemas!.Keys.Should().Equal("Contact");
    }

    [Fact]
    public void NamesItemsOfArrays()
    {
        var (_, entry) = Run(
            """
            {/duplicates: {post: {
              requestBody: {content: {application/json: {schema: {type: string}}}},
              responses: {'200': {description: OK, content: {application/json: {schema: {type: array, items: OBJ}}}}}
            }}}
            """);

        var function = (FunctionEndpoint)entry.Children["duplicates"];
        function.RequestSchema.GetReferenceId().Should().BeNull();
        function.ResponseSchema.Is(JsonSchemaType.Array).Should().BeTrue();
        function.ResponseSchema!.Items.GetReferenceId().Should().Be("DuplicatesResponse");
    }

    [Fact]
    public void NamesObjectsInsideNestedArraysAndMapValues()
    {
        var (doc, entry) = Run(
            """
            {
              /nested-arrays: {post: {
                requestBody: {content: {application/json: {schema: {type: string}}}},
                responses: {'200': {description: OK, content: {application/json: {schema: {type: array, items: {type: array, items: OBJ}}}}}}
              }},
              /mapped: {post: {
                requestBody: {content: {application/json: {schema: {type: string}}}},
                responses: {'200': {description: OK, content: {application/json: {schema: {type: object, additionalProperties: OBJ}}}}}
              }}
            }
            """);

        var nestedArray = (FunctionEndpoint)entry.Children["nested-arrays"];
        var map = (FunctionEndpoint)entry.Children["mapped"];
        nestedArray.ResponseSchema!.Items!.Items.GetReferenceId().Should().NotBeNull();
        map.ResponseSchema!.AdditionalProperties.GetReferenceId().Should().NotBeNull();
        doc.Components!.Schemas!.Values.Should().HaveCount(2);
        doc.Components.Schemas.Values.Should().OnlyContain(x => x.Properties!.ContainsKey("name"));
    }

    [Fact]
    public void NamesInlineAllOfRequestAndResponseObjects()
    {
        var (doc, entry) = Run(
            """
            {/compose: {post: {
              requestBody: {content: {application/json: {schema: {allOf: [OBJ, {type: object, properties: {id: {type: integer}}}]}}}},
              responses: {'200': {description: OK, content: {application/json: {schema: {allOf: [OBJ, {type: object, properties: {id: {type: integer}}}]}}}}}
            }}}
            """);

        var function = (FunctionEndpoint)entry.Children["compose"];
        var requestId = function.RequestSchema.GetReferenceId();
        var responseId = function.ResponseSchema.GetReferenceId();

        requestId.Should().NotBeNull();
        responseId.Should().NotBeNull();
        responseId.Should().NotBe(requestId);
        doc.Components!.Schemas![requestId!].AllOf.Should().HaveCount(2);
        doc.Components.Schemas[responseId!].AllOf.Should().HaveCount(2);
    }

    [Fact]
    public void LeavesSingleReferenceAllOfAlone()
    {
        var (doc, entry) = Run(
            """
            {/echo: {post: {
              requestBody: {content: {application/json: {schema: {allOf: [{$ref: '#/components/schemas/Message'}], description: The message.}}}},
              responses: {'204': {description: OK}}
            }}}
            """,
            "{schemas: {Message: {type: object, properties: {text: {type: string}}}}}");

        ((ConsumerEndpoint)entry.Children["echo"]).Schema!.GetAllOfReference().GetReferenceId().Should().Be("Message");
        doc.Components!.Schemas!.Keys.Should().Equal("Message");
    }

    [Fact]
    public void PrefixesParentKeysOnCollision()
    {
        var (doc, _) = Run(
            """
            {
              /users/settings: {get: {responses: {'200': {description: OK, content: {application/json: {schema: OBJ}}}}}},
              /orgs/settings: {get: {responses: {'200': {description: OK, content: {application/json: {schema: OBJ}}}}}}
            }
            """,
            "{schemas: {Settings: {type: object}}}");

        doc.Components!.Schemas!.Keys.Should().Equal("Settings", "UsersSettings", "OrgsSettings");
    }

    [Fact]
    public void ReusesSharedSchemas()
    {
        var (doc, entry) = Run(
            """
            {
              /a: {post: {requestBody: {$ref: '#/components/requestBodies/Shared'}, responses: {'204': {description: OK}}}},
              /b: {post: {requestBody: {$ref: '#/components/requestBodies/Shared'}, responses: {'204': {description: OK}}}}
            }
            """,
            """{requestBodies: {Shared: {content: {application/json: {schema: OBJ}}}}}""");

        ((ConsumerEndpoint)entry.Children["b"]).Schema.GetReferenceId().Should().Be("ARequest");
        doc.Components!.Schemas!.Keys.Should().Equal("ARequest");
    }

    [Fact]
    public void LeavesReferencesAndPrimitivesAlone()
    {
        var (doc, entry) = Run(
            """
            {/echo: {post: {
              requestBody: {content: {application/json: {schema: {$ref: '#/components/schemas/Message'}}}},
              responses: {'200': {description: OK, content: {application/json: {schema: {type: string}}}}}
            }}}
            """,
            "{schemas: {Message: {type: object, properties: {text: {type: string}}}}}");

        var function = (FunctionEndpoint)entry.Children["echo"];
        function.RequestSchema.GetReferenceId().Should().Be("Message");
        function.ResponseSchema.GetReferenceId().Should().BeNull();
        doc.Components!.Schemas!.Keys.Should().Equal("Message");
    }

    [Fact]
    public void IsIdempotent()
    {
        var doc = Parse(
            """
            {/check: {post: {requestBody: {content: {application/json: {schema: OBJ}}}, responses: {'204': {description: OK}}}}}
            """);

        doc.NameInlineSchemas(doc.MatchTypedRestPatterns());
        var entry = doc.MatchTypedRestPatterns();
        doc.NameInlineSchemas(entry);

        ((ConsumerEndpoint)entry.Children["check"]).Schema.GetReferenceId().Should().Be("CheckRequest");
        doc.Components!.Schemas!.Keys.Should().Equal("CheckRequest");
    }
}
