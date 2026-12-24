using System.Text.RegularExpressions;

namespace TypedRest.CodeGeneration.Rust.Model;

/// <summary>
/// Writes indented Rust code.
/// </summary>
/// <param name="writer">The underlying writer.</param>
/// <param name="scope">Decides how to refer to types.</param>
/// <remarks>Always writes <c>\n</c> line endings and indents with four spaces, like <c>rustfmt</c>.</remarks>
public sealed class RsWriter(TextWriter writer, RsScope scope)
{
    private int _level;

    /// <summary>
    /// Decides how to refer to types.
    /// </summary>
    public RsScope Scope { get; } = scope;

    /// <summary>
    /// Writes one or more lines of code at the current indentation level.
    /// </summary>
    public void WriteLine(string text = "")
    {
        foreach (string line in text.Split('\n'))
        {
            if (line.Length != 0)
            {
                for (int i = 0; i < _level; i++) writer.Write("    ");
                writer.Write(line);
            }
            writer.Write('\n');
        }
    }

    /// <summary>
    /// Writes <paramref name="header"/> followed by a block in curly braces, which ends when the returned value is disposed.
    /// </summary>
    public IDisposable Block(string header)
    {
        WriteLine(header + " {");
        _level++;
        return new BlockEnd(this);
    }

    /// <summary>
    /// Writes a doc comment and a <c>#[deprecated]</c> attribute, if there is any need for them.
    /// </summary>
    /// <param name="summary">The description to write, if any.</param>
    /// <param name="deprecated">Adds a <c>#[deprecated]</c> attribute.</param>
    public void WriteDocs(string? summary, bool deprecated = false)
    {
        foreach (string line in DocLines(summary))
            WriteLine(line.Length == 0 ? "///" : "/// " + line);

        if (deprecated) WriteLine("#[deprecated]");
    }

    private static readonly Regex _fence = new(@"^ {0,3}(?<fence>`{3,}|~{3,})(?<info>[^`]*)$");

    /// <summary>
    /// Splits a description into lines, making sure that <c>rustdoc</c> does not mistake code in it for Rust doctests.
    /// </summary>
    private static IEnumerable<string> DocLines(string? summary)
    {
        if (string.IsNullOrWhiteSpace(summary)) yield break;

        // The opening fence of the current code block, if any
        string? openFence = null;

        foreach (string rawLine in summary!.Trim().Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine.Replace("\t", "    ").TrimEnd();

            var match = _fence.Match(line);
            string fence = match.Groups["fence"].Value, info = match.Groups["info"].Value.Trim();

            if (openFence != null)
            {
                if (match.Success && info.Length == 0 && fence.StartsWith(openFence, StringComparison.Ordinal)) openFence = null;
                yield return line;
            }
            else if (match.Success)
            {
                openFence = fence;
                // Code blocks without a language or with one that rustdoc knows are compiled and run as tests
                yield return info.Length == 0 || info.StartsWith("rust", StringComparison.OrdinalIgnoreCase) ? fence + "text" : line;
            }
            else
            {
                // Lines indented by four or more spaces are code blocks as well
                string trimmed = line.TrimStart();
                yield return new string(' ', Math.Min(line.Length - trimmed.Length, 3)) + trimmed;
            }
        }
    }

    private sealed class BlockEnd(RsWriter writer) : IDisposable
    {
        public void Dispose()
        {
            writer._level--;
            writer.WriteLine("}");
        }
    }
}
