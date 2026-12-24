using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Builds Rust code for plain <see cref="Endpoint"/>s that only hold children.
/// </summary>
public class DefaultBuilder : BuilderBase<Endpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(Endpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("EndpointCore");
}
