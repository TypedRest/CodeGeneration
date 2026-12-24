using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// Generates the source code of a Rust TypedRest client.
/// </summary>
public class RustClientGenerator : IClientGenerator
{
    /// <summary>
    /// The name of this target language.
    /// </summary>
    public const string LanguageName = "rust";

    /// <inheritdoc/>
    public string Language => LanguageName;

    /// <inheritdoc/>
    public ClientGenerationOptions CreateOptions(string serviceName)
        => new RustGenerationOptions(serviceName);

    /// <inheritdoc/>
    public IEnumerable<IGeneratedFile> Generate(OpenApiDocument document, ClientGenerationOptions options, IGenerationLog? log = null)
    {
        if (options.GenerateInterfaces) (log ?? NullGenerationLog.Instance).Report(Messages.InterfacesNotSupported());

        return document.GenerateTypedRestRust(
            options as RustGenerationOptions ?? new RustGenerationOptions(options),
            log);
    }
}
