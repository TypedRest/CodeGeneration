using System.Text;
using TypedRest.CodeGeneration.Generation;

namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// Rust syntax helpers.
/// </summary>
public static class RsSyntax
{
    /// <summary>
    /// The words that may not be used as an identifier in any edition up to 2024, unless written as a raw identifier.
    /// </summary>
    private static readonly HashSet<string> _keywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "async", "await", "become", "box", "break", "const", "continue", "do", "dyn", "else", "enum",
        "extern", "false", "final", "fn", "for", "gen", "if", "impl", "in", "let", "loop", "macro", "match", "mod",
        "move", "mut", "override", "priv", "pub", "ref", "return", "static", "struct", "trait", "true", "try", "type",
        "typeof", "unsafe", "unsized", "use", "virtual", "where", "while", "yield"
    };

    /// <summary>
    /// The keywords that may not even be used as a raw identifier.
    /// </summary>
    private static readonly HashSet<string> _pathKeywords = new(StringComparer.Ordinal) {"crate", "self", "super", "Self", "_"};

    /// <summary>
    /// Returns <paramref name="name"/> as a legal identifier, turning keywords into raw identifiers such as <c>r#type</c>.
    /// </summary>
    public static string Identifier(string name)
        => _pathKeywords.Contains(name) ? name + "_"
         : _keywords.Contains(name) ? "r#" + name
         : name;

    /// <summary>
    /// Names that may not be used for a file declaring a module: those with a special meaning in paths, the file name Rust uses
    /// for the module of a directory, and device names on Windows.
    /// </summary>
    private static readonly HashSet<string> _reservedModules = new(StringComparer.Ordinal) {"crate", "self", "super", "mod", "aux", "con", "nul", "prn"};

    /// <summary>
    /// Converts <paramref name="key"/> to the name of a module, which can also be used as the name of a file or directory.
    /// Use <see cref="Identifier"/> on the result to refer to the module in code.
    /// </summary>
    public static string ModuleName(string key)
        => ToSnakeCase(key) switch
        {
            "" => "unnamed",
            var name when _reservedModules.Contains(name) => name + "_module",
            var name => name
        };

    /// <summary>
    /// Converts <paramref name="key"/> to the name of a type.
    /// </summary>
    /// <param name="key">The key to convert.</param>
    /// <param name="fallback">The name to use if the <paramref name="key"/> contains no characters that may appear in an identifier.</param>
    public static string TypeName(string key, string fallback = "Unnamed")
        => Words.ToPascalCase(key) is {Length: > 0} name ? Identifier(name) : fallback;

    /// <summary>
    /// Converts <paramref name="key"/> to <c>snake_case</c>, without making sure it is a legal identifier.
    /// </summary>
    public static string ToSnakeCase(string key)
    {
        var builder = new StringBuilder();
        foreach (string word in Words.Split(key))
        {
            if (builder.Length != 0) builder.Append('_');
            for (int i = 0; i < word.Length; i++)
            {
                if (i != 0 && StartsWord(word, i)) builder.Append('_');
                builder.Append(char.ToLowerInvariant(word[i]));
            }
        }

        return builder.Length != 0 && char.IsDigit(builder[0]) ? "_" + builder : builder.ToString();
    }

    /// <summary>
    /// Indicates whether a new word starts at <paramref name="index"/> in a camelCase or PascalCase identifier.
    /// </summary>
    private static bool StartsWord(string value, int index)
    {
        if (!char.IsUpper(value[index])) return false;
        if (!char.IsUpper(value[index - 1])) return true;

        // The last letter of an acronym starts a word if it is followed by lower case, as in HTTPServer...
        if (index + 1 >= value.Length || !char.IsLower(value[index + 1])) return false;

        // ...unless that is just a plural, as in podIPs
        bool isPlural = value[index + 1] == 's' && (index + 2 == value.Length || char.IsUpper(value[index + 2]));
        return !isPlural;
    }

    /// <summary>
    /// Returns <paramref name="value"/> as a string literal.
    /// </summary>
    public static string Quote(string value)
    {
        var builder = new StringBuilder(value.Length + 2);
        builder.Append('"');

        foreach (char c in value)
        {
            switch (c)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                default:
                    if (NeedsEscaping(c)) builder.Append("\\u{").Append(((int)c).ToString("x")).Append('}');
                    else builder.Append(c);
                    break;
            }
        }

        builder.Append('"');
        return builder.ToString();
    }

    /// <summary>
    /// Control characters and the characters changing the text direction, which the compiler rejects in literals.
    /// </summary>
    private static bool NeedsEscaping(char c)
        => char.IsControl(c) || c is (>= '\u202a' and <= '\u202e') or (>= '\u2066' and <= '\u2069');
}
