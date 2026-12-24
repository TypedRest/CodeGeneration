using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Common base class for <see cref="IBuilder{TEndpoint}"/>s.
/// </summary>
/// <typeparam name="TEndpoint">The type of <see cref="IEndpoint"/> to generate code for.</typeparam>
public abstract class BuilderBase<TEndpoint> : IBuilder<TEndpoint>
    where TEndpoint : IEndpoint
{
    /// <inheritdoc/>
    public (RsGetter getter, IEnumerable<IRsType> types) Build(string key, IEndpoint endpoint, IEndpointGenerator generator)
        => Build(key, (TEndpoint)endpoint, generator);

    /// <inheritdoc/>
    public (RsGetter getter, IEnumerable<IRsType> types) Build(string key, TEndpoint endpoint, IEndpointGenerator generator)
    {
        var (innerType, additionalTypes) = GetInnerType(key, endpoint, generator);
        var types = additionalTypes.ToList();
        var configuration = GetConfiguration(endpoint, generator).ToList();

        var type = innerType;
        if (NeedsWrapper(endpoint, configuration))
        {
            var wrapper = BuildWrapper(key, endpoint, innerType, configuration, types, generator);
            types.Add(wrapper);

            type = wrapper.Identifier;
            configuration = [];
        }

        var body = new RsAssociatedCall(type, endpoint.Uri == null ? "from_referrer" : "new") {Arguments = {new RsRaw("self")}};
        if (endpoint.Uri == null)
        {
            // Only used if an endpoint outside of an element position has no URI, making it an alias for its parent
            body.Arguments.Add(new RsRaw("self.uri().clone()"));
            body.Traits.Add(TypedRestCrate.FromReferrer);
        }
        else if (type == innerType) body.Arguments.Add(new RsLiteral(endpoint.Uri));
        body.Chain.AddRange(configuration);

        return (new RsGetter(generator.Naming.Method(key), type, body) {Summary = endpoint.Description}, types);
    }

    /// <summary>
    /// Indicates whether an endpoint needs a type of its own, rather than using the one from TypedRest directly.
    /// </summary>
    /// <param name="endpoint">The endpoint.</param>
    /// <param name="configuration">The methods that have to be called on the endpoint after creating it.</param>
    /// <remarks>
    /// An endpoint without a URI of its own is the element of a collection or indexer, which creates it using the <c>FromReferrer</c>
    /// trait. A type of its own is the only way to have this apply the <paramref name="configuration"/>.
    /// </remarks>
    protected virtual bool NeedsWrapper(TEndpoint endpoint, IReadOnlyCollection<RsMethodCall> configuration)
        => endpoint.Children.Count != 0 || (endpoint.Uri == null && configuration.Count != 0);

    private RsEndpoint BuildWrapper(string key, TEndpoint endpoint, RsIdentifier innerType, List<RsMethodCall> configuration, List<IRsType> types, IEndpointGenerator generator)
    {
        var wrapper = new RsEndpoint(generator.EndpointType(key, endpoint), innerType) {Summary = endpoint.Description};
        AddConstructors(wrapper, endpoint, configuration, generator);

        generator.PushParent(key);
        try
        {
            var names = new HashSet<string>();
            foreach ((string childKey, var childEndpoint) in endpoint.Children)
            {
                var (getter, childTypes) = generator.Generate(childKey, childEndpoint);
                types.AddRange(childTypes);

                // Keys that only differ in casing or separators map to the same name
                string name = getter.Name;
                for (int i = 2; !names.Add(name); i++) name = getter.Name + i;
                wrapper.Getters.Add(name == getter.Name ? getter : getter.WithName(name));
            }
        }
        finally
        {
            generator.PopParent();
        }

        return wrapper;
    }

    /// <summary>
    /// Adds the functions for creating an endpoint to its <paramref name="wrapper"/> type.
    /// </summary>
    /// <param name="wrapper">The type to add the functions to.</param>
    /// <param name="endpoint">The endpoint the type is for.</param>
    /// <param name="configuration">The methods that have to be called on the wrapped endpoint after creating it.</param>
    /// <param name="generator">The generator driving the code generation.</param>
    protected virtual void AddConstructors(RsEndpoint wrapper, TEndpoint endpoint, IReadOnlyCollection<RsMethodCall> configuration, IEndpointGenerator generator)
    {
        var referrer = new RsParameter("referrer", "&impl ", TypedRestCrate.Endpoint);

        if (endpoint.Uri == null)
        {
            var body = new RsAssociatedCall(wrapper.InnerType, "from_referrer") {Arguments = {new RsRaw("referrer"), new RsRaw("uri")}};
            body.Chain.AddRange(configuration);
            wrapper.Conversion = new RsTraitImplementation(TypedRestCrate.FromReferrer,
                new RsFunction("from_referrer", body) {Parameters = {referrer, new RsParameter("uri", "", TypedRestCrate.Url)}});
        }
        else
        {
            var body = new RsAssociatedCall(wrapper.InnerType, "new") {Arguments = {new RsRaw("referrer"), new RsLiteral(endpoint.Uri)}};
            body.Chain.AddRange(configuration);
            wrapper.Constructor = new RsFunction("new", body)
            {
                Parameters = {referrer},
                Summary = "Creates a new endpoint.\n\n- `referrer`: The endpoint used to navigate to this one."
            };
        }
    }

    /// <summary>
    /// Returns the TypedRest type of the endpoint and any additional types generated along the way.
    /// </summary>
    protected virtual (RsIdentifier type, IEnumerable<IRsType> additionalTypes) GetInnerType(string key, TEndpoint endpoint, IEndpointGenerator generator)
        => (GetInnerType(endpoint, generator), []);

    /// <summary>
    /// Returns the TypedRest type of the endpoint.
    /// </summary>
    protected abstract RsIdentifier GetInnerType(TEndpoint endpoint, IEndpointGenerator generator);

    /// <summary>
    /// Returns the methods that have to be called on the endpoint after creating it.
    /// </summary>
    protected virtual IEnumerable<RsMethodCall> GetConfiguration(TEndpoint endpoint, IEndpointGenerator generator) => [];
}
