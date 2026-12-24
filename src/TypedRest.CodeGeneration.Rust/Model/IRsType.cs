namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A generated Rust type.
/// </summary>
public interface IRsType
{
    /// <summary>
    /// The name of the type and the module it is declared in.
    /// </summary>
    RsIdentifier Identifier { get; }

    /// <summary>
    /// A description of the type for a doc comment.
    /// </summary>
    string? Summary { get; set; }

    /// <summary>
    /// Marks the type as deprecated.
    /// </summary>
    bool Deprecated { get; set; }

    /// <summary>
    /// Writes the declaration of the type and its implementation blocks.
    /// </summary>
    void Write(RsWriter writer);

    /// <summary>
    /// Returns all types, traits and derive macros <see cref="Write"/> refers to.
    /// </summary>
    IEnumerable<RsIdentifier> GetReferences();
}
