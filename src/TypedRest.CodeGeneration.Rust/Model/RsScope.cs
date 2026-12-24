namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// Decides how the code in a file refers to types: by their short name wherever possible, or by their full path if
/// multiple types with the same name are used, e.g. a DTO called <c>Option</c> next to the one from the standard library.
/// </summary>
public sealed class RsScope
{
    private readonly RsModule _module;
    private readonly HashSet<string> _ambiguousNames = [];
    private readonly HashSet<string> _declaredNames;

    /// <summary>
    /// Creates the scope of a file.
    /// </summary>
    /// <param name="module">The generated module holding the file.</param>
    /// <param name="types">The types declared in the file.</param>
    public RsScope(RsModule module, IReadOnlyCollection<IRsType> types)
    {
        _module = module;
        _declaredNames = [..types.Select(x => x.Identifier.Name)];

        var byName = types.SelectMany(x => x.GetReferences())
                          .SelectMany(x => x.GetReferences())
                          .Where(x => x.Module != null && !IsDeclared(x))
                          .GroupBy(x => x.Name);

        var imports = new List<RsIdentifier>();
        foreach (var group in byName)
        {
            var distinct = group.GroupBy(x => x.Module!).Select(x => x.First()).ToList();
            if (distinct.Count > 1 || _declaredNames.Contains(group.Key)) _ambiguousNames.Add(group.Key);
            else if (!distinct[0].InPrelude) imports.Add(distinct[0]);
        }

        Imports = imports;
    }

    /// <summary>
    /// The types that have to be imported for <see cref="TypeExpression"/> to be able to use their short names.
    /// </summary>
    public IReadOnlyList<RsIdentifier> Imports { get; }

    /// <summary>
    /// Returns the name to refer to a type by, without any type arguments.
    /// </summary>
    public string TypeName(RsIdentifier type)
        => type.Module == null || IsDeclared(type) || !_ambiguousNames.Contains(type.Name)
            ? type.Name
            : $"{type.Module.PathFrom(_module)}::{type.Name}";

    /// <summary>
    /// Returns the expression for a type, including any type arguments, e.g. <c>ElementEndpoint&lt;Contact&gt;</c>.
    /// </summary>
    public string TypeExpression(RsIdentifier type)
        => TypeName(type) + TypeArguments(type);

    /// <summary>
    /// Returns the type arguments of a type including the angle brackets, or an empty string if there are none.
    /// </summary>
    public string TypeArguments(RsIdentifier type)
        => type.TypeArguments.Count == 0
            ? ""
            : $"<{string.Join(", ", type.TypeArguments.Select(TypeExpression))}>";

    private bool IsDeclared(RsIdentifier type)
        => _module.Equals(type.Module) && _declaredNames.Contains(type.Name);
}
