namespace TypedRest.CodeGeneration.Jvm.Model;

/// <summary>
/// An expression in generated code.
/// </summary>
public abstract class JvmExpression
{
    /// <summary>
    /// Returns every type that has to be imported to write this expression.
    /// </summary>
    public abstract IEnumerable<JvmIdentifier> GetImports();

    /// <summary>
    /// Returns the expressions directly nested in this one.
    /// </summary>
    public virtual IEnumerable<JvmExpression> GetChildren() => [];

    /// <summary>
    /// Returns this expression and every expression nested in it, at any depth.
    /// </summary>
    public IEnumerable<JvmExpression> SelfAndDescendants()
        => GetChildren().SelectMany(x => x.SelfAndDescendants()).Prepend(this);
}

/// <summary>
/// A reference to a local variable or parameter, e.g. <c>referrer</c>.
/// </summary>
/// <param name="name">The name of the variable.</param>
public sealed class JvmName(string name) : JvmExpression
{
    /// <summary>
    /// The name of the variable.
    /// </summary>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => [];
}

/// <summary>
/// The <c>this</c> reference, which every child endpoint passes as its referrer.
/// </summary>
public sealed class JvmThis : JvmExpression
{
    /// <summary>
    /// The singleton instance.
    /// </summary>
    public static readonly JvmThis Instance = new();

    private JvmThis() {}

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => [];
}

/// <summary>
/// A string literal, e.g. the relative URI of an endpoint.
/// </summary>
/// <param name="value">The value of the literal, unescaped.</param>
public sealed class JvmLiteral(string value) : JvmExpression
{
    /// <summary>
    /// The value of the literal, unescaped.
    /// </summary>
    public string Value { get; } = value;

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => [];
}

/// <summary>
/// A <c>java.net.URI</c> built from a string literal.
/// </summary>
/// <param name="value">The value of the URI, unescaped.</param>
public sealed class JvmUriLiteral(string value) : JvmExpression
{
    /// <summary>
    /// The value of the URI, unescaped.
    /// </summary>
    public string Value { get; } = value;

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => JvmIdentifier.Uri.GetImports();
}

/// <summary>
/// The runtime type of an entity, which the endpoints need to deserialize it.
/// </summary>
/// <param name="type">The type to describe.</param>
/// <remarks>
/// Written as a <c>Class&lt;T&gt;</c> literal where that is possible. A generic type such as <c>List&lt;Contact&gt;</c>
/// has no class literal of its own, so it is written as a <c>java.lang.reflect.Type</c> keeping its type arguments.
/// </remarks>
public sealed class JvmTypeLiteral(JvmIdentifier type) : JvmExpression
{
    /// <summary>
    /// The type to describe.
    /// </summary>
    public JvmIdentifier Type { get; } = type;

    /// <summary>
    /// Indicates whether <see cref="Type"/> has type arguments, so a class literal cannot describe it.
    /// </summary>
    public bool IsGeneric => Type.TypeArguments.Count != 0;

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => Type.GetImports();
}

/// <summary>
/// The construction of an object, e.g. <c>ContactElementEndpoint(this, "contacts")</c>.
/// </summary>
/// <param name="type">The type to construct.</param>
public sealed class JvmNew(JvmIdentifier type) : JvmExpression
{
    /// <summary>
    /// The type to construct.
    /// </summary>
    public JvmIdentifier Type { get; } = type;

    /// <summary>
    /// The arguments to pass to the constructor.
    /// </summary>
    public List<JvmExpression> Arguments { get; } = [];

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports()
        => Type.GetImports().Concat(Arguments.SelectMany(x => x.GetImports()));

    /// <inheritdoc/>
    public override IEnumerable<JvmExpression> GetChildren() => Arguments;

    /// <summary>
    /// Indicates whether the type arguments of <see cref="Type"/> cannot be inferred from <see cref="Arguments"/>.
    /// </summary>
    /// <remarks>
    /// A <c>java.lang.reflect.Type</c> argument does not carry the type it describes the way a <c>Class&lt;T&gt;</c> does,
    /// so the type arguments have to be spelled out.
    /// </remarks>
    public bool RequiresTypeArguments
        => Type.TypeArguments.Count != 0 && Arguments.OfType<JvmTypeLiteral>().Any(x => x.IsGeneric);
}

/// <summary>
/// A lambda taking a referrer and a relative URI and returning an endpoint.
/// </summary>
/// <param name="body">The expression the lambda returns.</param>
/// <param name="level">How many factories are nested in this one, counting itself. Factories that enclose other factories need parameter names of their own, since Java does not allow a lambda parameter to shadow an enclosing one.</param>
public sealed class JvmElementFactory(JvmExpression body, int level = 1) : JvmExpression
{
    /// <summary>
    /// The name of the referrer parameter of a factory that encloses no other factory.
    /// </summary>
    public const string ReferrerParameter = "elementReferrer";

    /// <summary>
    /// The name of the relative URI parameter of a factory that encloses no other factory.
    /// </summary>
    public const string RelativeUriParameter = "elementUri";

    /// <summary>
    /// How many factories are nested in this one, counting itself.
    /// </summary>
    public int Level { get; } = level;

    /// <summary>
    /// The name of this factory's referrer parameter, unique among the factories nested in it.
    /// </summary>
    public string Referrer => ReferrerFor(Level);

    /// <summary>
    /// The name of this factory's relative URI parameter, unique among the factories nested in it.
    /// </summary>
    public string RelativeUri => RelativeUriFor(Level);

    /// <summary>
    /// Returns the name of the referrer parameter of a factory at <paramref name="level"/> (see <see cref="Level"/>).
    /// </summary>
    public static string ReferrerFor(int level) => ParameterName(ReferrerParameter, level);

    /// <summary>
    /// Returns the name of the relative URI parameter of a factory at <paramref name="level"/> (see <see cref="Level"/>).
    /// </summary>
    public static string RelativeUriFor(int level) => ParameterName(RelativeUriParameter, level);

    /// <summary>
    /// Returns the <see cref="Level"/> a factory gets when it is wrapped around <paramref name="body"/>.
    /// </summary>
    public static int LevelFor(IEnumerable<JvmExpression> body)
        => 1 + body.SelectMany(x => x.SelfAndDescendants())
                   .OfType<JvmElementFactory>()
                   .Select(x => x.Level)
                   .DefaultIfEmpty(0)
                   .Max();

    private static string ParameterName(string name, int level)
        => level == 1 ? name : name + level;

    /// <summary>
    /// The expression the lambda returns, in terms of <see cref="Referrer"/> and <see cref="RelativeUri"/>.
    /// </summary>
    public JvmExpression Body { get; } = body;

    /// <inheritdoc/>
    public override IEnumerable<JvmIdentifier> GetImports() => Body.GetImports();

    /// <inheritdoc/>
    public override IEnumerable<JvmExpression> GetChildren() => [Body];
}
