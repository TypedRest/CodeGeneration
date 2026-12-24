using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// Decides what the types and members of a generated Rust client are called.
/// </summary>
public interface INamingStrategy
{
    /// <summary>
    /// The name of the method providing a child endpoint.
    /// </summary>
    string Method(string key);

    /// <summary>
    /// The name of a DTO field.
    /// </summary>
    string Field(string key);

    /// <summary>
    /// The name and module of a generated endpoint type.
    /// </summary>
    RsIdentifier EndpointType(string key, IEndpoint endpoint, string? prefix = null);

    /// <summary>
    /// The name and module of a DTO type.
    /// </summary>
    RsIdentifier DtoType(string key);

    /// <summary>
    /// The Rust type a schema maps to.
    /// </summary>
    RsIdentifier TypeFor(IOpenApiSchema? schema);
}
