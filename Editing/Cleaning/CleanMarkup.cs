using System;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Uris;
using HyperText.Parsing;

namespace HyperText.Editing.Cleaning;

/// <summary>HTML on its way from the clipboard into a document.</summary>
public static class CleanMarkup
{
    // The result is empty if the user would not see anything.
    internal static string Write(DocumentFragment content)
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

    /// <summary>
    /// Checks whether the HTML only consists of a remote image, perhaps with a link around it. If
    /// the user copies a picture in a browser, the clipboard contains such HTML in addition to the
    /// picture itself, and the picture is better then.
    /// </summary>
    /// <param name="markup">The HTML from the clipboard.</param>
    /// <returns>
    /// True if there is a single image whose file is not in the HTML, and nothing else that the
    /// user can see.
    /// </returns>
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
                if (DataUri.IsData(image.GetAttribute(HtmlAttribute.Src) ?? ""))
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
