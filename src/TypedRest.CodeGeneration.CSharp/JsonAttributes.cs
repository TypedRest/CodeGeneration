using NanoByte.CodeGeneration;

namespace TypedRest.CodeGeneration.CSharp;

/// <summary>
/// Supplies the attributes that carry wire names on generated DTOs, for one specific JSON serializer.
/// </summary>
/// <remarks>
/// TypedRest for .NET serializes with Newtonsoft.Json out of the box; System.Text.Json is available through the
/// <c>TypedRest.SystemTextJson</c> package. The two read entirely different attributes, so a DTO annotated for one
/// silently falls back to its C# member names under the other.
/// </remarks>
public abstract class JsonAttributes
{
    /// <summary>
    /// Newtonsoft.Json, used by the <c>TypedRest</c> package by default.
    /// </summary>
    public const string Newtonsoft = "newtonsoft";

    /// <summary>
    /// System.Text.Json, used through the <c>TypedRest.SystemTextJson</c> package.
    /// </summary>
    public const string SystemTextJson = "system-text-json";

    /// <summary>
    /// The serializer names <see cref="For"/> accepts, most preferred first.
    /// </summary>
    public static IReadOnlyCollection<string> Names => [Newtonsoft, SystemTextJson];

    /// <summary>
    /// Returns the attributes for <paramref name="name"/>, or the default serializer if it is <c>null</c>.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="name"/> is not one of <see cref="Names"/>.</exception>
    public static JsonAttributes For(string? name)
        => name switch
        {
            null or Newtonsoft => new NewtonsoftAttributes(),
            SystemTextJson => new SystemTextJsonAttributes(),
            _ => throw new ArgumentException($"Unknown serializer '{name}'. Expected one of: {string.Join(", ", Names)}.", nameof(name))
        };

    /// <summary>
    /// The name of the serializer these attributes are for.
    /// </summary>
    public abstract string Serializer { get; }

    /// <summary>
    /// The runtime serializer the entry endpoint has to be constructed with, or <c>null</c> if it is the one TypedRest for .NET uses by default.
    /// </summary>
    public abstract CSharpIdentifier? RuntimeSerializer { get; }

    /// <summary>
    /// The serializer's mutable JSON object type, used for schemas that carry no usable type information.
    /// </summary>
    public abstract CSharpIdentifier UntypedObject { get; }

    /// <summary>
    /// The serializer's JSON value type, used for properties with conflicting union alternatives.
    /// </summary>
    public virtual CSharpIdentifier UntypedValue => UntypedObject;

    /// <summary>
    /// Carries the wire name of a property whose C# name differs from it.
    /// </summary>
    public abstract CSharpAttribute PropertyName(string name);

    /// <summary>
    /// Carries the wire name of an enum value whose C# name differs from it.
    /// </summary>
    public abstract CSharpAttribute EnumMemberName(string name);

    /// <summary>
    /// Makes the serializer read and write an enum with string values by its <see cref="EnumMemberName"/>s, or <c>null</c> if the runtime serializer already does so by default.
    /// </summary>
    /// <param name="enumType">The enum the attribute is applied to.</param>
    public virtual CSharpAttribute? StringEnumConverter(CSharpIdentifier enumType) => null;
}

/// <summary>
/// Annotates DTOs for Newtonsoft.Json.
/// </summary>
public sealed class NewtonsoftAttributes : JsonAttributes
{
    /// <inheritdoc/>
    public override string Serializer => Newtonsoft;

    /// <inheritdoc/>
    public override CSharpIdentifier? RuntimeSerializer => null;

    /// <inheritdoc/>
    public override CSharpIdentifier UntypedObject => new("Newtonsoft.Json.Linq", "JObject");

    /// <inheritdoc/>
    public override CSharpIdentifier UntypedValue => new("Newtonsoft.Json.Linq", "JToken");

    /// <inheritdoc/>
    public override CSharpAttribute PropertyName(string name)
        => new(new CSharpIdentifier("Newtonsoft.Json", "JsonPropertyAttribute"))
        {
            Arguments = {name}
        };

    /// <inheritdoc/>
    /// <remarks>Newtonsoft's <c>StringEnumConverter</c> honours <c>[EnumMember]</c>.</remarks>
    public override CSharpAttribute EnumMemberName(string name)
        => new(new CSharpIdentifier("System.Runtime.Serialization", "EnumMemberAttribute"))
        {
            NamedArguments =
            {
                ("Value", name)
            }
        };
}

/// <summary>
/// Annotates DTOs for System.Text.Json.
/// </summary>
public sealed class SystemTextJsonAttributes : JsonAttributes
{
    /// <inheritdoc/>
    public override string Serializer => SystemTextJson;

    /// <inheritdoc/>
    public override CSharpIdentifier? RuntimeSerializer => new("TypedRest.Serializers", "SystemTextJsonSerializer");

    /// <inheritdoc/>
    /// <remarks>
    /// System.Text.Json cannot round-trip Newtonsoft's <c>JObject</c>. <c>JsonObject</c> is its mutable counterpart and,
    /// unlike <c>JsonElement</c>, a reference type, so it keeps the nullability handling of the <c>JObject</c> fallback.
    /// </remarks>
    public override CSharpIdentifier UntypedObject => new("System.Text.Json.Nodes", "JsonObject");

    /// <inheritdoc/>
    public override CSharpIdentifier UntypedValue => new("System.Text.Json.Nodes", "JsonNode");

    /// <inheritdoc/>
    public override CSharpAttribute PropertyName(string name)
        => new(new CSharpIdentifier("System.Text.Json.Serialization", "JsonPropertyNameAttribute"))
        {
            Arguments = {name}
        };

    /// <inheritdoc/>
    /// <remarks>
    /// System.Text.Json ignores <c>[EnumMember]</c>. <c>[JsonStringEnumMemberName]</c> is the attribute its
    /// <c>JsonStringEnumConverter</c> reads instead, and it requires System.Text.Json 9 or later.
    /// </remarks>
    public override CSharpAttribute EnumMemberName(string name)
        => new(new CSharpIdentifier("System.Text.Json.Serialization", "JsonStringEnumMemberNameAttribute"))
        {
            Arguments = {name}
        };

    /// <inheritdoc/>
    /// <remarks>
    /// <c>SystemTextJsonSerializer</c> does not register a <c>JsonStringEnumConverter</c>, so without this attribute
    /// enums would be written as numbers. Putting it on the type keeps the DTOs independent of runtime configuration.
    /// </remarks>
    public override CSharpAttribute StringEnumConverter(CSharpIdentifier enumType)
        => new(new CSharpIdentifier("System.Text.Json.Serialization", "JsonConverterAttribute"))
        {
            Arguments = {new CSharpIdentifier("System.Text.Json.Serialization", "JsonStringEnumConverter") {TypeArguments = {enumType}}}
        };
}
