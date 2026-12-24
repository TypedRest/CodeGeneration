namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// A reference to a Rust type, trait or derive macro.
/// </summary>
/// <param name="module">The module the type is imported from, or <c>null</c> for primitive types.</param>
/// <param name="name">The name of the type.</param>
public sealed class RsIdentifier(RsModule? module, string name)
{
    /// <summary>
    /// The module the type is imported from, or <c>null</c> for primitive types.
    /// </summary>
    public RsModule? Module { get; } = module;

    /// <summary>
    /// The name of the type.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    /// Indicates whether the type is part of the standard prelude and can therefore be used without importing it.
    /// </summary>
    public bool InPrelude { get; private set; }

    /// <summary>
    /// Generic type arguments for the type.
    /// </summary>
    public List<RsIdentifier> TypeArguments { get; } = [];

    private static RsIdentifier Primitive(string name) => new(null, name);
    private static RsIdentifier Prelude(string module, string name) => new(RsModule.External(module), name) {InPrelude = true};

    /// <summary>The <c>bool</c> type.</summary>
    public static RsIdentifier Bool => Primitive("bool");

    /// <summary>The <c>str</c> type.</summary>
    public static RsIdentifier Str => Primitive("str");

    /// <summary>The <c>i32</c> type.</summary>
    public static RsIdentifier I32 => Primitive("i32");

    /// <summary>The <c>i64</c> type.</summary>
    public static RsIdentifier I64 => Primitive("i64");

    /// <summary>The <c>f32</c> type.</summary>
    public static RsIdentifier F32 => Primitive("f32");

    /// <summary>The <c>f64</c> type.</summary>
    public static RsIdentifier F64 => Primitive("f64");

    /// <summary>The <c>String</c> type.</summary>
    public static RsIdentifier String => Prelude("std::string", "String");

    /// <summary>The <c>Result</c> type of the standard library.</summary>
    public static RsIdentifier Result => Prelude("std::result", "Result");

    /// <summary>The <c>TryFrom</c> trait.</summary>
    public static RsIdentifier TryFrom => Prelude("std::convert", "TryFrom");

    /// <summary>The <c>From</c> trait.</summary>
    public static RsIdentifier From => Prelude("std::convert", "From");

    /// <summary>The <c>Default</c> trait and derive macro.</summary>
    public static RsIdentifier Default => Prelude("std::default", "Default");

    /// <summary>The <c>Deref</c> trait.</summary>
    public static RsIdentifier Deref => new(RsModule.External("std::ops"), "Deref");

    /// <summary>The <c>DerefMut</c> trait.</summary>
    public static RsIdentifier DerefMut => new(RsModule.External("std::ops"), "DerefMut");

    /// <summary>serde's <c>Serialize</c> derive macro.</summary>
    public static RsIdentifier Serialize => new(RsModule.External("serde"), "Serialize");

    /// <summary>serde's <c>Deserialize</c> derive macro.</summary>
    public static RsIdentifier Deserialize => new(RsModule.External("serde"), "Deserialize");

    /// <summary>serde_json's <c>Value</c> type, holding any JSON value.</summary>
    public static RsIdentifier JsonValue => new(RsModule.External("serde_json"), "Value");

    /// <summary>uuid's <c>Uuid</c> type.</summary>
    public static RsIdentifier Uuid => new(RsModule.External("uuid"), "Uuid");

    /// <summary>chrono's <c>NaiveDate</c> type, a date without a time zone.</summary>
    public static RsIdentifier NaiveDate => new(RsModule.External("chrono"), "NaiveDate");

    /// <summary>chrono's <c>DateTime</c> type, keeping the UTC offset sent by the server.</summary>
    public static RsIdentifier DateTime => new(RsModule.External("chrono"), "DateTime") {TypeArguments = {new(RsModule.External("chrono"), "FixedOffset")}};

    /// <summary>
    /// A <c>Vec</c> of <paramref name="item"/>s.
    /// </summary>
    public static RsIdentifier VecOf(RsIdentifier item)
        => new(RsModule.External("std::vec"), "Vec") {InPrelude = true, TypeArguments = {item}};

    /// <summary>
    /// A <c>HashMap</c> from strings to <paramref name="value"/>s.
    /// </summary>
    public static RsIdentifier MapOf(RsIdentifier value)
        => new(RsModule.External("std::collections"), "HashMap") {TypeArguments = {String, value}};

    /// <summary>
    /// The bare <c>Option</c> type, without a type argument.
    /// </summary>
    internal static RsIdentifier Option => Prelude("std::option", "Option");

    /// <summary>
    /// Returns this type wrapped in an <c>Option</c>, unless it already is one.
    /// </summary>
    public RsIdentifier ToOption()
    {
        if (IsOption) return this;

        var option = Option;
        option.TypeArguments.Add(this);
        return option;
    }

    /// <summary>
    /// Returns this type wrapped in a <c>Box</c>. For an <c>Option</c>, its content is wrapped instead.
    /// </summary>
    public RsIdentifier ToBox()
        => IsOption
            ? TypeArguments[0].ToBox().ToOption()
            : new(RsModule.External("std::boxed"), "Box") {InPrelude = true, TypeArguments = {this}};

    /// <summary>
    /// Indicates whether this is an <c>Option</c>.
    /// </summary>
    public bool IsOption => IsSameType(Option);

    /// <summary>
    /// Indicates whether this is a <c>Vec</c> or <c>HashMap</c>.
    /// </summary>
    public bool IsCollection => IsSameType(VecOf(this)) || IsSameType(MapOf(this));

    /// <summary>
    /// Indicates whether this and <paramref name="other"/> refer to the same type, ignoring any type arguments.
    /// </summary>
    public bool IsSameType(RsIdentifier other)
        => Name == other.Name && Equals(Module, other.Module);

    /// <summary>
    /// Indicates whether this and <paramref name="other"/> are the same type, including all type arguments.
    /// </summary>
    public bool Matches(RsIdentifier other)
        => IsSameType(other)
        && TypeArguments.Count == other.TypeArguments.Count
        && TypeArguments.Zip(other.TypeArguments, (x, y) => x.Matches(y)).All(x => x);

    /// <summary>
    /// Returns this type followed by all types used as (nested) type arguments.
    /// </summary>
    public IEnumerable<RsIdentifier> GetReferences()
        => new[] {this}.Concat(TypeArguments.SelectMany(x => x.GetReferences()));

    /// <summary>
    /// Returns the type expression using only short names, e.g. <c>ElementEndpoint&lt;Contact&gt;</c>. Generated code uses
    /// <see cref="RsScope.TypeExpression"/> instead, which also handles types with the same name.
    /// </summary>
    public override string ToString()
        => TypeArguments.Count == 0 ? Name : $"{Name}<{string.Join(", ", TypeArguments)}>";
}
