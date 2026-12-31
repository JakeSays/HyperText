using System;
using HyperText.Dom;

namespace HyperText.Style.Rules;

// The language that a document announces with the element "meta". Many messages do this, and do not
// have any attribute "lang".
internal static class DocumentLanguage
{
    private const string HeaderName = "content-language";

    // As in Chromium, the last element counts, and its text is not checked. The result is null if
    // the element is missing.
    public static string? Find(Document document)
    {
        string? language = null;
        foreach (var node in document.Descendants)
        {
            var isLanguage = node is Element { Tag: HtmlTag.Meta } meta
                && string.Equals(meta.GetAttribute(HtmlAttribute.HttpEquiv), HeaderName, StringComparison.OrdinalIgnoreCase);
            if (isLanguage)
            {
                language = ((Element)node).GetAttribute(HtmlAttribute.Content) ?? language;
            }
        }

        return language;
    }
}
