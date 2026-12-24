namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A Rust struct wrapping an endpoint type to add child endpoints to it.
/// </summary>
/// <param name="identifier">The name of the struct and the module it is declared in.</param>
/// <param name="innerType">The endpoint type being wrapped.</param>
public sealed class RsEndpoint(RsIdentifier identifier, RsIdentifier innerType) : IRsType
{
    /// <inheritdoc/>
    public RsIdentifier Identifier { get; } = identifier;

    /// <summary>
    /// The endpoint type being wrapped.
    /// </summary>
    public RsIdentifier InnerType { get; } = innerType;

    /// <inheritdoc/>
    public string? Summary { get; set; }

    /// <inheritdoc/>
    public bool Deprecated { get; set; }

    /// <summary>
    /// The <c>new</c> function. Leave this <c>null</c> to not generate one.
    /// </summary>
    public RsFunction? Constructor { get; set; }

    /// <summary>
    /// The implementation of a trait for creating the endpoint. Leave this <c>null</c> to not generate one.
    /// </summary>
    public RsTraitImplementation? Conversion { get; set; }

    /// <summary>
    /// Methods providing the child endpoints.
    /// </summary>
    public List<RsGetter> Getters { get; } = [];

    /// <inheritdoc/>
    public IEnumerable<RsIdentifier> GetReferences()
        => new[] {InnerType, RsIdentifier.Deref, RsIdentifier.DerefMut}
          .Concat(Constructor?.GetReferences() ?? [])
          .Concat(Conversion?.GetReferences() ?? [])
          .Concat(Getters.SelectMany(x => x.GetReferences()));

    /// <inheritdoc/>
    public void Write(RsWriter writer)
    {
        var scope = writer.Scope;

        writer.WriteDocs(Summary, Deprecated);
        writer.WriteLine("#[derive(Debug)]");
        writer.WriteLine($"pub struct {Identifier.Name}({scope.TypeExpression(InnerType)});");

        if (Constructor != null || Getters.Count != 0)
        {
            writer.WriteLine();
            using (writer.Block($"impl {Identifier.Name}"))
            {
                Constructor?.Write(writer, "pub ");
                for (int i = 0; i < Getters.Count; i++)
                {
                    if (i != 0 || Constructor != null) writer.WriteLine();
                    Getters[i].Write(writer);
                }
            }
        }

        writer.WriteLine();
        using (writer.Block($"impl {scope.TypeName(RsIdentifier.Deref)} for {Identifier.Name}"))
        {
            writer.WriteLine($"type Target = {scope.TypeExpression(InnerType)};");
            writer.WriteLine();
            using (writer.Block("fn deref(&self) -> &Self::Target"))
                writer.WriteLine("&self.0");
        }

        writer.WriteLine();
        using (writer.Block($"impl {scope.TypeName(RsIdentifier.DerefMut)} for {Identifier.Name}"))
        using (writer.Block("fn deref_mut(&mut self) -> &mut Self::Target"))
            writer.WriteLine("&mut self.0");

        if (Conversion != null)
        {
            writer.WriteLine();
            Conversion.Write(writer, Identifier.Name);
        }
    }
}

/// <summary>
/// A method of a <see cref="RsEndpoint"/> providing a child endpoint.
/// </summary>
/// <param name="name">The name of the method.</param>
/// <param name="type">The type of the child endpoint.</param>
/// <param name="body">The expression creating the child endpoint.</param>
public sealed class RsGetter(string name, RsIdentifier type, RsExpression body)
{
    /// <summary>
    /// The name of the method.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The type of the child endpoint.
    /// </summary>
    public RsIdentifier Type { get; } = type;

    /// <summary>
    /// The expression creating the child endpoint.
    /// </summary>
    public RsExpression Body { get; } = body;

    /// <summary>
    /// A description of the child endpoint for a doc comment.
    /// </summary>
    public string? Summary { get; set; }

