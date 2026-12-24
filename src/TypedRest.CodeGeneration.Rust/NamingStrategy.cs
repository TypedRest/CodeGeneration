using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust;

/// <summary>
/// The default <see cref="INamingStrategy"/> for Rust clients.
/// </summary>
/// <param name="serviceName">The service name to use for the entry endpoint.</param>
/// <param name="endpointModule">The module the endpoints are generated into.</param>
/// <param name="dtoModule">The module the DTOs are generated into, or an existing module providing them.</param>
/// <param name="untypedFallback">The type to use for schemas that carry no usable type information. Defaults to <c>serde_json::Value</c>.</param>
public class NamingStrategy(string serviceName, RsModule endpointModule, RsModule dtoModule, RsIdentifier? untypedFallback = null) : INamingStrategy
{
    /// <summary>The service name to use for the entry endpoint.</summary>
    protected readonly string ServiceName = serviceName;

    /// <summary>The module the endpoints are generated into.</summary>
    protected readonly RsModule EndpointModule = endpointModule;

    /// <summary>The module the DTOs are generated into, or an existing module providing them.</summary>
    protected readonly RsModule DtoModule = dtoModule;

    /// <summary>The type to use for schemas that carry no usable type information.</summary>
    protected readonly RsIdentifier UntypedFallback = untypedFallback ?? RsIdentifier.JsonValue;

    /// <inheritdoc/>
    public virtual string Method(string key)
        => MemberName(key) switch
        {
            // Already used for the constructor
            "new" => "new_",
            var name => name
        };

    /// <inheritdoc/>
    public virtual string Field(string key)
        => MemberName(key);

    private static string MemberName(string key)
        => RsSyntax.ToSnakeCase(key) is {Length: > 0} name ? RsSyntax.Identifier(name) : "unnamed";

    /// <inheritdoc/>
    public virtual RsIdentifier EndpointType(string key, IEndpoint endpoint, string? prefix = null)
    {
        string prefixed = prefix is null ? "" : Words.ToPascalCase(prefix);
        string name = endpoint switch
        {
            EntryEndpoint _ => Words.ToPascalCase(ServiceName) + "Client",
            IndexerEndpoint _ => prefixed + Words.ToPascalCase(key.Depluralize()) + "CollectionEndpoint",
            _ => prefixed + Words.ToPascalCase(key) + "Endpoint"
        };

        return new RsIdentifier(EndpointModule, name);
    }

    /// <inheritdoc/>
    public virtual RsIdentifier DtoType(string key)
    {
        var parts = key.Split(['.', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <= 1)
            return new RsIdentifier(DtoModule, RsSyntax.TypeName(key));

        var module = parts.Take(parts.Length - 1).Aggregate(DtoModule, (current, part) => current.Child(RsSyntax.ModuleName(part)));
        return new RsIdentifier(module, RsSyntax.TypeName(parts[parts.Length - 1]));
    }

    /// <inheritdoc/>
    public virtual RsIdentifier TypeFor(IOpenApiSchema? schema)
    {
        // A oneOf/anyOf with a single $ref or primitive variant, or an allOf with a single $ref, is just that schema, made nullable or documented
        if (schema?.GetWrappedSchema() is {} reference)
        {
            var referenceType = TypeFor(reference);
            return schema.IsNullable() ? referenceType.ToOption() : referenceType;
        }

        var type = (schema.GetTypeIdentifier(), schema?.Format) switch
        {
            _ when schema.IsMultiType() || schema.IsScalarUnion() => UntypedFallback,
            _ when schema.IsEnumReference() => DtoType(schema.GetReferenceId()!),
            ("string", "date-time") => RsIdentifier.DateTime,
            ("string", "date") => RsIdentifier.NaiveDate,
            ("string", "uuid" or "guid") => RsIdentifier.Uuid,
            ("string", _) => RsIdentifier.String,
            ("integer", "int32") => RsIdentifier.I32,
            ("integer", _) => RsIdentifier.I64,
            ("number", "float") => RsIdentifier.F32,
            ("number", _) => RsIdentifier.F64,
            ("boolean", _) => RsIdentifier.Bool,
            ("array", _) => RsIdentifier.VecOf(TypeFor(schema!.Items)),
            _ when schema.GetReferenceId() is {Length: > 0} id => DtoType(id),
            _ when schema?.AdditionalProperties is {} props => RsIdentifier.MapOf(TypeFor(props)),
            _ => UntypedFallback
        };

        return schema.IsNullable() ? type.ToOption() : type;
    }

    /// <summary>
    /// Turns a namespace-style value such as <c>MyCompany.MyService</c> into a generated module.
    /// </summary>
    internal static RsModule GeneratedModule(string? value)
        => (value ?? "").Split(['.', '/', ':'], StringSplitOptions.RemoveEmptyEntries)
                        .Aggregate(RsModule.Generated(""), (current, part) => current.Child(RsSyntax.ModuleName(part)));
}
