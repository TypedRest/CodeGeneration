using Microsoft.CodeAnalysis.CSharp;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.CSharp;

/// <summary>
/// Options controlling the generation of a C# TypedRest client.
/// </summary>
public class GenerationOptions : ClientGenerationOptions
{
    /// <summary>
    /// Creates new generation options.
    /// </summary>
    /// <param name="serviceName">The service name to use for the entry endpoint.</param>
    public GenerationOptions(string serviceName)
        : base(serviceName)
    {}

    /// <summary>
    /// Creates new generation options, copying the common options from <paramref name="other"/>.
    /// </summary>
    public GenerationOptions(ClientGenerationOptions other)
        : base(other)
    {}

    /// <summary>
    /// The minimum C# version the generated code must compile with.
    /// </summary>
    public LanguageVersion LanguageVersion { get; set; } = LanguageVersion.Latest;

    /// <inheritdoc/>
    public override IReadOnlyCollection<string> SupportedSerializers => CSharp.JsonAttributes.Names;

    /// <summary>
    /// Builds a <see cref="CSharp.NamingStrategy"/> applying the namespace fallbacks and the untyped fallback of <see cref="ClientGenerationOptions.Serializer"/>.
    /// </summary>
    /// <exception cref="ArgumentException">The serializer is not one of <see cref="SupportedSerializers"/>.</exception>
    public NamingStrategy NamingStrategy()
    {
        var json = JsonAttributes();
        return new NamingStrategy(ServiceName, Namespace ?? ServiceName, DtoNamespace ?? Namespace ?? ServiceName, json.UntypedObject, json.UntypedValue);
    }

    /// <summary>
    /// Builds the <see cref="CSharp.JsonAttributes"/> for <see cref="ClientGenerationOptions.Serializer"/>,
    /// falling back to Newtonsoft.Json as TypedRest for .NET does.
    /// </summary>
    /// <exception cref="ArgumentException">The serializer is not one of <see cref="SupportedSerializers"/>.</exception>
    public JsonAttributes JsonAttributes()
        => CSharp.JsonAttributes.For(Serializer);
}
