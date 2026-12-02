using Microsoft.CodeAnalysis;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.CSharp;

/// <summary>
/// The diagnostics reported by <see cref="TypedRestSourceGenerator"/>.
/// </summary>
internal static class Diagnostics
{
    private const string Category = "TypedRest";
    private const string HelpLink = "https://code-generation.typedrest.net/";

    public static readonly DiagnosticDescriptor MissingServiceName = new(
        "TRCG001", "Missing ServiceName",
        "The TypedRestOpenApi item '{0}' has no ServiceName metadata and no $(TypedRestServiceName) fallback",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true, helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor SpecError = new(
        "TRCG002", "OpenAPI specification error",
        "Error in OpenAPI specification '{0}': {1}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true, helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor SpecWarning = new(
        "TRCG003", "OpenAPI specification warning",
        "Warning in OpenAPI specification '{0}': {1}",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor GenerationFailed = new(
        "TRCG004", "Code generation failed",
        "Failed to generate a TypedRest client from '{0}': {1}: {2}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true, helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor UnreadableSpec = new(
        "TRCG005", "Unreadable OpenAPI specification",
        "Could not read the content of '{0}'",
        Category, DiagnosticSeverity.Warning, isEnabledByDefault: true, helpLinkUri: HelpLink);

    public static readonly DiagnosticDescriptor UnknownSerializer = new(
        "TRCG006", "Unknown serializer",
        "The TypedRestOpenApi item '{0}' specifies the unknown serializer '{1}', expected one of: {2}",
        Category, DiagnosticSeverity.Error, isEnabledByDefault: true, helpLinkUri: HelpLink);

    /// <summary>
    /// Returns a descriptor for a message reported by the C# backend, keeping its own code so it can be suppressed individually.
    /// </summary>
    public static DiagnosticDescriptor For(GenerationMessage message)
        => new(
            message.Code, "TypedRest code generation",
            "{0}: {1}",
            Category,
            message.Severity == GenerationSeverity.Warning ? DiagnosticSeverity.Warning : DiagnosticSeverity.Info,
            isEnabledByDefault: true, helpLinkUri: HelpLink);
}
