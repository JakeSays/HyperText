using HyperText.Dom.Elements;
using HyperText.Dom.Svg;

namespace HyperText.Dom;

// Properties of the document that show the content or an attribute of one of its elements.
public sealed partial class Document
{
    /// <summary>The outermost element of an SVG image, or null for another document.</summary>
    public SvgRootElement? RootSvg => DocumentElement as SvgRootElement;

    /// <summary>
    /// The title from the first <c>title</c> element. Unnecessary white space is removed. For an
    /// SVG image, the title of its outermost element counts. If the document lacks a place for a
    /// title, setting it does nothing.
    /// </summary>
    public string Title
    {
        get
        {
            var text = RootSvg is { } root
                ? FindSvgTitle(root)?.GetChildText()
                : FindTitle()?.Text;
            return text is null
                ? ""
                : AsciiWhiteSpace.Collapse(text);
        }

        set
        {
            if (FindOrCreateTitle() is { } title)
            {
                title.TextContent = value;
            }
        }
    }

    /// <summary>
    /// The <see cref="HtmlElement.TextDirection" /> of the <c>html</c> element, or an empty string.
    /// </summary>
    public string TextDirection
    {
        get => (DocumentElement as RootElement)?.TextDirection ?? "";
        set
        {
            if (DocumentElement is RootElement root)
            {
                root.TextDirection = value;
            }
        }
    }

    /// <summary>
    /// Whether the user can edit the whole document. The host decides what an editor does with this
    /// property.
    /// </summary>
    public bool IsDesignMode { get; set; }

    /// <summary>The <c>text</c> attribute of the body, or an empty string.</summary>
    public string TextColor
    {
        get => GetBodyAttribute(HtmlAttribute.Text);
        set => SetBodyAttribute(HtmlAttribute.Text, value);
    }

    /// <summary>The <c>link</c> attribute of the body, or an empty string.</summary>
    public string LinkColor
    {
        get => GetBodyAttribute(HtmlAttribute.Link);
        set => SetBodyAttribute(HtmlAttribute.Link, value);
    }

    /// <summary>The <c>vlink</c> attribute of the body, or an empty string.</summary>
    public string VisitedLinkColor
    {
        get => GetBodyAttribute(HtmlAttribute.Vlink);
        set => SetBodyAttribute(HtmlAttribute.Vlink, value);
    }

    /// <summary>The <c>alink</c> attribute of the body, or an empty string.</summary>
    public string ActiveLinkColor
    {
        get => GetBodyAttribute(HtmlAttribute.Alink);
        set => SetBodyAttribute(HtmlAttribute.Alink, value);
    }

    /// <summary>The <c>bgcolor</c> attribute of the body, or an empty string.</summary>
    public string BackgroundColor
    {
        get => GetBodyAttribute(HtmlAttribute.Bgcolor);
        set => SetBodyAttribute(HtmlAttribute.Bgcolor, value);
    }

    private static SvgTitleElement? FindSvgTitle(SvgRootElement root)
    {
        var child = root.FirstElementChild;
        while (child is not null and not SvgTitleElement)
        {
            child = child.NextElementSibling;
        }

        return (SvgTitleElement?)child;
    }

    private TitleElement? FindTitle()
    {
        foreach (var node in Descendants)
        {
            if (node is TitleElement title)
            {
                return title;
            }
        }

        return null;
    }

    private Element? FindOrCreateTitle()
    {
        switch (DocumentElement)
        {
            case SvgRootElement root:
                return FindSvgTitle(root) ?? root.InsertBefore(CreateElement(SvgElementNames.Title), root.FirstChild);
            case HtmlElement:
                return FindTitle() ?? Head?.AppendChild(CreateElement(HtmlTag.Title));
            default:
                return null;
        }
    }

    // A frameset does not count here.
    private string GetBodyAttribute(HtmlAttribute attribute)
    {
        return (Body as BodyElement)?.GetAttribute(attribute) ?? "";
    }

    private void SetBodyAttribute(HtmlAttribute attribute, string value)
    {
        (Body as BodyElement)?.SetAttribute(attribute, value);
    }
}
