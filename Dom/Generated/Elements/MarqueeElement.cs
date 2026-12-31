// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Text that moves.</summary>
public sealed partial class MarqueeElement : HtmlElement
{
    /// <summary>The <c>behavior</c> attribute, or an empty string.</summary>
    public string Behavior
    {
        get => GetAttribute(HtmlAttribute.Behavior) ?? "";
        set => SetAttribute(HtmlAttribute.Behavior, value);
    }

    /// <summary>The <c>bgcolor</c> attribute, or an empty string.</summary>
    public string BackgroundColor
    {
        get => GetAttribute(HtmlAttribute.Bgcolor) ?? "";
        set => SetAttribute(HtmlAttribute.Bgcolor, value);
    }

    /// <summary>The <c>direction</c> attribute, or an empty string.</summary>
    public string Direction
    {
        get => GetAttribute(HtmlAttribute.Direction) ?? "";
        set => SetAttribute(HtmlAttribute.Direction, value);
    }

    /// <summary>The <c>height</c> attribute, or an empty string.</summary>
    public string Height
    {
        get => GetAttribute(HtmlAttribute.Height) ?? "";
        set => SetAttribute(HtmlAttribute.Height, value);
    }

    /// <summary>
    /// The number in the <c>hspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int HorizontalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Hspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Hspace, value, 0);
    }

    /// <summary>
    /// The number in the <c>scrollamount</c> attribute. If this is missing or not valid, the value
    /// is 6.
    /// </summary>
    public int ScrollAmount
    {
        get => GetNonNegativeInteger(HtmlAttribute.Scrollamount, 6);
        set => SetNonNegativeInteger(HtmlAttribute.Scrollamount, value, 6);
    }

    /// <summary>
    /// The number in the <c>scrolldelay</c> attribute. If this is missing or not valid, the value
    /// is 85.
    /// </summary>
    public int ScrollDelay
    {
        get => GetNonNegativeInteger(HtmlAttribute.Scrolldelay, 85);
        set => SetNonNegativeInteger(HtmlAttribute.Scrolldelay, value, 85);
    }

    /// <summary>Whether the element has the <c>truespeed</c> attribute.</summary>
    public bool UsesTrueSpeed
    {
        get => HasAttribute(HtmlAttribute.Truespeed);
        set => SetFlag(HtmlAttribute.Truespeed, value);
    }

    /// <summary>
    /// The number in the <c>vspace</c> attribute. If this is missing or not valid, the value is 0.
    /// </summary>
    public int VerticalSpace
    {
        get => GetNonNegativeInteger(HtmlAttribute.Vspace, 0);
        set => SetNonNegativeInteger(HtmlAttribute.Vspace, value, 0);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    internal MarqueeElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
