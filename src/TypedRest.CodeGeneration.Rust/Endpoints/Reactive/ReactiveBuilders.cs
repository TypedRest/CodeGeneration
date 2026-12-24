using TypedRest.CodeGeneration.Endpoints.Reactive;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints.Reactive;

/// <summary>
/// Builds Rust code for <see cref="PollingEndpoint"/>s.
/// </summary>
public class PollingBuilder : BuilderBase<PollingEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(PollingEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("PollingEndpoint", generator.Naming.TypeFor(endpoint.Schema));
}

/// <summary>
/// Builds Rust code for <see cref="StreamingEndpoint"/>s.
/// </summary>
public class StreamingBuilder : BuilderBase<StreamingEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(StreamingEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("StreamingEndpoint", generator.Naming.TypeFor(endpoint.Schema));

    /// <inheritdoc/>
    protected override IEnumerable<RsMethodCall> GetConfiguration(StreamingEndpoint endpoint, IEndpointGenerator generator)
    {
        if (endpoint.Separator is {Length: > 0} separator)
            yield return new RsMethodCall("with_separator", new RsLiteral(separator));
    }
}

/// <summary>
/// Builds Rust code for <see cref="SseStreamingEndpoint"/>s.
/// </summary>
public class SseStreamingBuilder : BuilderBase<SseStreamingEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(SseStreamingEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("SseStreamingEndpoint", generator.Naming.TypeFor(endpoint.Schema));

    /// <inheritdoc/>
    protected override IEnumerable<RsMethodCall> GetConfiguration(SseStreamingEndpoint endpoint, IEndpointGenerator generator)
    {
        if (endpoint.EventType is {Length: > 0} eventType)
            yield return new RsMethodCall("with_event_type", new RsLiteral(eventType));
    }
}

/// <summary>
/// Builds Rust code for <see cref="StreamingCollectionEndpoint"/>s.
/// </summary>
public class StreamingCollectionBuilder : CollectionBuilderBase<StreamingCollectionEndpoint>
{
    /// <inheritdoc/>
    protected override string TypeName => "StreamingCollectionEndpoint";
}
