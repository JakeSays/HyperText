using System;

namespace HyperText.Dom;

// The attributes that the HTML Standard puts into a namespace when they occur in SVG or MathML.
internal static class ForeignAttributeNames
{
    public static AttributeName XLinkActuate { get; } = new(MarkupNamespace.XLink, "xlink", "actuate");

    public static AttributeName XLinkArcrole { get; } = new(MarkupNamespace.XLink, "xlink", "arcrole");

    public static AttributeName XLinkHref { get; } = new(MarkupNamespace.XLink, "xlink", "href");

    public static AttributeName XLinkRole { get; } = new(MarkupNamespace.XLink, "xlink", "role");

    public static AttributeName XLinkShow { get; } = new(MarkupNamespace.XLink, "xlink", "show");

    public static AttributeName XLinkTitle { get; } = new(MarkupNamespace.XLink, "xlink", "title");

    public static AttributeName XLinkType { get; } = new(MarkupNamespace.XLink, "xlink", "type");

    public static AttributeName XmlLang { get; } = new(MarkupNamespace.Xml, "xml", "lang");

    public static AttributeName XmlSpace { get; } = new(MarkupNamespace.Xml, "xml", "space");

    public static AttributeName Xmlns { get; } = new(MarkupNamespace.Xmlns, null, "xmlns");

    public static AttributeName XmlnsXLink { get; } = new(MarkupNamespace.Xmlns, "xmlns", "xlink");

    // Finds a name in the form that appears in markup. The result is null for an ordinary
    // attribute.
    public static AttributeName? Find(ReadOnlySpan<char> qualifiedName)
    {
        switch (qualifiedName)
        {
            case "xlink:actuate":
                return XLinkActuate;
            case "xlink:arcrole":
                return XLinkArcrole;
            case "xlink:href":
                return XLinkHref;
            case "xlink:role":
                return XLinkRole;
            case "xlink:show":
                return XLinkShow;
            case "xlink:title":
                return XLinkTitle;
            case "xlink:type":
                return XLinkType;
            case "xml:lang":
                return XmlLang;
            case "xml:space":
                return XmlSpace;
            case "xmlns":
                return Xmlns;
            case "xmlns:xlink":
                return XmlnsXLink;
            default:
                return null;
        }
    }
}
