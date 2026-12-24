using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Builds Rust code for <see cref="EntryEndpoint"/>s.
/// </summary>
public class EntryBuilder : BuilderBase<EntryEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(EntryEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.EntryEndpoint;

    /// <inheritdoc/>
    protected override bool NeedsWrapper(EntryEndpoint endpoint, IReadOnlyCollection<RsMethodCall> configuration) => true;

    /// <inheritdoc/>
    /// <remarks>
    /// The conversion from an <c>EntryEndpoint</c> allows using its builder to configure an HTTP client, authentication, etc.
    /// </remarks>
    protected override void AddConstructors(RsEndpoint wrapper, EntryEndpoint endpoint, IReadOnlyCollection<RsMethodCall> configuration, IEndpointGenerator generator)
    {
        if (generator.GenerateEntryConstructor)
        {
            wrapper.Constructor = new RsFunction("new", new RsAssociatedCall(wrapper.InnerType, "new") {Arguments = {new RsRaw("uri")}})
            {
                Parameters = {new RsParameter("uri", "&", RsIdentifier.Str)},
                Result = TypedRestCrate.Result,
                Summary = "Creates a new client.\n\n- `uri`: The base URI of the service."
            };
        }

        var from = RsIdentifier.From;
        from.TypeArguments.Add(wrapper.InnerType);
        wrapper.Conversion = new RsTraitImplementation(from,
            new RsFunction("from", new RsRaw("endpoint")) {Parameters = {new RsParameter("endpoint", "", wrapper.InnerType)}});
    }
}
