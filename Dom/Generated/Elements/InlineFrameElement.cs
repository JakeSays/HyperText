// TableGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the tool again.

namespace Std.Html.Dom.Elements;

/// <summary>A document inside of another one.</summary>
public sealed partial class InlineFrameElement : HtmlElement
{
    /// <summary>The absolute address from the <c>src</c> attribute, or its text if that is not an address.</summary>
    public string Source
    {
        get => GetAddress(HtmlAttribute.Src);
        set => SetAttribute(HtmlAttribute.Src, value);
    }

    /// <summary>The <c>name</c> attribute, or an empty string.</summary>
    public string NameAttribute
    {
        get => GetAttribute(HtmlAttribute.Name) ?? "";
        set => SetAttribute(HtmlAttribute.Name, value);
    }

    /// <summary>A live view of the words in the <c>sandbox</c> attribute.</summary>
    public TokenList Sandbox => new(this, HtmlAttributeNames.Sandbox, SupportedTokens.Sandbox);

    /// <summary>The <c>allow</c> attribute, or an empty string.</summary>
    public string Allow
    {
        get => GetAttribute(HtmlAttribute.Allow) ?? "";
        set => SetAttribute(HtmlAttribute.Allow, value);
    }

    /// <summary>Whether the element has the <c>allowfullscreen</c> attribute.</summary>
    public bool AllowsFullScreen
    {
        get => HasAttribute(HtmlAttribute.Allowfullscreen);
        set => SetFlag(HtmlAttribute.Allowfullscreen, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    /// <summary>The <c>height</c> attribute, or an empty string.</summary>
    public string Height
    {
        get => GetAttribute(HtmlAttribute.Height) ?? "";
        set => SetAttribute(HtmlAttribute.Height, value);
    }

    /// <summary>
    /// The keyword in the <c>referrerpolicy</c> attribute: <c>no-referrer</c>, <c>no-referrer-when-downgrade</c>,
    /// <c>same-origin</c>, <c>origin</c>, <c>strict-origin</c>, <c>origin-when-cross-origin</c>,
    /// <c>strict-origin-when-cross-origin</c> or <c>unsafe-url</c>. This is an empty string if the attribute is missing
    /// or has another value.
    /// </summary>
    public string ReferrerPolicy
    {
        get => AttributeKeywords.ReferrerPolicy.Find(GetAttribute(HtmlAttribute.Referrerpolicy)) ?? "";
        set => SetAttribute(HtmlAttribute.Referrerpolicy, value);
    }

    /// <summary>
    /// The keyword in the <c>loading</c> attribute: <c>lazy</c> or <c>eager</c>. This is <c>eager</c> if the attribute
    /// is missing or has another value.
    /// </summary>
    public string Loading
    {
        get => AttributeKeywords.Loading.Find(GetAttribute(HtmlAttribute.Loading)) ?? "";
        set => SetAttribute(HtmlAttribute.Loading, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>scrolling</c> attribute, or an empty string.</summary>
    public string Scrolling
    {
        get => GetAttribute(HtmlAttribute.Scrolling) ?? "";
        set => SetAttribute(HtmlAttribute.Scrolling, value);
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

    internal InlineFrameElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
