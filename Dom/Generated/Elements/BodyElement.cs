// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>The content of a document.</summary>
public sealed partial class BodyElement : HtmlElement
{
    /// <summary>The <c>text</c> attribute, or an empty string.</summary>
    public string TextColor
    {
        get => GetAttribute(HtmlAttribute.Text) ?? "";
        set => SetAttribute(HtmlAttribute.Text, value);
    }

    /// <summary>The <c>link</c> attribute, or an empty string.</summary>
    public string LinkColor
    {
        get => GetAttribute(HtmlAttribute.Link) ?? "";
        set => SetAttribute(HtmlAttribute.Link, value);
    }

    /// <summary>The <c>vlink</c> attribute, or an empty string.</summary>
    public string VisitedLinkColor
    {
        get => GetAttribute(HtmlAttribute.Vlink) ?? "";
        set => SetAttribute(HtmlAttribute.Vlink, value);
    }

    /// <summary>The <c>alink</c> attribute, or an empty string.</summary>
    public string ActiveLinkColor
    {
        get => GetAttribute(HtmlAttribute.Alink) ?? "";
        set => SetAttribute(HtmlAttribute.Alink, value);
    }

    /// <summary>The <c>bgcolor</c> attribute, or an empty string.</summary>
    public string BackgroundColor
    {
        get => GetAttribute(HtmlAttribute.Bgcolor) ?? "";
        set => SetAttribute(HtmlAttribute.Bgcolor, value);
    }

    /// <summary>The <c>background</c> attribute, or an empty string.</summary>
    public string Background
    {
        get => GetAttribute(HtmlAttribute.Background) ?? "";
        set => SetAttribute(HtmlAttribute.Background, value);
    }

    internal BodyElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
