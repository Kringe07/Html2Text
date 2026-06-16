# Html2Text

Small HTML-to-text converter for .NET 10.

## Install

```bash
dotnet add package Html2Text
```

## Use

```csharp
using Html2Text;

var converter = new HtmlToTextConverter();
var text = converter.Convert("<h1>Hello</h1><p>World</p>");
```

Supports common headings, paragraphs, lists, links, images, and simple tables.