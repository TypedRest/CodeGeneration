using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// The types of the <c>typedrest</c> crate that generated code refers to.
/// </summary>
public static class TypedRestCrate
{
    private static readonly RsModule _module = RsModule.External("typedrest");

    /// <summary>
    /// Returns a type from the crate.
    /// </summary>
    /// <param name="name">The name of the type, e.g. <c>ElementEndpoint</c>.</param>
    /// <param name="typeArguments">Generic type arguments for the type.</param>
    public static RsIdentifier Type(string name, params RsIdentifier[] typeArguments)
    {
        var identifier = new RsIdentifier(_module, name);
        identifier.TypeArguments.AddRange(typeArguments);
        return identifier;
    }

    /// <summary>The trait implemented by all endpoints.</summary>
    public static RsIdentifier Endpoint => Type("Endpoint");

    /// <summary>The trait implemented by endpoints that can be the elements of a collection or indexer.</summary>
    public static RsIdentifier FromReferrer => Type("FromReferrer");

    /// <summary>The top-level endpoint of an API.</summary>
    public static RsIdentifier EntryEndpoint => Type("EntryEndpoint");

    /// <summary>The <c>Result</c> type used by all functions in the crate.</summary>
    public static RsIdentifier Result => Type("Result");

    /// <summary>The type used for absolute URIs.</summary>
    public static RsIdentifier Url => Type("Url");
}
