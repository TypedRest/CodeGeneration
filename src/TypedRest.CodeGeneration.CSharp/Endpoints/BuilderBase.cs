using NanoByte.CodeGeneration;
using TypedRest.CodeGeneration.Endpoints;

namespace TypedRest.CodeGeneration.CSharp.Endpoints;

/// <summary>
/// Common base class for <see cref="IBuilder{TEndpoint}"/>s.
/// </summary>
/// <typeparam name="TEndpoint">The type of <see cref="IEndpoint"/> to generate code for.</typeparam>
public abstract class BuilderBase<TEndpoint> : IBuilder<TEndpoint>
    where TEndpoint : IEndpoint
{
    public (CSharpProperty property, IEnumerable<ICSharpType> types) Build(string key, IEndpoint endpoint, IEndpointGenerator generator)
        => Build(key, (TEndpoint)endpoint, generator);

    public (CSharpProperty property, IEnumerable<ICSharpType> types) Build(string key, TEndpoint endpoint, IEndpointGenerator generator)
    {
        var types = new List<ICSharpType>();
        var implementationType = GetImplementationType(endpoint, generator.Naming);

        var (additionalTypes, typeArguments) = GetAdditional(key, endpoint, generator);
        types.AddRange(additionalTypes);
        implementationType.TypeArguments.AddRange(typeArguments);

        var objectCreation = new CSharpObjectCreation(implementationType);
        objectCreation.Parameters.AddRange(GetParameters(endpoint, generator));

        var interfaceType = GetInterfaceType(implementationType, generator.WithInterfaces);

        if (endpoint.Children.Count > 0)
        {
            var customImplementation = CustomImplementation(key, endpoint, objectCreation, types, generator);
            types.Add(customImplementation);
            objectCreation = customImplementation.ToObjectCreation();

            if (generator.WithInterfaces)
            {
                var customInterface = CustomInterface(endpoint, interfaceType, customImplementation);
                types.Add(customInterface);
                AddInterfaceAdapters(customImplementation, interfaceType);
                interfaceType = customInterface.Identifier;
            }
            else
                interfaceType = customImplementation.Identifier;
        }

        var property = new CSharpProperty(interfaceType, generator.Naming.Property(key))
        {
            GetterExpression = objectCreation,
            Summary = XmlDocConverter.ToSummary(endpoint.Description)
        };

        return (property, types);
    }

    private static CSharpClass CustomImplementation(string key, TEndpoint endpoint, CSharpObjectCreation baseConstructor, List<ICSharpType> types, IEndpointGenerator generator)
    {
        var customImplementation = new CSharpClass(generator.EndpointType(key, endpoint))
        {
            Summary = XmlDocConverter.ToSummary(endpoint.Description),
            Attributes = {Attributes.GeneratedCode},
            BaseConstructor = baseConstructor
        };

        generator.PushParent(key);
        try
        {
            foreach ((string childKey, var childEndpoint) in endpoint.Children)
            {
                var (property, additionalTypes) = generator.Generate(childKey, childEndpoint);
                customImplementation.Properties.Add(property);
                types.AddRange(additionalTypes);
            }
        }
        finally
        {
            generator.PopParent();
        }

        return customImplementation;
    }

    private static CSharpInterface CustomInterface(TEndpoint endpoint, CSharpIdentifier interfaceType, CSharpClass implementation)
    {
        var endpointInterface = new CSharpInterface(implementation.Identifier.ToInterface())
        {
            Summary = XmlDocConverter.ToSummary(endpoint.Description),
            Attributes = {Attributes.GeneratedCode},
            Interfaces = {interfaceType}
        };
        foreach (var property in implementation.Properties)
            endpointInterface.Properties.Add(new CSharpProperty(property.Type, property.Name) {Summary = property.Summary});

        implementation.Interfaces.Add(endpointInterface.Identifier);

        return endpointInterface;
    }

    protected virtual (IEnumerable<ICSharpType> types, IEnumerable<CSharpIdentifier> typeArguments) GetAdditional(string key, TEndpoint endpoint, IEndpointGenerator generator)
        => (Enumerable.Empty<CSharpType>(), Enumerable.Empty<CSharpIdentifier>());

    /// <summary>
    /// Adds explicit interface implementations to a generated class for members that it inherits with concrete
    /// endpoint types while <paramref name="interfaceType"/> declares them with the corresponding interface types
    /// (e.g. an indexer returning <c>IFooEndpoint</c> rather than <c>FooEndpoint</c>).
    /// </summary>
    /// <param name="implementation">The generated class to add the members to.</param>
    /// <param name="interfaceType">The endpoint interface the generated interface derives from.</param>
    protected virtual void AddInterfaceAdapters(CSharpClass implementation, CSharpIdentifier interfaceType) {}

    protected abstract CSharpIdentifier GetImplementationType(TEndpoint endpoint, INamingStrategy naming);

    /// <summary>
    /// Returns the type of an entity an endpoint transfers, to use as a type argument of the endpoint.
    /// </summary>
    /// <remarks>
    /// Only value types are marked as nullable, e.g. <c>int?</c>. A nullable reference type such as <c>Contact?</c> would violate
    /// the <c>class</c> constraint of endpoints like <c>ElementEndpoint&lt;TEntity&gt;</c> (CS8634) and needs a nullable context
    /// the generated endpoints do not have (CS8669).
    /// </remarks>
    protected static CSharpIdentifier EntityType(INamingStrategy naming, IOpenApiSchema schema)
        => naming.TypeFor(schema, nullableReferenceTypes: false);

    protected virtual CSharpIdentifier GetInterfaceType(CSharpIdentifier implementationType, bool withInterfaces)
        => implementationType.ToInterface();

    protected virtual IEnumerable<CSharpParameter> GetParameters(TEndpoint endpoint, IEndpointGenerator generator) =>
    [
        new CSharpParameter(new CSharpIdentifier(Namespace.Name, "IEndpoint"), "referrer") { Value = new ThisReference() },
        new CSharpParameter(endpoint.Uri == null ? CSharpIdentifier.Uri : CSharpIdentifier.String, "relativeUri") { Value = endpoint.Uri }
    ];
}
