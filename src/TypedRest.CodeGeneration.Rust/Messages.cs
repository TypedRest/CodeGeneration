using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// The <see cref="GenerationMessage"/>s the Rust generator can report.
/// </summary>
public static class Messages
{
    /// <summary>
    /// TypedRest for Rust has no traits for specific kinds of endpoints.
    /// </summary>
    public static GenerationMessage InterfacesNotSupported()
        => Warning("TRCG130",
            "Generating interfaces has no effect for Rust, whose TypedRest endpoints have no traits describing them. To test code using the client, pass a fake HttpClient to the entry endpoint instead.");

    /// <summary>
    /// The C# language version does not apply to Rust.
    /// </summary>
    public static GenerationMessage LangVersionNotSupported()
        => Warning("TRCG131",
            "The C# language version has no effect for Rust.");

    /// <summary>
    /// Generated DTOs always use serde.
    /// </summary>
    public static GenerationMessage SerializerNotSupported()
        => Warning("TRCG132",
            "Choosing a serializer has no effect for Rust, whose DTOs always use serde.");

    private static GenerationMessage Warning(string code, string text)
        => new(GenerationSeverity.Warning, code, text);
}
