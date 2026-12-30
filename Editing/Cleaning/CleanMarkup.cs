using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Addresses;
using HyperText.Dom.Elements;
using HyperText.Parsing;

namespace HyperText.Editing.Cleaning;

// The text of content on its way from the clipboard into a message
internal static class CleanMarkup
{
    // The result is empty if the user would not see anything.
    public static string Write(DocumentFragment content)
    {
        foreach (var node in content.Descendants)
        {
            if (node is ImageElement or HorizontalRuleElement or TableElement || (node is Text text && !string.IsNullOrWhiteSpace(text.Data)))
            {
                return content.InnerHtml.Trim('\r', '\n');
            }
        }

        return "";
    }

    // Whether the markup only consists of an image, perhaps with a link around it, and does not contain the file itself.
    public static bool IsSingleRemoteImage(string markup)
    {
        const int MaximumLength = 10_000;
        const string ImageStart = "<img";
        if (markup.Length > MaximumLength || !markup.Contains(ImageStart, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var count = 0;
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, CancellationToken.None).Document;
        foreach (var node in document.Descendants)
        {
            if (node is ImageElement image)
            {
                if (DataAddress.IsData(image.GetAttribute(HtmlAttribute.Src) ?? ""))
                {
                    return false;
                }

                count++;
            }
            else if (node is Text text && !string.IsNullOrWhiteSpace(text.Data))
            {
                return false;
            }
        }

        return count == 1;
    }
}
