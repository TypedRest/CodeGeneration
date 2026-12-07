using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using NanoByte.CodeGeneration;

namespace TypedRest.CodeGeneration.CSharp;

/// <summary>
/// Converts OpenAPI descriptions, which may contain CommonMark and HTML, to XML documentation comments.
/// </summary>
internal static class XmlDocConverter
{
    /// <summary>
    /// Converts a <paramref name="description"/> to an XML documentation summary.
    /// </summary>
    public static CSharpSummary? ToSummary(string? description)
    {
        if (string.IsNullOrWhiteSpace(description)) return null;

        try
        {
            return CSharpSummary.FromXml(Convert(description!));
        }
        catch (ArgumentException)
        {
            return CSharpSummary.FromText(description!.Trim());
        }
    }

    /// <summary>
    /// Converts Markdown/HTML to XML documentation markup.
    /// </summary>
    internal static string Convert(string description)
    {
        var blocks = ParseBlocks(description.Replace("\r\n", "\n").Replace('\r', '\n').Trim('\n'));
        return blocks.Count == 1
            ? blocks[0]
            : string.Join("\n", blocks.Select(x => IsBlockElement(x) ? x : $"<para>{x}</para>"));
    }

    private static bool IsBlockElement(string markup)
        => markup.StartsWith("<list ", StringComparison.Ordinal) || markup.StartsWith("<code>", StringComparison.Ordinal);

    private static readonly Regex
        _fence = new(@"^\s*(```|~~~)"),
        _heading = new(@"^\s{0,3}#{1,6}\s+(.*?)(\s+#+)?\s*$"),
        _bulletItem = new(@"^\s{0,3}[-*+]\s+(.*)$"),
        _numberedItem = new(@"^\s{0,3}\d+[.)]\s+(.*)$");

