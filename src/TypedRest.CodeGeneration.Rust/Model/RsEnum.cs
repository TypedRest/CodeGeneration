using System.Globalization;

namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A Rust enum without any data in its variants, represented as a string or an integer in JSON.
/// </summary>
/// <param name="identifier">The name of the enum and the module it is declared in.</param>
public sealed class RsEnum(RsIdentifier identifier) : IRsType
{
    /// <inheritdoc/>
    public RsIdentifier Identifier { get; } = identifier;

    /// <inheritdoc/>
    public string? Summary { get; set; }

    /// <inheritdoc/>
    public bool Deprecated { get; set; }

    /// <summary>
    /// The variants of the enum. Either all or none of them must have a <see cref="RsVariant.Number"/>.
    /// </summary>
    public List<RsVariant> Variants { get; } = [];

    private bool IsNumeric => Variants.Any(x => x.Number != null);

    /// <inheritdoc/>
    public IEnumerable<RsIdentifier> GetReferences()
    {
        yield return RsIdentifier.Serialize;
        yield return RsIdentifier.Deserialize;

        if (IsNumeric)
        {
            yield return RsIdentifier.From;
            yield return RsIdentifier.TryFrom;
            yield return RsIdentifier.Result;
            yield return RsIdentifier.String;
        }
    }

    /// <inheritdoc/>
    public void Write(RsWriter writer)
    {
        var scope = writer.Scope;

        writer.WriteDocs(Summary, Deprecated);
        writer.WriteLine($"#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, {scope.TypeName(RsIdentifier.Serialize)}, {scope.TypeName(RsIdentifier.Deserialize)})]");
        if (IsNumeric)
        {
            // serde represents variants as strings by default
            writer.WriteLine("#[serde(into = \"i64\", try_from = \"i64\")]");
            writer.WriteLine("#[repr(i64)]");
        }

        if (Variants.Count == 0)
        {
            writer.WriteLine($"pub enum {Identifier.Name} {{}}");
            return;
        }

        using (writer.Block($"pub enum {Identifier.Name}"))
        {
            foreach (var variant in Variants)
                variant.Write(writer);
        }

        if (IsNumeric) WriteNumericConversions(writer);
    }

    private void WriteNumericConversions(RsWriter writer)
    {
        var scope = writer.Scope;

        writer.WriteLine();
        using (writer.Block($"impl {scope.TypeName(RsIdentifier.From)}<{Identifier.Name}> for i64"))
        using (writer.Block($"fn from(value: {Identifier.Name}) -> Self"))
            writer.WriteLine("value as Self");

        writer.WriteLine();
        using (writer.Block($"impl {scope.TypeName(RsIdentifier.TryFrom)}<i64> for {Identifier.Name}"))
        {
            writer.WriteLine($"type Error = {scope.TypeName(RsIdentifier.String)};");
            writer.WriteLine();
            using (writer.Block($"fn try_from(value: i64) -> {scope.TypeName(RsIdentifier.Result)}<Self, Self::Error>"))
            using (writer.Block("match value"))
            {
                foreach (var variant in Variants)
                    writer.WriteLine($"{variant.NumberLiteral} => Ok(Self::{variant.Name}),");
                writer.WriteLine($"_ => Err(format!(\"{{value}} is not a valid {Identifier.Name}\")),");
            }
        }
    }
}

/// <summary>
/// A variant of a <see cref="RsEnum"/>.
/// </summary>
public sealed class RsVariant
{
    /// <summary>
    /// Creates a variant represented as a string in JSON.
    /// </summary>
    /// <param name="name">The name of the variant.</param>
    /// <param name="wireName">The value in JSON.</param>
    public RsVariant(string name, string wireName)
    {
        Name = name;
        WireName = wireName;
    }

    /// <summary>
    /// Creates a variant represented as an integer in JSON.
    /// </summary>
    /// <param name="name">The name of the variant.</param>
    /// <param name="number">The value in JSON.</param>
    public RsVariant(string name, long number)
    {
        Name = name;
        Number = number;
    }

    /// <summary>
    /// The name of the variant.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// The value in JSON, if it is a string.
    /// </summary>
    public string? WireName { get; }

    /// <summary>
    /// The value in JSON, if it is an integer.
    /// </summary>
    public long? Number { get; }

    internal string? NumberLiteral => Number?.ToString(CultureInfo.InvariantCulture);

    internal void Write(RsWriter writer)
    {
        if (WireName != null && WireName != Name) writer.WriteLine($"#[serde(rename = {RsSyntax.Quote(WireName)})]");
        writer.WriteLine(Number == null ? $"{Name}," : $"{Name} = {NumberLiteral},");
    }
}
