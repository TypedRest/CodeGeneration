namespace TypedRest.CodeGeneration;

public class SchemaUnionFacts
{
    [Fact]
    public void MergesPropertiesOfAllVariants()
        => SchemaUnion.Of(PetSample.Pet)!.Schema.Properties!.Keys
                      .Should().BeEquivalentTo("petType", "name", "lives", "barks");

    [Fact]
    public void RequiresOnlyPropertiesEveryVariantRequires()
        => SchemaUnion.Of(PetSample.Pet)!.Schema.Required
                      .Should().BeEquivalentTo("petType", "name");

    [Fact]
    public void DiscriminatorIncludesImplicitValueOfInlineWrappedVariant()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf = [new OpenApiSchema {AnyOf = [PetSample.Cat, new OpenApiSchema {Type = JsonSchemaType.Null}]}, PetSample.Dog],
            Discriminator = new OpenApiDiscriminator {PropertyName = "petType"}
        })!;

        union.Schema.Properties!["petType"].Enum!.Select(x => x.GetValue<string>()).Should().Equal("Cat", "Dog");
    }

    [Fact]
    public void TurnsDiscriminatorIntoEnumOfMappedAndImplicitValues()
    {
        var discriminator = SchemaUnion.Of(PetSample.Pet)!.Schema.Properties!["petType"];

        discriminator.IsInlineEnum().Should().BeTrue();
        discriminator.Enum!.Select(x => x.GetValue<string>()).Should().Equal("cat", "Dog");
        discriminator.Description.Should().Be("The kind of pet.");
    }

    [Fact]
    public void MergesDiscriminatedVariantsExtendingTheUnionItself()
    {
        var union = SchemaUnion.Of(AnimalSample.Animal)!;

        union.Schema.Properties!.Keys.Should().BeEquivalentTo("kind", "name", "wingspan", "fins");
        union.Schema.Required.Should().BeEquivalentTo("kind", "name");
        var discriminator = union.Schema.Properties!["kind"];
        discriminator.Enum!.Select(x => x.GetValue<string>()).Should().Equal("Bird", "Fish");
        discriminator.Description.Should().Be("The kind of animal.");
    }

    [Fact]
    public void DoesNotMergeReferencesToPrimitiveWrappers()
    {
        var schema = new OpenApiSchema {OneOf = [PetSample.MaybeName, new OpenApiSchema {Type = JsonSchemaType.Boolean}]};
        schema.IsScalarUnion().Should().BeTrue("a union of primitives maps to an untyped value");
        SchemaUnion.Of(schema).Should().BeNull();
    }

    [Fact]
    public void MergesInlineEnums()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            AnyOf = new List<IOpenApiSchema>
            {
                Variant("kind", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"a", "b"}}),
                Variant("kind", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"b", "c"}})
            }
        })!;

        union.Conflicts.Should().BeEmpty();
        union.Schema.Properties!["kind"].Enum!.Select(x => x.GetValue<string>()).Should().Equal("a", "b", "c");
    }

    [Fact]
    public void MergesNullableInlineEnums()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            AnyOf = new List<IOpenApiSchema>
            {
                Variant("kind", new OpenApiSchema {AnyOf = [new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"a"}}, new OpenApiSchema {Type = JsonSchemaType.Null}]}),
                Variant("kind", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"b"}})
            }
        })!;

        union.Conflicts.Should().BeEmpty();
        var kind = union.Schema.Properties!["kind"];
        kind.IsInlineEnum().Should().BeTrue();
        kind.IsNullable().Should().BeTrue();
        kind.Enum!.Select(x => x.GetValue<string>()).Should().Equal("a", "b");
    }

    [Fact]
    public void ReplacesConflictingPropertiesWithUntypedOnes()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf = new List<IOpenApiSchema>
            {
                Variant("value", new OpenApiSchema {Type = JsonSchemaType.String}),
                Variant("value", new OpenApiSchema {Type = JsonSchemaType.Integer})
            }
        })!;

        union.Conflicts.Should().Equal("value");
        union.Schema.Properties!["value"].IsAnyJsonType().Should().BeTrue();
    }

    [Fact]
    public void NormalizesUnionsInsideAllOf()
    {
        var schema = new OpenApiSchema
        {
            AllOf =
            [
                new OpenApiSchema
                {
                    OneOf =
                    [
                        Variant("cat", new OpenApiSchema {Type = JsonSchemaType.String}),
                        Variant("dog", new OpenApiSchema {Type = JsonSchemaType.Integer})
                    ]
                }
            ]
        };

        var union = SchemaUnion.Of(schema)!;

        union.Schema.Properties!.Keys.Should().BeEquivalentTo("cat", "dog");
        union.HasUnsupportedVariants.Should().BeFalse();
    }

    [Fact]
    public void NormalizesReferencedVariantsInsideAllOf()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            AllOf =
            [
                new OpenApiSchema
                {
                    OneOf = [PetSample.Cat, PetSample.Dog]
                }
            ]
        })!;

        union.Schema.Properties!.Keys.Should().BeEquivalentTo("petType", "name", "lives", "barks");
        union.Schema.Required.Should().BeEquivalentTo("petType", "name");
    }

    [Fact]
    public void NormalizesNestedUnionsWithTheirRequiredIntersection()
    {
        var schema = new OpenApiSchema
        {
            OneOf =
            [
                new OpenApiSchema
                {
                    AnyOf =
                    [
                        new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["shared"] = new OpenApiSchema {Type = JsonSchemaType.String},
                                ["cat"] = new OpenApiSchema {Type = JsonSchemaType.String}
                            },
                            Required = new HashSet<string> {"shared"}
                        },
                        new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["shared"] = new OpenApiSchema {Type = JsonSchemaType.String},
                                ["dog"] = new OpenApiSchema {Type = JsonSchemaType.String}
                            },
                            Required = new HashSet<string> {"shared"}
                        }
                    ]
                },
                new OpenApiSchema
                {
                    Type = JsonSchemaType.Object,
                    Properties = new Dictionary<string, IOpenApiSchema>
                    {
                        ["shared"] = new OpenApiSchema {Type = JsonSchemaType.String},
                        ["bird"] = new OpenApiSchema {Type = JsonSchemaType.String}
                    },
                    Required = new HashSet<string> {"shared"}
                }
            ]
        };

        var union = SchemaUnion.Of(schema)!;

        union.Schema.Properties!.Keys.Should().BeEquivalentTo("shared", "cat", "dog", "bird");
        union.Schema.Required.Should().Equal("shared");
    }

    [Fact]
    public void PreservesNullAlternativesInNullabilityDetection()
    {
        var nullable = new OpenApiSchema
        {
            OneOf = [new OpenApiSchema {Type = JsonSchemaType.Integer}, new OpenApiSchema {Type = JsonSchemaType.Null}]
        };
        var constrained = new OpenApiSchema
        {
            Type = JsonSchemaType.String,
            OneOf = [new OpenApiSchema {Type = JsonSchemaType.Null}]
        };

        nullable.IsNullable().Should().BeTrue();
        constrained.IsNullable().Should().BeFalse();
    }

    [Fact]
    public void MergesNullabilityThroughCollectionsWithoutMutatingInputs()
    {
        var nonNullableItems = new OpenApiSchema {Type = JsonSchemaType.Array, Items = new OpenApiSchema {Type = JsonSchemaType.Integer}};
        var nullableItems = new OpenApiSchema {Type = JsonSchemaType.Array, Items = new OpenApiSchema {Type = JsonSchemaType.Integer | JsonSchemaType.Null}};
        var nonNullableValues = new OpenApiSchema {Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema {Type = JsonSchemaType.Integer}};
        var nullableValues = new OpenApiSchema {Type = JsonSchemaType.Object, AdditionalProperties = new OpenApiSchema {Type = JsonSchemaType.Integer | JsonSchemaType.Null}};
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf = [Variant("items", nonNullableItems), Variant("items", nullableItems),
                     Variant("values", nonNullableValues), Variant("values", nullableValues)]
        })!;

        union.Schema.Properties!["items"].Items!.IsNullable().Should().BeTrue();
        union.Schema.Properties["values"].AdditionalProperties!.IsNullable().Should().BeTrue();
        nonNullableItems.Items!.IsNullable().Should().BeFalse();
        nonNullableValues.AdditionalProperties!.IsNullable().Should().BeFalse();
    }

    [Fact]
    public void KeepsMetadataWhenWideningToNullable()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf =
            [
                Variant("legacy", new OpenApiSchema {Type = JsonSchemaType.String, Deprecated = true, Pattern = "^[a-z]+$", Description = "Old value."}),
                Variant("legacy", new OpenApiSchema {Type = JsonSchemaType.String | JsonSchemaType.Null})
            ]
        })!;

        var legacy = union.Schema.Properties!["legacy"];
        legacy.IsNullable().Should().BeTrue();
        legacy.Deprecated.Should().BeTrue();
        legacy.Pattern.Should().Be("^[a-z]+$");
        legacy.Description.Should().Be("Old value.");
    }

    [Fact]
    public void KeepsMetadataOfConflictingProperties()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf =
            [
                Variant("toy", new OpenApiSchema {Type = JsonSchemaType.String, Deprecated = true}),
                Variant("toy", new OpenApiSchema {Type = JsonSchemaType.Integer | JsonSchemaType.Null})
            ]
        })!;

        var toy = union.Schema.Properties!["toy"];
        toy.IsAnyJsonType().Should().BeTrue();
        toy.IsNullable().Should().BeTrue();
        toy.Deprecated.Should().BeTrue();
    }

    [Fact]
    public void FlagsUnsupportedAlternativesAndDoesNotRequireObjectOnlyProperties()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf =
            [
                Variant("name", new OpenApiSchema {Type = JsonSchemaType.String}, "name"),
                new OpenApiSchema {Type = JsonSchemaType.String}
            ]
        })!;

        union.HasUnsupportedVariants.Should().BeTrue();
        union.Schema.Required.Should().BeEmpty();
    }

    [Fact]
    public void FlagsReferencesToPrimitiveComponentsAsUnsupported()
    {
        var union = SchemaUnion.Of(new OpenApiSchema {OneOf = [PetSample.Cat, PetSample.MaybeName]})!;

        union.HasUnsupportedVariants.Should().BeTrue();
        union.Schema.Required.Should().BeEmpty();
    }

    [Fact]
    public void MergesPropertiesOfWrappedReferences()
    {
        var union = SchemaUnion.Of(new OpenApiSchema {OneOf = [PetSample.NullableCat, PetSample.Dog]})!;

        union.HasUnsupportedVariants.Should().BeFalse();
        union.Schema.Properties!.Keys.Should().Contain(["lives", "barks"]);
    }

    [Fact]
    public void IgnoresNullVariants()
        => SchemaUnion.Of(new OpenApiSchema {OneOf = new List<IOpenApiSchema> {PetSample.Cat, new OpenApiSchema {Type = JsonSchemaType.Null}}})
                      .Should().BeNull();

    [Fact]
    public void KeepsDiscriminatorEnumOverOwnDeclarationOfTheProperty()
    {
        var pet = PetSample.Pet;
        pet.Properties = new Dictionary<string, IOpenApiSchema>
        {
            ["petType"] = new OpenApiSchema {Type = JsonSchemaType.String, Description = "Declared on the union."}
        };

        var union = SchemaUnion.Of(pet)!;

        union.Conflicts.Should().BeEmpty();
        var discriminator = union.Schema.Properties!["petType"];
        discriminator.IsInlineEnum().Should().BeTrue();
        discriminator.Enum!.Select(x => x.GetValue<string>()).Should().Equal("cat", "Dog");
    }

    [Fact]
    public void LeavesRequiredConstraintsOnObjectsAlone()
        => SchemaUnion.Of(new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {["a"] = new OpenApiSchema {Type = JsonSchemaType.String}},
            AnyOf = [new OpenApiSchema {Required = new HashSet<string> {"a"}}]
        }).Should().BeNull();

    [Fact]
    public void LetsVariantsNarrowOwnDeclarations()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {["kind"] = new OpenApiSchema {Type = JsonSchemaType.String}},
            OneOf = new List<IOpenApiSchema>
            {
                Variant("kind", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"cat"}}),
                Variant("kind", new OpenApiSchema {Type = JsonSchemaType.String, Enum = new List<JsonNode> {"dog"}})
            }
        })!;

        union.Conflicts.Should().BeEmpty();
        union.Schema.Properties!["kind"].Enum!.Select(x => x.GetValue<string>()).Should().Equal("cat", "dog");
    }

    [Fact]
    public void LetsOwnDeclarationsResolveConflictingVariants()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {["value"] = new OpenApiSchema {Type = JsonSchemaType.String}},
            OneOf = new List<IOpenApiSchema>
            {
                Variant("value", new OpenApiSchema {Type = JsonSchemaType.String}),
                Variant("value", new OpenApiSchema {Type = JsonSchemaType.Integer})
            }
        })!;

        union.Conflicts.Should().BeEmpty();
        union.Schema.Properties!["value"].GetTypeIdentifier().Should().Be("string");
    }

    [Fact]
    public void KeepsNullabilityWhenMergingIntoWrapper()
    {
        var union = SchemaUnion.Of(new OpenApiSchema
        {
            OneOf = new List<IOpenApiSchema>
            {
                Variant("count", new OpenApiSchema {AnyOf = [new OpenApiSchema {Type = JsonSchemaType.Integer}]}),
                Variant("count", new OpenApiSchema {Type = JsonSchemaType.Integer | JsonSchemaType.Null})
            }
        })!;

        union.Conflicts.Should().BeEmpty();
        var count = union.Schema.Properties!["count"];
        count.IsNullable().Should().BeTrue();
        count.GetWrappedSchema()!.GetTypeIdentifier().Should().Be("integer");
    }

    private static OpenApiSchema Variant(string key, IOpenApiSchema property, params string[] required)
        => new()
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema> {[key] = property},
            Required = new HashSet<string>(required)
        };
}
