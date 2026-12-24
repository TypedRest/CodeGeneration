using TypedRest.CodeGeneration.Endpoints.Rpc;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints.Rpc;

/// <summary>
/// Builds Rust code for <see cref="ActionEndpoint"/>s.
/// </summary>
public class ActionBuilder : BuilderBase<ActionEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(ActionEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("ActionEndpoint");
}

/// <summary>
/// Builds Rust code for <see cref="ProducerEndpoint"/>s.
/// </summary>
public class ProducerBuilder : BuilderBase<ProducerEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(ProducerEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("ProducerEndpoint", generator.Naming.TypeFor(endpoint.Schema));
}

/// <summary>
/// Builds Rust code for <see cref="ConsumerEndpoint"/>s.
/// </summary>
public class ConsumerBuilder : BuilderBase<ConsumerEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(ConsumerEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("ConsumerEndpoint", generator.Naming.TypeFor(endpoint.Schema));
}

/// <summary>
/// Builds Rust code for <see cref="FunctionEndpoint"/>s.
/// </summary>
public class FunctionBuilder : BuilderBase<FunctionEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(FunctionEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("FunctionEndpoint",
            generator.Naming.TypeFor(endpoint.RequestSchema),
            generator.Naming.TypeFor(endpoint.ResponseSchema));
}
