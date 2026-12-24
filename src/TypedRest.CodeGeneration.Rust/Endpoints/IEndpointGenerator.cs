using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Drives the generation of Rust code for a tree of <see cref="IEndpoint"/>s.
/// </summary>
public interface IEndpointGenerator
{
    /// <summary>
    /// Decides what the generated types and members are called.
    /// </summary>
    INamingStrategy Naming { get; }

    /// <summary>
    /// Collects messages about aspects of the document that Rust cannot express.
    /// </summary>
    IGenerationLog Log { get; }

    /// <summary>
    /// Controls whether the entry endpoint gets a function creating it from a base URI.
    /// </summary>
    bool GenerateEntryConstructor { get; }

    /// <summary>
    /// Controls whether collections are told how to determine the ID of an entity if it has a property called <c>id</c>.
    /// Only safe if the DTOs are generated as well, since other types may use a different name or type for the field.
    /// </summary>
    bool InferIds { get; }

    /// <summary>
    /// Generates the method providing an endpoint on its parent, plus any types needed for it.
    /// </summary>
    (RsGetter getter, IEnumerable<IRsType> types) Generate(string key, IEndpoint endpoint);

    /// <summary>
    /// Reserves a unique name for a generated endpoint type.
    /// </summary>
    RsIdentifier EndpointType(string key, IEndpoint endpoint);

    /// <summary>
    /// Records that generation has descended into the children of the endpoint with this key.
    /// </summary>
    void PushParent(string key);

    /// <summary>
    /// Records that generation has left the children of the most recently pushed endpoint.
    /// </summary>
    void PopParent();
}
