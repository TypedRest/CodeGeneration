using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints.Generic;

/// <summary>
/// Builds Rust code for <see cref="ElementEndpoint"/>s.
/// </summary>
public class ElementBuilder : BuilderBase<ElementEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(ElementEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("ElementEndpoint", generator.Naming.TypeFor(endpoint.Schema));
}

/// <summary>
/// Builds Rust code for <see cref="CollectionEndpoint"/>s.
/// </summary>
public class CollectionBuilder : CollectionBuilderBase<CollectionEndpoint>
{
    /// <inheritdoc/>
    protected override string TypeName => "CollectionEndpoint";
}

/// <summary>
/// Builds Rust code for <see cref="IndexerEndpoint"/>s.
/// </summary>
public class IndexerBuilder : BuilderBase<IndexerEndpoint>
{
    /// <inheritdoc/>
    protected override (RsIdentifier type, IEnumerable<IRsType> additionalTypes) GetInnerType(string key, IndexerEndpoint endpoint, IEndpointGenerator generator)
    {
        if (endpoint.Element == null) throw new InvalidOperationException($"Missing element for endpoint '{key}'.");

        var (getter, types) = generator.Generate(EndpointTree.ElementKey(key), endpoint.Element);
        return (TypedRestCrate.Type("IndexerEndpoint", getter.Type), types);
    }

    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(IndexerEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("IndexerEndpoint");
}
