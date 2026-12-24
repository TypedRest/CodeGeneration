using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// Options controlling the generation of a Rust TypedRest client.
/// </summary>
public class RustGenerationOptions : ClientGenerationOptions
{
    /// <summary>
    /// Creates new generation options.
    /// </summary>
    /// <param name="serviceName">The service name to use for the entry endpoint.</param>
    public RustGenerationOptions(string serviceName)
        : base(serviceName)
    {}

    /// <summary>
    /// Creates new generation options, copying the common options from <paramref name="other"/>.
    /// </summary>
    public RustGenerationOptions(ClientGenerationOptions other)
        : base(other)
    {}

    /// <summary>
    /// The default module DTOs are generated into, relative to the output directory.
    /// </summary>
    public const string DefaultDtoModule = "dtos";

    /// <summary>
    /// The type to use for schemas that carry no usable type information. Defaults to <c>serde_json::Value</c>.
    /// </summary>
    public RsIdentifier UntypedFallback { get; set; } = RsIdentifier.JsonValue;

    /// <summary>
    /// Builds a <see cref="Rust.NamingStrategy"/> applying the module fallbacks.
    /// </summary>
    /// <remarks>
    /// <see cref="ClientGenerationOptions.Namespace"/> and <see cref="ClientGenerationOptions.DtoNamespace"/> are modules relative to
    /// the output directory. If <see cref="ClientGenerationOptions.GenerateDtos"/> is off, <see cref="ClientGenerationOptions.DtoNamespace"/>
    /// is the path of an existing module providing the DTOs instead, e.g. <c>crate::model</c> or the name of a crate.
    /// </remarks>
    public NamingStrategy NamingStrategy()
        => new(ServiceName,
            Rust.NamingStrategy.GeneratedModule(Namespace),
            GenerateDtos || string.IsNullOrEmpty(DtoNamespace)
                ? Rust.NamingStrategy.GeneratedModule(DtoNamespace ?? DefaultDtoModule)
                : RsModule.External(DtoNamespace!),
            UntypedFallback);
}