    /// <summary>
    /// Returns a copy of the method with a different name.
    /// </summary>
    public RsGetter WithName(string name)
        => new(name, Type, Body) {Summary = Summary};

    internal IEnumerable<RsIdentifier> GetReferences()
        => Body.GetReferences().Concat([Type]);

    internal void Write(RsWriter writer)
    {
        writer.WriteDocs(Summary);
        using (writer.Block($"pub fn {Name}(&self) -> {writer.Scope.TypeExpression(Type)}"))
            writer.WriteLine(Body.ToCode(writer.Scope));
    }
}

/// <summary>
/// An associated function creating a <see cref="RsEndpoint"/>.
/// </summary>
/// <param name="name">The name of the function.</param>
/// <param name="body">The expression creating the wrapped endpoint.</param>
public sealed class RsFunction(string name, RsExpression body)
{
    /// <summary>
    /// The name of the function.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The parameters of the function.
    /// </summary>
    public List<RsParameter> Parameters { get; } = [];

    /// <summary>
    /// The expression creating the wrapped endpoint.
    /// </summary>
    public RsExpression Body { get; } = body;

    /// <summary>
    /// The <c>Result</c> type to return if the <see cref="Body"/> can fail, <c>null</c> if it can't.
    /// </summary>
    public RsIdentifier? Result { get; set; }

    /// <summary>
    /// A description of the function for a doc comment.
    /// </summary>
    public string? Summary { get; set; }

    internal IEnumerable<RsIdentifier> GetReferences()
        => Parameters.Select(x => x.Type)
                     .Concat(Body.GetReferences())
                     .Concat(Result == null ? [] : [Result]);

    internal void Write(RsWriter writer, string visibility = "")
    {
        writer.WriteDocs(Summary);

        string parameters = string.Join(", ", Parameters.Select(x => $"{x.Name}: {x.Prefix}{writer.Scope.TypeExpression(x.Type)}"));
        string body = Body.ToCode(writer.Scope);
        using (writer.Block($"{visibility}fn {Name}({parameters}) -> {(Result == null ? "Self" : $"{writer.Scope.TypeName(Result)}<Self>")}"))
        {
            writer.WriteLine(
                Result != null ? $"Ok(Self({body}?))"
                : body.Contains("\n") ? $"Self(\n    {body.Replace("\n", "\n    ")},\n)"
                : $"Self({body})");
        }
    }
}

/// <summary>
/// A parameter of a <see cref="RsFunction"/>.
/// </summary>
/// <param name="name">The name of the parameter.</param>
/// <param name="prefix">The code in front of the type, e.g. <c>&amp;</c> or <c>&amp;impl </c>.</param>
/// <param name="type">The type of the parameter.</param>
public sealed class RsParameter(string name, string prefix, RsIdentifier type)
{
    /// <summary>
    /// The name of the parameter.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// The code in front of the type, e.g. <c>&amp;</c> or <c>&amp;impl </c>.
    /// </summary>
    public string Prefix { get; } = prefix;

    /// <summary>
    /// The type of the parameter.
    /// </summary>
    public RsIdentifier Type { get; } = type;
}

/// <summary>
/// The implementation of a trait with a single function.
/// </summary>
/// <param name="trait">The trait to implement.</param>
/// <param name="function">The function required by the trait.</param>
public sealed class RsTraitImplementation(RsIdentifier trait, RsFunction function)
{
    /// <summary>
    /// The trait to implement.
    /// </summary>
    public RsIdentifier Trait { get; } = trait;

    /// <summary>
    /// The function required by the trait.
    /// </summary>
    public RsFunction Function { get; } = function;

    internal IEnumerable<RsIdentifier> GetReferences()
        => new[] {Trait}.Concat(Function.GetReferences());

    internal void Write(RsWriter writer, string typeName)
    {
        using (writer.Block($"impl {writer.Scope.TypeExpression(Trait)} for {typeName}"))
            Function.Write(writer);
    }
}
