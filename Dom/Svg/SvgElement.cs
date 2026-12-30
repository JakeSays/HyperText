using System.Text;
using HyperText.Dom.Addresses;

namespace HyperText.Dom.Svg;

/// <remarks>
/// A property always shows the current text of its attribute. If this is not valid, the attribute stays in the tree, and the
/// property has its initial value. An animation does not change the properties.
/// </remarks>
public partial class SvgElement
{
    private const string LinkAttribute = "href";
    private const string QualifiedLinkAttribute = "xlink:href";
    private const char FragmentStart = '#';

    /// <summary>
    /// The nearest <c>svg</c> element around this one. The value is null for the outermost one of an image, and also for one
    /// directly inside of a <c>foreignObject</c> element.
    /// </summary>
    public SvgRootElement? OwnerSvg
    {
        get
        {
            var ancestor = ParentOrHost;
            if (this is SvgRootElement && ancestor is SvgForeignObjectElement or not SvgElement)
            {
                return null;
            }

            while (ancestor is not null and not SvgRootElement)
            {
                ancestor = ancestor.ParentOrHost;
            }

            return (SvgRootElement?)ancestor;
        }
    }

    /// <summary>The nearest element around this one that has coordinates of its own, or null.</summary>
    public SvgElement? ViewportElement
    {
        get
        {
            var ancestor = ParentOrHost;
            while (ancestor is not null and not (SvgRootElement or SvgSymbolElement or SvgImageElement))
            {
                ancestor = ancestor.ParentOrHost;
            }

            return (SvgElement?)ancestor;
        }
    }

    // Old images only have the attribute of the XLink standard.
    private protected sealed override string? LinkText => GetAttribute(HtmlAttribute.Href) ?? GetAttributeWithNamespace(NamespaceAddresses.XLink, LinkAttribute);

    // The old attribute changes if it is the only one.
    private protected sealed override void ChangeLinkText(string text)
    {
        if (!HasAttribute(HtmlAttribute.Href) && HasAttributeWithNamespace(NamespaceAddresses.XLink, LinkAttribute))
        {
            SetAttributeWithNamespace(NamespaceAddresses.XLink, QualifiedLinkAttribute, text);
        }
        else
        {
            SetAttribute(HtmlAttribute.Href, text);
        }
    }

    // The element that the link refers to, or null if that is outside of this document.
    internal Element? FindLinkTarget()
    {
        if (FindFragment() is not { } fragment)
        {
            return null;
        }

        var decodedFragment = Encoding.UTF8.GetString(PercentEncoder.Decode(Encoding.UTF8.GetBytes(fragment)));
        return FindReferencedElement(fragment) ?? FindReferencedElement(decodedFragment);
    }

    // The base address of the document does not matter for a fragment alone.
    private string? FindFragment()
    {
        if (LinkText is { } text && AsciiWhiteSpace.Trim(text) is [FragmentStart, .. var ownFragment])
        {
            return ownFragment;
        }

        if (FindLinkAddress() is not { Hash: [FragmentStart, .. var fragment] } address || WebAddress.Parse(Document.Address) is not { } documentAddress)
        {
            return null;
        }

        address.Hash = "";
        documentAddress.Hash = "";
        return address.Href == documentAddress.Href
            ? fragment
            : null;
    }
}
