// TableGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the tool again.

namespace Std.Html.Dom.Elements;

/// <summary>A document inside of a frameset.</summary>
public sealed partial class FrameElement : HtmlElement
{
    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>The <c>scrolling</c> attribute, or an empty string.</summary>
    public string Scrolling
    {
        get => GetAttribute(HtmlAttribute.Scrolling) ?? "";
        set => SetAttribute(HtmlAttribute.Scrolling, value);
    }

    /// <summary>The absolute address from the <c>src</c> attribute, or its text if that is not an address.</summary>
    public string Source
    {
        get => GetAddress(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>frameborder</c> attribute, or an empty string.</summary>
    public string FrameBorder
    {
        get => GetAttribute(HtmlAttribute.Frameborder) ?? "";
        set => SetAttribute(HtmlAttribute.Frameborder, value);
    }

    /// <summary>
    /// The absolute address from the <c>longdesc</c> attribute, or its text if that is not an address.
    /// </summary>
    public string LongDescription
    {
        get => GetAddress(HtmlAttribute.Longdesc);
        set => SetAttribute(HtmlAttribute.Longdesc, value);
    }

    /// <summary>Whether the element has the <c>noresize</c> attribute.</summary>
    public bool HasFixedSize
    {
        get => HasAttribute(HtmlAttribute.Noresize);
        set => SetFlag(HtmlAttribute.Noresize, value);
    }

    /// <summary>The <c>marginheight</c> attribute, or an empty string.</summary>
    public string MarginHeight
    {
        get => GetAttribute(HtmlAttribute.Marginheight) ?? "";
        set => SetAttribute(HtmlAttribute.Marginheight, value);
    }

    /// <summary>The <c>marginwidth</c> attribute, or an empty string.</summary>
    public string MarginWidth
    {
        get => GetAttribute(HtmlAttribute.Marginwidth) ?? "";
        set => SetAttribute(HtmlAttribute.Marginwidth, value);
    }

    internal FrameElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
