using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Rust.Dtos;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Endpoints;

/// <summary>
/// Common base class for <see cref="IBuilder{TEndpoint}"/>s for <see cref="CollectionEndpoint"/> and derived types.
/// </summary>
/// <typeparam name="TEndpoint">The type of <see cref="CollectionEndpoint"/> to generate code for.</typeparam>
public abstract class CollectionBuilderBase<TEndpoint> : BuilderBase<TEndpoint>
    where TEndpoint : CollectionEndpoint
{
    /// <summary>
    /// The name of the TypedRest type, e.g. <c>CollectionEndpoint</c>.
    /// </summary>
    protected abstract string TypeName { get; }

    /// <inheritdoc/>
    protected override (RsIdentifier type, IEnumerable<IRsType> additionalTypes) GetInnerType(string key, TEndpoint endpoint, IEndpointGenerator generator)
    {
        var type = GetInnerType(endpoint, generator);
        if (endpoint.Element == null) return (type, []);

        endpoint.Element.Schema ??= endpoint.Schema;
        var (getter, types) = generator.Generate(EndpointTree.ElementKey(key), endpoint.Element);

        // The default type argument already is a plain element endpoint for the same entity
        if (!getter.Type.Matches(TypedRestCrate.Type("ElementEndpoint", type.TypeArguments[0])))
            type.TypeArguments.Add(getter.Type);

        return (type, types);
    }

    /// <inheritdoc/>
    protected override RsIdentifier GetInnerType(TEndpoint endpoint, IEndpointGenerator generator)
        => TypedRestCrate.Type(TypeName, generator.Naming.TypeFor(endpoint.Schema ?? throw new InvalidOperationException($"Missing schema for {endpoint}.")));

    /// <inheritdoc/>
    protected override IEnumerable<RsMethodCall> GetConfiguration(TEndpoint endpoint, IEndpointGenerator generator)
    {
        if (generator.InferIds && GetIdExpression(endpoint.Schema!, generator.Naming) is {} id)
            yield return new RsMethodCall("with_id", new RsRaw($"|x| {id}"));
    }

    /// <summary>
    /// Returns an expression determining the ID of an entity called <c>x</c> as a <c>String</c>.
    /// </summary>
    /// <returns>The expression; <c>null</c> if the entity has no property called <c>id</c> or it has an unsuitable type.</returns>
    /// <remarks>TypedRest treats an empty string like a missing ID.</remarks>
    private static string? GetIdExpression(IOpenApiSchema schema, INamingStrategy naming)
    {
        if (!schema.ResolveWrapperReference().IsObjectTypeReference() || naming.TypeFor(schema).IsOption) return null;

        var property = DtoProperty.Of(schema.ResolveWrapperReference(), naming)
                                  .FirstOrDefault(x => x.Key.Equals("id", StringComparison.OrdinalIgnoreCase));
        if (property == null) return null;

        // Enums defined inline get a type of their own
        if ((property.Schema.GetInlineWrappedSchema() ?? property.Schema).NeedsOwnType()) return null;

        var type = naming.TypeFor(property.Schema);
        bool isOptional = type.IsOption || !property.Required;
        if (type.IsOption) type = type.TypeArguments[0];

        string field = "x." + property.FieldName;
        if (type.IsSameType(RsIdentifier.String))
            return isOptional ? $"{field}.clone().unwrap_or_default()" : $"{field}.clone()";
        if (type.IsSameType(RsIdentifier.I32) || type.IsSameType(RsIdentifier.I64) || type.IsSameType(RsIdentifier.Uuid))
            return isOptional ? $"{field}.map(|id| id.to_string()).unwrap_or_default()" : $"{field}.to_string()";
        return null;
    }
}
