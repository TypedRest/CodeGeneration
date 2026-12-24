using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Builds Rust code for a specific kind of <see cref="IEndpoint"/>.
/// </summary>
public interface IBuilder
{
    /// <summary>
    /// Builds the method providing <paramref name="endpoint"/> on its parent, plus any types needed for it.
    /// </summary>
    (RsGetter getter, IEnumerable<IRsType> types) Build(string key, IEndpoint endpoint, IEndpointGenerator generator);
}

/// <summary>
/// Builds Rust code for <typeparamref name="TEndpoint"/>.
/// </summary>
/// <typeparam name="TEndpoint">The type of <see cref="IEndpoint"/> to generate code for.</typeparam>
public interface IBuilder<in TEndpoint> : IBuilder
    where TEndpoint : IEndpoint
{
    /// <summary>
    /// Builds the method providing <paramref name="endpoint"/> on its parent, plus any types needed for it.
    /// </summary>
    (RsGetter getter, IEnumerable<IRsType> types) Build(string key, TEndpoint endpoint, IEndpointGenerator generator);
}
