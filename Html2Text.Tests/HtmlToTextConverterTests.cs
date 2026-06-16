using Xunit;

namespace Html2Text.Tests;

public sealed class HtmlToTextConverterTests
{
    private readonly HtmlToTextConverter converter = new();

    [Fact]
    public void Convert_FormatsHeadingsAndParagraphs()
    {
        const string html = "<h1>Site title</h1><p><strong>Lorem ipsum</strong> dolor sit amet.</p>";

        var output = converter.Convert(html);

        const string expected = """
            Site title
            ++++++++++

            Lorem ipsum dolor sit amet.
            """;

        Assert.Equal(expected, output);
    }

    [Fact]
    public void Convert_FormatsListsLinksAndImages()
    {
        const string html = """
            <div>
                <a href="https://example.com"><img src="logo.png" alt="Logo" /></a>
                <ul>
                    <li>One</li>
                    <li>Two</li>
                </ul>
            </div>
            """;

        var output = converter.Convert(html);

        const string expected = """
            [IMG: Logo] [1] [2]

            * One
            * Two

            [1] logo.png
            [2] https://example.com
            """;

        Assert.Equal(expected, output);
    }

    [Fact]
    public void Convert_FormatsSimpleTables()
    {
        const string html = """
            <table>
                <tr><th>Key</th><th>Value</th></tr>
                <tr><td>One</td><td>1</td></tr>
            </table>
            """;

        var output = converter.Convert(html);

        const string expected = """
            | Key | Value |
            | One | 1 |
            """;

        Assert.Equal(expected, output);
    }
}