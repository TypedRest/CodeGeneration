using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

public class RustClientGeneratorFacts
{
    private readonly RustClientGenerator _generator = new();

    [Fact]
    public void IsRegisteredUnderRust()
        => _generator.Language.Should().Be("rust");

    [Fact]
    public void GeneratesOneFilePerTypePlusModules()
        => _generator.Generate(Sample.Doc, new RustGenerationOptions("MyService") {GenerateDtos = true})
                     .Select(x => x.Path).Should().BeEquivalentTo(
                          "my_service_client.rs",
                          "contact_element_endpoint.rs",
                          "mod.rs",
                          "dtos/contact.rs",
                          "dtos/note.rs",
                          "dtos/mod.rs");

    [Fact]
    public void HonorsNamespaces()
    {
        var files = _generator.Generate(Sample.Doc, new RustGenerationOptions("MyService")
        {
            Namespace = "MyCompany.Endpoints",
            DtoNamespace = "model",
            GenerateDtos = true
        }).ToDictionary(x => x.Path, x => x.GetContent());

        files.Keys.Should().BeEquivalentTo(
            "my_company/endpoints/my_service_client.rs",
            "my_company/endpoints/contact_element_endpoint.rs",
            "my_company/endpoints/mod.rs",
            "my_company/mod.rs",
            "model/contact.rs",
            "model/note.rs",
            "model/mod.rs",
            "mod.rs");
        files["mod.rs"].Should().EndWith("\npub mod model;\npub mod my_company;\n");
        files["my_company/mod.rs"].Should().EndWith("\npub mod endpoints;\n");
        files["my_company/endpoints/my_service_client.rs"].Should().Contain("use super::super::super::model::Contact;");
    }

    [Fact]
    public void UsesExistingDtos()
    {
        var files = _generator.Generate(Sample.Doc, new RustGenerationOptions("MyService") {DtoNamespace = "crate::model"})
                              .ToDictionary(x => x.Path, x => x.GetContent());

        files.Keys.Should().BeEquivalentTo("my_service_client.rs", "contact_element_endpoint.rs", "mod.rs");
        files["contact_element_endpoint.rs"].Should().Contain("use crate::model::{Contact, Note};");
        files["my_service_client.rs"].Should().NotContain("with_id");
        files["mod.rs"].Should().NotContain("pub mod");
    }

    [Fact]
    public void OmitsEntryConstructorWhenDisabled()
        => _generator.Generate(Sample.Doc, new RustGenerationOptions("MyService") {GenerateEntryConstructor = false})
                     .Single(x => x.Path == "my_service_client.rs").GetContent()
                     .Should().NotContain("fn new(").And.Contain("impl From<EntryEndpoint> for MyServiceClient");

    /// <summary>
    /// A module may be declared by either <c>foo.rs</c> or <c>foo/mod.rs</c>, but not both.
    /// </summary>
    [Fact]
    public void KeepsFilesFromCollidingWithDirectories()
    {
        var dtos = RsModule.Generated("dtos");
        var files = OpenApiDocumentExtensions.ToFiles([
            new RsStruct(new RsIdentifier(dtos, "Foo")),
            new RsStruct(new RsIdentifier(dtos.Child("foo"), "Bar"))
        ]).ToDictionary(x => x.Path, x => x.GetContent());

        files.Keys.Should().BeEquivalentTo("dtos/foo_2.rs", "dtos/foo/bar.rs", "mod.rs", "dtos/mod.rs", "dtos/foo/mod.rs");
        files["dtos/mod.rs"].Should().Contain("pub mod foo;").And.Contain("pub use self::foo_2::Foo;");
    }

    [Fact]
    public void WarnsThatInterfacesAreNotSupported()
    {
        var log = new CollectingGenerationLog();

        _generator.Generate(Sample.Doc, new RustGenerationOptions("MyService") {GenerateInterfaces = true}, log).ToList();

        log.Messages.Should().ContainSingle().Which.Code.Should().Be("TRCG130");
    }

    [Fact]
    public void AcceptsLanguageNeutralOptions()
        => _generator.Generate(Sample.Doc, new ClientGenerationOptions("MyService") {GenerateDtos = true})
                     .Select(x => x.Path).Should().Contain("dtos/contact.rs");
}
