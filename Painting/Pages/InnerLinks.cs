using System;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;

namespace HyperText.Painting.Pages;

// Links to another place in the same document, such as "#news"
internal static class InnerLinks
{
    private const string Mark = "#";

    // The address as the document contains it, or null if the element does not have one. The attribute of a link in an SVG image can have a
    // prefix.
    public static string? FindAddressText(Element link)
    {
        if (link is SvgAnchorElement shape)
        {
            return shape.Href is ""
                ? null
                : shape.Href;
        }

        return link.GetAttribute(HtmlAttribute.Href);
    }

    // The text after the number sign, or null if the link leads to something else.
    public static string? FindFragment(Element link, string text)
    {
        var document = link.Document;
        if (document.ResolveAddress(text) is not { Fragment: { } fragment } address)
        {
            return null;
        }

        var length = address.Href.Length - fragment.Length - Mark.Length;
        var documentAddress = document.Address.AsSpan();
        var documentFragment = documentAddress.IndexOf(Mark, StringComparison.Ordinal);
        if (documentFragment >= 0)
        {
            documentAddress = documentAddress[..documentFragment];
        }

        return address.Href.AsSpan(0, length).SequenceEqual(documentAddress)
            ? fragment
            : null;
    }

    // The element with a certain ID, or an old link that only has a name. The result is the document itself for its start, and null if the
    // place does not exist.
    public static Node? FindTarget(Document document, string fragment)
    {
        const string Start = "top";
        if (fragment.Length == 0)
        {
            return document;
        }

        var name = Uri.UnescapeDataString(fragment);
        if ((FindElement(document, fragment) ?? FindElement(document, name)) is { } element)
        {
            return element;
        }

        return name.Equals(Start, StringComparison.OrdinalIgnoreCase)
            ? document
            : null;
    }

    private static Element? FindElement(Document document, string name)
    {
        if (document.FindElementById(name) is { } element)
        {
            return element;
        }

        // In old documents, the case of the letters can differ between a link and its target.
        var options = document.Mode is DocumentMode.Quirks
            ? CompareOptions.OrdinalIgnoreCase
            : CompareOptions.Ordinal;
        foreach (var node in document.Descendants)
        {
            if (node is AnchorElement anchor && anchor.GetAttribute(HtmlAttribute.Name) is { } anchorName && string.Compare(anchorName, name, CultureInfo.InvariantCulture, options) == 0)
            {
                return anchor;
            }
        }

        return null;
    }
}
