using TypedRest.CodeGeneration.Endpoints.Raw;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints.Raw;

/// <summary>
/// Builds Rust code for <see cref="BlobEndpoint"/>s.
/// </summary>
public class BlobBuilder : BuilderBase<BlobEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(BlobEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("BlobEndpoint");
}

/// <summary>
/// Builds Rust code for <see cref="UploadEndpoint"/>s.
/// </summary>
/// <remarks>Specifying a form field requires the <c>multipart</c> feature of the <c>typedrest</c> crate.</remarks>
public class UploadBuilder : BuilderBase<UploadEndpoint>
{
    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(UploadEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type("UploadEndpoint");

    /// <inheritdoc/>
    protected override IEnumerable<RsMethodCall> GetConfiguration(UploadEndpoint endpoint, IEndpointGenerator generator)
    {
        if (endpoint.FormField is {Length: > 0} formField)
            yield return new RsMethodCall("with_form_field", new RsLiteral(formField));
    }
}