    /// <summary>
    /// Splits the text into blocks and converts each to XML documentation markup.
    /// </summary>
    private static List<string> ParseBlocks(string text)
    {
        var blocks = new List<string>();
        var lines = text.Split('\n');
        var paragraph = new List<string>();

        void FlushParagraph()
        {
            if (paragraph.Count == 0) return;
            blocks.Add(ConvertInline(string.Join("\n", paragraph.Select(x => x.Trim()))));
            paragraph.Clear();
        }

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            if (string.IsNullOrWhiteSpace(line))
            {
                FlushParagraph();
                continue;
            }

            var fence = _fence.Match(line);
            if (fence.Success)
            {
                FlushParagraph();
                var code = new List<string>();
                for (i++; i < lines.Length && !lines[i].TrimStart().StartsWith(fence.Groups[1].Value, StringComparison.Ordinal); i++)
                    code.Add(lines[i]);
                blocks.Add("<code>" + Escape(string.Join("\n", code)) + "</code>");
                continue;
            }

            var heading = _heading.Match(line);
            if (heading.Success)
            {
                FlushParagraph();
                blocks.Add("<b>" + ConvertInline(heading.Groups[1].Value) + "</b>");
                continue;
            }

            if (_bulletItem.IsMatch(line) || _numberedItem.IsMatch(line))
            {
                FlushParagraph();
                var itemRegex = _bulletItem.IsMatch(line) ? _bulletItem : _numberedItem;
                var items = new List<List<string>>();
                for (; i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]); i++)
                {
                    var item = itemRegex.Match(lines[i]);
                    if (item.Success) items.Add([item.Groups[1].Value]);
                    else if (lines[i].StartsWith(" ", StringComparison.Ordinal) || lines[i].StartsWith("\t", StringComparison.Ordinal)) items[items.Count - 1].Add(lines[i].Trim());
                    else break;
                }
                i--;
                blocks.Add(
                    $"<list type=\"{(itemRegex == _bulletItem ? "bullet" : "number")}\">"
                  + string.Concat(items.Select(x => $"\n<item><description>{ConvertInline(string.Join("\n", x))}</description></item>"))
                  + "\n</list>");
                continue;
            }

            paragraph.Add(line);
        }
        FlushParagraph();

        return blocks;
    }

    private static readonly Regex
        _inlineToken = new(
            @"(?<code>(`+)(?<codeText>.+?)\1)"
          + @"|<(?<autolink>https?://[^\s<>]+)>"
          + @"|\[(?<linkText>[^\]]+)\]\((?<linkUrl>[^\s()]+)(\s+""[^""]*"")?\)"
          + @"|(?<tag></?(?<tagName>[a-zA-Z][a-zA-Z0-9]*)(?<tagAttributes>\s[^<>]*)?/?>)"
          + @"|(?<entity>&(#[0-9]+|#x[0-9a-fA-F]+|[a-zA-Z][a-zA-Z0-9]*);)",
            RegexOptions.Singleline),
        _href = new(@"\bhref\s*=\s*(""(?<url>[^""]*)""|'(?<url>[^']*)')", RegexOptions.IgnoreCase),
        _bold = new(@"(\*\*|__)(?=\S)(.+?)(?<=\S)\1"),
        _italic = new(@"(?<![\w*])\*(?=[^\s*])(.+?)(?<=[^\s*])\*(?![\w*])|(?<![\w_])_(?=[^\s_])(.+?)(?<=[^\s_])_(?![\w_])");

    /// <summary>
    /// Converts inline Markdown and HTML to XML documentation markup.
    /// </summary>
    private static string ConvertInline(string text)
    {
        // Tokens that produce markup are replaced with placeholders, so the remaining text can be escaped and searched for emphasis
        var placeholders = new List<string>();

        string Placeholder(string markup)
        {
            placeholders.Add(markup);
            return $"\u0001{placeholders.Count - 1}\u0002";
        }

        var result = new StringBuilder();
        int position = 0;
        foreach (Match match in _inlineToken.Matches(text))
        {
            result.Append(Escape(text.Substring(position, match.Index - position)));
            position = match.Index + match.Length;

            if (match.Groups["code"].Success)
                result.Append(Placeholder("<c>" + Escape(match.Groups["codeText"].Value.Trim()) + "</c>"));
            else if (match.Groups["autolink"].Success)
                result.Append(Placeholder(SeeHref(match.Groups["autolink"].Value)));
            else if (match.Groups["linkText"].Success)
                result.Append(Placeholder(SeeHref(match.Groups["linkUrl"].Value, ConvertInline(match.Groups["linkText"].Value))));
            else if (match.Groups["entity"].Success)
                result.Append(Escape(WebUtility.HtmlDecode(match.Value)));
            else if (ConvertHtmlTag(match.Groups["tagName"].Value, match.Value.StartsWith("</", StringComparison.Ordinal), match.Groups["tagAttributes"].Value) is {} tag)
                result.Append(Placeholder(tag));
            else
                result.Append(Escape(match.Value)); // Not a known HTML tag, e.g. a generic type like List<string>
        }
        result.Append(Escape(text.Substring(position)));

        string markup = _bold.Replace(result.ToString(), "<b>$2</b>");
        markup = _italic.Replace(markup, x => "<i>" + (x.Groups[1].Success ? x.Groups[1].Value : x.Groups[2].Value) + "</i>");

        return Regex.Replace(markup, "\u0001([0-9]+)\u0002", x => placeholders[int.Parse(x.Groups[1].Value)]);
    }

    /// <summary>
    /// Maps an HTML tag to its XML documentation equivalent. Returns <c>null</c> for unknown tags.
    /// </summary>
    private static string? ConvertHtmlTag(string name, bool closing, string attributes)
    {
        string? Pair(string open, string close) => closing ? close : open;

        return name.ToLowerInvariant() switch
        {
            "b" or "strong" => Pair("<b>", "</b>"),
            "i" or "em" => Pair("<i>", "</i>"),
            "code" or "tt" or "kbd" => Pair("<c>", "</c>"),
            "pre" => Pair("<code>", "</code>"),
            "p" => Pair("<para>", "</para>"),
            "br" => closing ? "" : "<br/>",
            "ul" => Pair("<list type=\"bullet\">", "</list>"),
            "ol" => Pair("<list type=\"number\">", "</list>"),
            "li" => Pair("<item><description>", "</description></item>"),
            "a" => closing ? "</see>" : _href.Match(attributes) is {Success: true} href ? $"<see href=\"{EscapeAttribute(WebUtility.HtmlDecode(href.Groups["url"].Value))}\">" : null,
            "span" or "div" or "u" or "small" or "sup" or "sub" => "",
            _ => null
        };
    }

    private static string SeeHref(string url, string? text = null)
        => text == null
            ? $"<see href=\"{EscapeAttribute(url)}\"/>"
            : $"<see href=\"{EscapeAttribute(url)}\">{text}</see>";

    private static string Escape(string text)
        => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    private static string EscapeAttribute(string text)
        => Escape(text).Replace("\"", "&quot;");
}
