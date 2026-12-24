using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Dtos;

public class DtoGeneratorFacts
{
    private readonly CollectingGenerationLog _log = new();

    private IReadOnlyList<IRsType> Generate(params (string key, IOpenApiSchema schema)[] schemas)
        => new DtoGenerator(new RustGenerationOptions("MyService") {GenerateDtos = true}.NamingStrategy()) {Log = _log}
           .Generate(schemas.Select(x => new KeyValuePair<string, IOpenApiSchema>(x.key, x.schema)));

    /// <summary>
    /// Returns the content of the file for the first generated type, without the header.
    /// </summary>
    private string GenerateSource(string key, IOpenApiSchema schema)
        => OpenApiDocumentExtensions.ToFiles(Generate((key, schema))).First().GetContent().Replace(RsFile.Header + "\n\n", "");

    private static OpenApiSchema Object(params (string key, IOpenApiSchema schema)[] properties)
        => new() {Type = JsonSchemaType.Object, Properties = properties.ToDictionary(x => x.key, x => x.schema)};

    private static OpenApiSchema String => new() {Type = JsonSchemaType.String};

    private static OpenApiSchema Enum(JsonSchemaType type, params JsonNode[] values)
        => new() {Type = type, Enum = [..values]};

    /// <summary>
    /// Creates a document holding the <paramref name="schemas"/>, which are given a function for creating references to each other.
    /// </summary>
    private static (string key, IOpenApiSchema schema)[] Components(Func<Func<string, IOpenApiSchema>, Dictionary<string, IOpenApiSchema>> schemas)
    {
        var doc = new OpenApiDocument {Components = new OpenApiComponents()};
        doc.Components.Schemas = schemas(id => new OpenApiSchemaReference(id, doc));
        doc.RegisterComponents();
        return [..doc.Components.Schemas.Select(x => (x.Key, x.Value))];
    }

    [Fact]
    public void GeneratesStruct()
        => GenerateSource("Contact", Sample.ContactSchemaDefinition).Should().Be(
            """
            use serde::{Deserialize, Serialize};

            /// A contact in an address book.
            #[derive(Debug, Clone, PartialEq, Default, Serialize, Deserialize)]
            pub struct Contact {
                /// The ID of the contact.
                #[serde(skip_serializing_if = "Option::is_none")]
                pub id: Option<String>,

                /// The first name of the contact.
                #[serde(rename = "firstName")]
                pub first_name: String,

                /// The last name of the contact.
                #[serde(rename = "lastName")]
                pub last_name: String,
            }

            """.ReplaceLineEndings("\n"));

    [Fact]
    public void GeneratesStringEnum()
        => GenerateSource("status", Enum(JsonSchemaType.String, "active", "ON_HOLD", "Done", "", ">=", "2nd", "self", "Active")).Should().Be(
            """
            use serde::{Deserialize, Serialize};

            #[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
            pub enum Status {
                #[serde(rename = "active")]
                Active,
                #[serde(rename = "ON_HOLD")]
                OnHold,
                Done,
                #[serde(rename = "")]
                Empty,
                #[serde(rename = ">=")]
                Value,
                #[serde(rename = "2nd")]
                Value2nd,
                #[serde(rename = "self")]
                Self_,
                #[serde(rename = "Active")]
                Active2,
            }

            """.ReplaceLineEndings("\n"));

    /// <summary>
    /// serde represents enums as strings by default, which a server expecting an integer would reject.
    /// </summary>
    [Fact]
    public void GeneratesIntegerEnum()
        => GenerateSource("priority", Enum(JsonSchemaType.Integer, -1, 2, 2)).Should().Be(
            """
            use serde::{Deserialize, Serialize};

            #[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Serialize, Deserialize)]
            #[serde(into = "i64", try_from = "i64")]
            #[repr(i64)]
            pub enum Priority {
                ValueMinus1 = -1,
                Value2 = 2,
            }

            impl From<Priority> for i64 {
                fn from(value: Priority) -> Self {
                    value as Self
                }
            }

            impl TryFrom<i64> for Priority {
                type Error = String;

                fn try_from(value: i64) -> Result<Self, Self::Error> {
                    match value {
                        -1 => Ok(Self::ValueMinus1),
                        2 => Ok(Self::Value2),
                        _ => Err(format!("{value} is not a valid Priority")),
                    }
                }
            }

            """.ReplaceLineEndings("\n"));

