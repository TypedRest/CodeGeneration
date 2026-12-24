namespace TypedRest.CodeGeneration.Rust.Model;

public class RsSyntaxFacts
{
    [Theory]
    [InlineData("", "")]
    [InlineData("my_property", "my_property")]
    [InlineData("my-property", "my_property")]
    [InlineData("myProperty", "my_property")]
    [InlineData("MyProperty", "my_property")]
    [InlineData("HTTPServer", "http_server")]
    [InlineData("podIPs", "pod_ips")]
    [InlineData("address2", "address2")]
    [InlineData("1st", "_1st")]
    [InlineData("@odata.type", "odata_type")]
    public void ConvertsToSnakeCase(string key, string expected)
        => RsSyntax.ToSnakeCase(key).Should().Be(expected);

    [Theory]
    [InlineData("name", "name")]
    [InlineData("type", "r#type")]
    [InlineData("gen", "r#gen")]
    [InlineData("self", "self_")] // Not allowed as a raw identifier
    [InlineData("Self", "Self_")]
    public void EscapesKeywords(string name, string expected)
        => RsSyntax.Identifier(name).Should().Be(expected);

    [Theory]
    [InlineData("Contact", "contact")]
    [InlineData("Type", "type")] // Raw identifiers do not affect the file name
    [InlineData("Mod", "mod_module")] // mod.rs is the module of the directory itself
    [InlineData("Self", "self_module")]
    [InlineData("Aux", "aux_module")] // Not allowed as a file name on Windows
    [InlineData("$", "unnamed")]
    public void AvoidsReservedModuleNames(string key, string expected)
        => RsSyntax.ModuleName(key).Should().Be(expected);

    [Theory]
    [InlineData("a", "\"a\"")]
    [InlineData("a\"b\\c", "\"a\\\"b\\\\c\"")]
    [InlineData("\r\n\t", "\"\\r\\n\\t\"")]
    [InlineData("\u0001\u202e", "\"\\u{1}\\u{202e}\"")]
    [InlineData("ä", "\"ä\"")]
    public void QuotesStrings(string value, string expected)
        => RsSyntax.Quote(value).Should().Be(expected);
}
