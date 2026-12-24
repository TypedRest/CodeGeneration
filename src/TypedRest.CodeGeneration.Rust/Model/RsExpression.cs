namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A Rust expression.
/// </summary>
public abstract class RsExpression
{
    /// <summary>
    /// Returns the Rust code for this expression.
    /// </summary>
    public abstract string ToCode(RsScope scope);

    /// <summary>
    /// Returns all types this expression refers to.
    /// </summary>
    public virtual IEnumerable<RsIdentifier> GetReferences() => [];
}

/// <summary>
/// A string literal.
/// </summary>
/// <param name="value">The value of the literal.</param>
public sealed class RsLiteral(string value) : RsExpression
{
    /// <summary>
    /// The value of the literal.
    /// </summary>
    public string Value { get; } = value;

    /// <inheritdoc/>
    public override string ToCode(RsScope scope) => RsSyntax.Quote(Value);
}

/// <summary>
/// Rust code that does not refer to any types, e.g. the name of a variable.
/// </summary>
/// <param name="code">The code.</param>
public sealed class RsRaw(string code) : RsExpression
{
    /// <summary>
    /// The code.
    /// </summary>
    public string Code { get; } = code;

    /// <inheritdoc/>
    public override string ToCode(RsScope scope) => Code;
}

/// <summary>
/// Calls an associated function of a type, e.g. <c>ElementEndpoint::new(self, "./contacts")</c>.
/// </summary>
/// <param name="type">The type to call the function on.</param>
/// <param name="function">The name of the function.</param>
public sealed class RsAssociatedCall(RsIdentifier type, string function) : RsExpression
{
    /// <summary>
    /// The type to call the function on.
    /// </summary>
    public RsIdentifier Type { get; } = type;

    /// <summary>
    /// The name of the function.
    /// </summary>
    public string Function { get; } = function;

    /// <summary>
    /// The arguments to pass to the function.
    /// </summary>
    public List<RsExpression> Arguments { get; } = [];

    /// <summary>
    /// Methods to call on the result one after another, e.g. to configure an endpoint.
    /// </summary>
    public List<RsMethodCall> Chain { get; } = [];

    /// <summary>
    /// Traits that have to be imported to be able to call the function.
    /// </summary>
    public List<RsIdentifier> Traits { get; } = [];

    /// <inheritdoc/>
    public override string ToCode(RsScope scope)
    {
        // The type arguments can be inferred from the context, unless there are more calls in between
        string typeArguments = scope.TypeArguments(Type);
        string turbofish = Chain.Count != 0 && typeArguments.Length != 0 ? "::" + typeArguments : "";

        return $"{scope.TypeName(Type)}{turbofish}::{Function}({string.Join(", ", Arguments.Select(x => x.ToCode(scope)))})"
             + string.Concat(Chain.Select(x => $"\n    .{x.Name}({x.Argument.ToCode(scope)})"));
    }

    /// <inheritdoc/>
    public override IEnumerable<RsIdentifier> GetReferences()
        => (Chain.Count == 0 ? [new RsIdentifier(Type.Module, Type.Name)] : Type.GetReferences())
          .Concat(Traits)
          .Concat(Arguments.SelectMany(x => x.GetReferences()))
          .Concat(Chain.SelectMany(x => x.Argument.GetReferences()));
}

/// <summary>
/// A call of a method taking a single argument.
/// </summary>
/// <param name="name">The name of the method.</param>
/// <param name="argument">The argument to pass to the method.</param>
public sealed class RsMethodCall(string name, RsExpression argument)
{
    /// <summary>
    /// The name of the method.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The argument to pass to the method.
    /// </summary>
    public RsExpression Argument { get; } = argument;
}
