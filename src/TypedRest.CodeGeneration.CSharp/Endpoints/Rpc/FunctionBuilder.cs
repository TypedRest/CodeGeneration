using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Endpoints.Rpc;

namespace TypedRest.CodeGeneration.CSharp.Endpoints.Rpc;

/// <summary>
/// Builds C# code snippets for <see cref="FunctionEndpoint"/>s.
/// </summary>
public class FunctionBuilder : BuilderBase<FunctionEndpoint>
{
    protected override CSharpIdentifier GetImplementationType(FunctionEndpoint endpoint, INamingStrategy naming)
        => new(Namespace.Name, "FunctionEndpoint")
        {
            TypeArguments =
            {
                EntityType(naming, endpoint.RequestSchema ?? throw new InvalidOperationException($"Missing request schema for {endpoint}.")),
                EntityType(naming, endpoint.ResponseSchema ?? throw new InvalidOperationException($"Missing response schema for {endpoint}."))
            }
        };
}
