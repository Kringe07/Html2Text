using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Html2Text;

/// <summary>
/// Converts HTML fragments into readable plain text.
/// </summary>
public sealed class HtmlToTextConverter
{
    private readonly HtmlParser parser = new();

    /// <summary>
    /// Converts an HTML string into plain text.
    /// </summary>
    public string Convert(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        var document = parser.ParseDocument(html);
        var root = document.Body ?? document.DocumentElement;

        return root is null ? string.Empty : Convert(root);
    }

    /// <summary>
    /// Converts a parsed DOM node into plain text.
    /// </summary>
    public string Convert(INode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        return new HtmlTextFormatter().Format(node);
    }
}