    [Fact]
    public void NumbersFieldsWithTheSameName()
        => Generate(("test", Object(("fooBar", String), ("foo_bar", String), ("type", String))))
          .OfType<RsStruct>().Single()
          .Fields.Select(x => (x.WireName, x.Name)).Should().Equal(("fooBar", "foo_bar"), ("foo_bar", "foo_bar2"), ("type", "r#type"));

    [Fact]
    public void KeepsRequiredNullablePropertiesOptional()
    {
        var schema = Object(("value", new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Null}));
        schema.Required = new HashSet<string> {"value"};

        // Still sent if it is null
        GenerateSource("test", schema).Should().Contain("{\n    pub value: Option<String>,\n}");
    }

    [Fact]
    public void GeneratesTypesForInlineSchemas()
    {
        var types = Generate(("contact", Object(
            ("status", Enum(JsonSchemaType.String | JsonSchemaType.Null, "a")),
            ("addresses", new OpenApiSchema {Type = JsonSchemaType.Array, Items = Object(("city", String))}))));

        types.Select(x => x.Identifier.Name).Should().Equal("Contact", "ContactStatus", "ContactAddress");
        types.OfType<RsStruct>().First().Fields.Select(x => x.Type.ToString()).Should().Equal("Option<ContactStatus>", "Option<Vec<ContactAddress>>");
    }

    [Fact]
    public void BoxesRecursiveFields()
    {
        var types = Generate(Components(reference => new()
        {
            ["Node"] = Object(("next", reference("Node")), ("children", new OpenApiSchema {Type = JsonSchemaType.Array, Items = reference("Node")})),
            ["A"] = Object(("b", reference("B")), ("node", reference("Node"))),
            ["B"] = Object(("a", reference("A")))
        })).Cast<RsStruct>().ToList();

        types[0].Fields.Select(x => x.Type.ToString()).Should().Equal("Option<Box<Node>>", "Option<Vec<Node>>");
        types[1].Fields.Select(x => x.Type.ToString()).Should().Equal("Option<Box<B>>", "Option<Node>");
        types[2].Fields.Select(x => x.Type.ToString()).Should().Equal("Option<Box<A>>");
    }

    /// <summary>
    /// There is no sensible default for a required enum, so neither is there one for structs containing it.
    /// </summary>
    [Fact]
    public void OnlyDerivesDefaultIfAllFieldsSupportIt()
    {
        var types = Generate(Components(reference =>
        {
            var direct = Object(("status", reference("Status")));
            var indirect = Object(("direct", reference("Direct")));
            direct.Required = new HashSet<string> {"status"};
            indirect.Required = new HashSet<string> {"direct"};
            return new()
            {
                ["Indirect"] = indirect,
                ["Direct"] = direct,
                ["Optional"] = Object(("status", reference("Status"))),
                ["Status"] = Enum(JsonSchemaType.String, "a")
            };
        }));

        types.OfType<RsStruct>().Select(x => (x.Identifier.Name, x.DeriveDefault)).Should().Equal(("Indirect", false), ("Direct", false), ("Optional", true));
    }

    [Fact]
    public void FlattensAllOf()
        => Generate(("kitten", PetSample.Kitten)).OfType<RsStruct>().Single()
          .Fields.Select(x => x.WireName).Should().BeEquivalentTo("petType", "name", "lives", "age");

    [Fact]
    public void MergesUnionVariants()
    {
        var types = Generate(("Pet", PetSample.Pet));

        types.OfType<RsStruct>().Single().Fields.Select(x => $"{x.Name}: {x.Type}").Should().BeEquivalentTo(
            "pet_type: PetPetType", "name: String", "lives: Option<i64>", "barks: Option<bool>");
        types.OfType<RsEnum>().Single().Variants.Select(x => x.WireName).Should().Equal("cat", "Dog");
        _log.Messages.Should().BeEmpty();
    }

    [Fact]
    public void WarnsAboutConflictingUnionVariants()
    {
        var schema = new OpenApiSchema {OneOf = [Object(("value", String)), Object(("value", new OpenApiSchema {Type = JsonSchemaType.Integer}))]};

        Generate(("test", schema)).OfType<RsStruct>().Single().Fields.Single().Type.ToString().Should().Be("Option<Value>");
        _log.Messages.Should().ContainSingle().Which.Code.Should().Be("TRCG100");
    }
}
