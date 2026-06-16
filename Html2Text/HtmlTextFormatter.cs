using System.Text;
using System.Text.RegularExpressions;
using AngleSharp.Dom;

namespace Html2Text;

internal sealed partial class HtmlTextFormatter
{
    private static readonly Regex WhitespaceRegex = SpaceRegex();

    private readonly StringBuilder builder = new();
    private readonly List<string> references = [];

    public string Format(INode node)
    {
        builder.Clear();
        references.Clear();

        Parse(node);

        TrimTrailingWhitespace();

        if (references.Count > 0)
        {
            EnsureBlankLine();

            for (var index = 0; index < references.Count; index++)
            {
                builder.Append('[')
                    .Append(index + 1)
                    .Append("] ")
                    .Append(references[index])
                    .AppendLine();
            }
        }

        var output = builder.ToString()
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal)
            .Trim();

        return Environment.NewLine == "\n"
            ? output
            : output.Replace("\n", Environment.NewLine, StringComparison.Ordinal);
    }

    private void Parse(INode node)
    {
        if (node is IText text)
        {
            AppendText(text.Data);
            return;
        }

        if (node is not IElement element)
        {
            foreach (var child in node.ChildNodes)
                Parse(child);

            return;
        }

        var tagName = element.TagName.ToLowerInvariant();

        if (tagName is "script" or "style" or "noscript")
            return;

        switch (tagName)
        {
            case "br":
                EnsureLineBreak();
                return;
            case "img":
                AppendImage(element);
                return;
            case "a":
                AppendLink(element);
                return;
            case "ul":
                AppendList(element, ordered: false);
                return;
            case "ol":
                AppendList(element, ordered: true);
                return;
            case "table":
                AppendTable(element);
                return;
        }

        if (tagName is "h1" or "h2" or "h3" or "h4" or "h5" or "h6")
        {
            AppendHeading(element, tagName);
            return;
        }

        if (IsBlock(tagName))
        {
            EnsureBlockStart();

            foreach (var child in element.ChildNodes)
            {
                Parse(child);
            }

            EnsureBlankLine();
            return;
        }

        foreach (var child in element.ChildNodes)
        {
            Parse(child);
        }
    }

    private void AppendHeading(IElement element, string tagName)
    {
        var text = ExtractText(element);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        EnsureBlockStart();
        builder.AppendLine(text);
        builder.AppendLine(new string(GetHeadingMarker(tagName), text.Length));
        builder.AppendLine();
    }

    private void AppendList(IElement list, bool ordered)
    {
        var items = list.Children.Where(child => child.TagName.Equals("LI", StringComparison.OrdinalIgnoreCase)).ToList();
        if (items.Count == 0)
        {
            return;
        }

        EnsureBlockStart();

        for (var index = 0; index < items.Count; index++)
        {
            var text = ExtractText(items[index]);
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            var prefix = ordered ? $"{index + 1}. " : "* ";
            builder.Append(prefix).AppendLine(text);
        }

        builder.AppendLine();
    }

    private void AppendLink(IElement element)
    {
        var lengthBeforeChildren = builder.Length;

        foreach (var child in element.ChildNodes)
        {
            Parse(child);
        }

        if (builder.Length == lengthBeforeChildren)
        {
            var text = ExtractText(element);
            if (!string.IsNullOrWhiteSpace(text))
            {
                AppendText(text);
            }
        }

        var href = element.GetAttribute("href");
        if (string.IsNullOrWhiteSpace(href))
        {
            return;
        }

        var referenceIndex = AddReference(href);
        AppendText($"[{referenceIndex}]");
    }

    private void AppendImage(IElement element)
    {
        var alt = NormalizeWhitespace(element.GetAttribute("alt"));
        var label = string.IsNullOrWhiteSpace(alt) ? "[IMG]" : $"[IMG: {alt}]";
        AppendText(label);

        var source = element.GetAttribute("src");
        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        var referenceIndex = AddReference(source);
        AppendText($"[{referenceIndex}]");
    }

    private void AppendTable(IElement table)
    {
        var rows = table.QuerySelectorAll("tr")
            .Select(row => row.Children
                .Where(cell => cell.TagName.Equals("TH", StringComparison.OrdinalIgnoreCase) || cell.TagName.Equals("TD", StringComparison.OrdinalIgnoreCase))
                .Select(ExtractText)
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .ToList())
            .Where(cells => cells.Count > 0)
            .ToList();

        if (rows.Count == 0)
        {
            return;
        }

        EnsureBlockStart();

        foreach (var row in rows)
        {
            builder.Append("| ")
                .Append(string.Join(" | ", row))
                .AppendLine(" |");
        }

        builder.AppendLine();
    }

    private void AppendText(string? text)
    {
        var normalized = NormalizeWhitespace(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return;
        }

        if (builder.Length > 0)
        {
            var previous = builder[^1];
            if (previous is not (' ' or '\n' or '\r') && RequiresLeadingSpace(normalized[0]))
            {
                builder.Append(' ');
            }
        }

        builder.Append(normalized);
    }

    private string ExtractText(INode node)
    {
        var textBuilder = new StringBuilder();
        AppendNodeText(node, textBuilder);
        return NormalizeWhitespace(textBuilder.ToString());
    }

    private static void AppendNodeText(INode node, StringBuilder textBuilder)
    {
        if (node is IText text)
        {
            textBuilder.Append(text.Data).Append(' ');
            return;
        }

        if (node is IElement element && element.TagName.Equals("BR", StringComparison.OrdinalIgnoreCase))
        {
            textBuilder.AppendLine();
            return;
        }

        foreach (var child in node.ChildNodes)
        {
            AppendNodeText(child, textBuilder);
        }
    }

    private int AddReference(string value)
    {
        references.Add(value);
        return references.Count;
    }

    private void EnsureBlockStart()
    {
        if (builder.Length == 0)
        {
            return;
        }

        EnsureBlankLine();
    }

    private void EnsureBlankLine()
    {
        TrimTrailingSpaces();

        var trailingNewlines = CountTrailingNewlines();
        if (trailingNewlines >= 2)
        {
            return;
        }

        builder.Append('\n', 2 - trailingNewlines);
    }

    private void EnsureLineBreak()
    {
        TrimTrailingSpaces();

        if (CountTrailingNewlines() == 0)
        {
            builder.AppendLine();
        }
    }

    private void TrimTrailingWhitespace()
    {
        while (builder.Length > 0 && char.IsWhiteSpace(builder[^1]))
        {
            builder.Length--;
        }
    }

    private void TrimTrailingSpaces()
    {
        while (builder.Length > 0 && builder[^1] == ' ')
        {
            builder.Length--;
        }
    }

    private int CountTrailingNewlines()
    {
        var count = 0;

        for (var index = builder.Length - 1; index >= 0;)
        {
            if (builder[index] == '\n')
            {
                count++;
                index--;

                if (index >= 0 && builder[index] == '\r')
                {
                    index--;
                }

                continue;
            }

            if (builder[index] == '\r')
            {
                count++;
                index--;
                continue;
            }

            break;
        }

        return count;
    }

    private static bool RequiresLeadingSpace(char firstCharacter) =>
        firstCharacter is not ('.' or ',' or ';' or ':' or '!' or '?' or ')' or ']' or '}');

    private static bool IsBlock(string tagName) =>
        tagName is "body" or "article" or "aside" or "blockquote" or "div" or "footer" or "header" or "li" or "main" or "nav" or "p" or "section";

    private static char GetHeadingMarker(string tagName) =>
        tagName switch
        {
            "h1" => '+',
            "h2" => '-',
            _ => '~'
        };

    private static string NormalizeWhitespace(string? value) => string.IsNullOrWhiteSpace(value)
        ? string.Empty
        : WhitespaceRegex.Replace(value, " ").Trim();

    [GeneratedRegex("\\s+")]
    private static partial Regex SpaceRegex();
}