using System.Globalization;
using TypedRest.CodeGeneration.Generation;
using TypedRest.CodeGeneration.Rust.Model;

namespace TypedRest.CodeGeneration.Rust.Dtos;

/// <summary>
/// Builds a Rust enum for a schema with an <c>enum</c>.
/// </summary>
/// <inheritdoc cref="DtoBuilder"/>
public class DtoEnumBuilder(string key, IOpenApiSchema schema, INamingStrategy naming, TypeNameRegistry? typeNames = null)
    : DtoBuilder(key, schema, naming, typeNames)
{
    /// <inheritdoc/>
    protected override IRsType BuildTypeInner()
    {
        var type = new RsEnum(Identifier);
        var names = new HashSet<string>();

        if (Schema.GetTypeIdentifier() == "integer")
        {
            foreach (long number in (Schema.Enum ?? []).Select(x => x.AsInteger()).OfType<long>().Distinct())
                type.Variants.Add(new RsVariant(UniqueName(names, NumericName(number)), number));
        }
        else
        {
            // Numbers in the document are meant to be strings, but were not quoted
            var values = (Schema.Enum ?? []).Select(x => x.AsString() ?? x.AsInteger()?.ToString(CultureInfo.InvariantCulture)).OfType<string>().Distinct();
            foreach (string value in values)
                type.Variants.Add(new RsVariant(UniqueName(names, VariantName(value)), value));
        }

        return type;
    }

    private static string VariantName(string value)
    {
        if (value.Length == 0) return "Empty";

        // Values in SCREAMING_SNAKE_CASE
        if (!value.Any(char.IsLower)) value = value.ToLowerInvariant();

        string name = RsSyntax.TypeName(value, fallback: "Value");
        return name[0] == '_' ? "Value" + name.Substring(1) : name;
    }

    private static string NumericName(long value)
        => value < 0
            ? "ValueMinus" + value.ToString(CultureInfo.InvariantCulture).Substring(1)
            : "Value" + value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Appends a number to a name if it is already taken.
    /// </summary>
    private static string UniqueName(HashSet<string> names, string name)
    {
        // Keeps names ending in a digit readable, e.g. Value1_2 rather than Value12
        string separator = char.IsDigit(name[name.Length - 1]) ? "_" : "";

        string result = name;
        for (int i = 2; !names.Add(result); i++) result = name + separator + i;
        return result;
    }
}
