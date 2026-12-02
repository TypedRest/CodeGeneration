using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Endpoints;
using TypedRest.CodeGeneration.Endpoints.Generic;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.CSharp;

/// <summary>
/// The default <see cref="INamingStrategy"/> for C# clients.
/// </summary>
/// <param name="serviceName">The service name to use for the entry endpoint.</param>
/// <param name="endpointNamespace">The namespace to place endpoint types in.</param>
/// <param name="dtoNamespace">The namespace to place DTO types in.</param>
/// <param name="untypedFallback">The type to use for schemas that carry no usable type information. Must match the serializer the DTOs are annotated for (see <see cref="JsonAttributes.UntypedObject"/>). Defaults to Newtonsoft's <c>JObject</c>.</param>
public class NamingStrategy(string serviceName, string endpointNamespace, string dtoNamespace, CSharpIdentifier? untypedFallback = null) : INamingStrategy
{
    protected readonly string ServiceName = serviceName;
    protected readonly string EndpointNamespace = endpointNamespace;
    protected readonly string DtoNamespace = dtoNamespace;

    /// <summary>The type to use for schemas that carry no usable type information.</summary>
    protected readonly CSharpIdentifier UntypedFallback = untypedFallback ?? new NewtonsoftAttributes().UntypedObject;

    public virtual string Property(string key)
        => Normalize(key);

    public virtual CSharpIdentifier EndpointType(string key, IEndpoint endpoint, string? prefix = null)
    {
        string prefixed = prefix is null ? "" : Normalize(prefix);
        return new(
            EndpointNamespace,
            endpoint switch
            {
                EntryEndpoint _ => ServiceName + "Client",
                IndexerEndpoint _ => prefixed + Normalize(key.Depluralize()) + "CollectionEndpoint",
                _ => prefixed + Normalize(key) + "Endpoint"
            });
    }

    public virtual CSharpIdentifier DtoType(string key)
    {
        var parts = key.Split(['.', '/'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length <= 1)
            return new(DtoNamespace, Normalize(key));

        string subNamespace = string.Join(".", parts.Take(parts.Length - 1).Select(Normalize));
        return new($"{DtoNamespace}.{subNamespace}", Normalize(parts[parts.Length - 1]));
    }

    public virtual CSharpIdentifier TypeFor(IOpenApiSchema? schema, bool nullableReferenceTypes = true)
    {
        var type = (schema.GetTypeIdentifier(), schema?.Format) switch
        {
            ("string", "uri") => CSharpIdentifier.Uri,
            ("string", "uuid" or "guid") => Guid,
            ("string", "date-time") => DateTimeOffset,
            ("string", "date") => DateTime,
            ("string", "time" or "duration") => TimeSpan,
            ("string", _) => CSharpIdentifier.String,
            ("integer", "int64") => CSharpIdentifier.Long,
            ("integer", _) => CSharpIdentifier.Int,
            ("number", "float") => CSharpIdentifier.Float,
            ("number", "decimal") => Decimal,
            ("number", _) => CSharpIdentifier.Double,
            ("boolean", _) => CSharpIdentifier.Bool,
            ("array", _) => CSharpIdentifier.ListOf(TypeFor(schema!.Items, nullableReferenceTypes)),
            _ when schema.GetReferenceId() is {Length: > 0} id => DtoType(id),
            _ when schema?.AdditionalProperties is {} props => CSharpIdentifier.DictionaryOf(CSharpIdentifier.String, TypeFor(props, nullableReferenceTypes)),
            _ => UntypedFallback
        };

        bool isValueType = schema.GetTypeIdentifier() is "integer" or "number" or "boolean" || schema.HasValueTypeFormat();
        return schema.IsNullable() && (nullableReferenceTypes || isValueType)
            ? type.ToNullable()
            : type;
    }

    private static CSharpIdentifier Guid => new("System", "Guid");
    private static CSharpIdentifier DateTime => new("System", "DateTime");
    private static CSharpIdentifier DateTimeOffset => new("System", "DateTimeOffset");
    private static CSharpIdentifier TimeSpan => new("System", "TimeSpan");
    private static CSharpIdentifier Decimal => new(null, "decimal");

    protected virtual string Normalize(string key)
        => Words.ToPascalCase(key);
}
