namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A Rust struct with public fields, used for DTOs.
/// </summary>
/// <param name="identifier">The name of the struct and the module it is declared in.</param>
public sealed class RsStruct(RsIdentifier identifier) : IRsType
{
    /// <inheritdoc/>
    public RsIdentifier Identifier { get; } = identifier;

    /// <inheritdoc/>
    public string? Summary { get; set; }

    /// <inheritdoc/>
    public bool Deprecated { get; set; }

    /// <summary>
    /// The fields of the struct.
    /// </summary>
    public List<RsField> Fields { get; } = [];

    /// <summary>
    /// Indicates whether the struct derives <c>Default</c>. Requires the types of all <see cref="Fields"/> to implement it.
    /// </summary>
    public bool DeriveDefault { get; set; }

    /// <inheritdoc/>
    public IEnumerable<RsIdentifier> GetReferences()
    {
        yield return RsIdentifier.Serialize;
        yield return RsIdentifier.Deserialize;
        if (DeriveDefault) yield return RsIdentifier.Default;
        foreach (var field in Fields) yield return field.Type;
    }

    /// <inheritdoc/>
    public void Write(RsWriter writer)
    {
        var scope = writer.Scope;

        writer.WriteDocs(Summary, Deprecated);
        string defaultMacro = DeriveDefault ? scope.TypeName(RsIdentifier.Default) + ", " : "";
        writer.WriteLine($"#[derive(Debug, Clone, PartialEq, {defaultMacro}{scope.TypeName(RsIdentifier.Serialize)}, {scope.TypeName(RsIdentifier.Deserialize)})]");

        if (Fields.Count == 0)
        {
            writer.WriteLine($"pub struct {Identifier.Name} {{}}");
            return;
        }

        using (writer.Block($"pub struct {Identifier.Name}"))
        {
            for (int i = 0; i < Fields.Count; i++)
            {
                if (i != 0) writer.WriteLine();
                Fields[i].Write(writer);
            }
        }
    }
}

/// <summary>
/// A field of a <see cref="RsStruct"/>.
/// </summary>
/// <param name="name">The name of the field.</param>
/// <param name="wireName">The name of the property in JSON.</param>
/// <param name="type">The type of the field.</param>
public sealed class RsField(string name, string wireName, RsIdentifier type)
{
    /// <summary>
    /// The name of the field.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The name of the property in JSON.
    /// </summary>
    public string WireName { get; } = wireName;

    /// <summary>
    /// The type of the field.
    /// </summary>
    public RsIdentifier Type { get; set; } = type;

    /// <summary>
    /// Indicates whether the property has to be present in JSON.
    /// </summary>
    public bool Required { get; set; }

    /// <summary>
    /// A description of the field for a doc comment.
    /// </summary>
    public string? Summary { get; set; }

    /// <summary>
    /// Marks the field as deprecated.
    /// </summary>
    public bool Deprecated { get; set; }

    internal void Write(RsWriter writer)
    {
        var serde = new List<string>();

        // serde ignores the prefix of raw identifiers
        string defaultWireName = Name.StartsWith("r#", StringComparison.Ordinal) ? Name.Substring(2) : Name;
        if (WireName != defaultWireName) serde.Add($"rename = {RsSyntax.Quote(WireName)}");

        // Tolerate servers leaving out empty collections
        if (Required && Type.IsCollection) serde.Add("default");
        if (!Required && Type.IsOption) serde.Add($"skip_serializing_if = \"{writer.Scope.TypeName(RsIdentifier.Option)}::is_none\"");

        writer.WriteDocs(Summary, Deprecated);
        if (serde.Count != 0) writer.WriteLine($"#[serde({string.Join(", ", serde)})]");
        writer.WriteLine($"pub {Name}: {writer.Scope.TypeExpression(Type)},");
    }
}
