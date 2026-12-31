// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A table.</summary>
public sealed partial class TableElement : HtmlElement
{
    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>border</c> attribute, or an empty string.</summary>
    public string Border
    {
        get => GetAttribute(HtmlAttribute.Border) ?? "";
        set => SetAttribute(HtmlAttribute.Border, value);
    }

    /// <summary>The <c>frame</c> attribute, or an empty string.</summary>
    public string Frame
    {
        get => GetAttribute(HtmlAttribute.Frame) ?? "";
        set => SetAttribute(HtmlAttribute.Frame, value);
    }

    /// <summary>The <c>rules</c> attribute, or an empty string.</summary>
    public string Rules
    {
        get => GetAttribute(HtmlAttribute.Rules) ?? "";
        set => SetAttribute(HtmlAttribute.Rules, value);
    }

    /// <summary>The <c>summary</c> attribute, or an empty string.</summary>
    public string Summary
    {
        get => GetAttribute(HtmlAttribute.Summary) ?? "";
        set => SetAttribute(HtmlAttribute.Summary, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    /// <summary>The <c>bgcolor</c> attribute, or an empty string.</summary>
    public string BackgroundColor
    {
        get => GetAttribute(HtmlAttribute.Bgcolor) ?? "";
        set => SetAttribute(HtmlAttribute.Bgcolor, value);
    }

    /// <summary>The <c>cellpadding</c> attribute, or an empty string.</summary>
    public string CellPadding
    {
        get => GetAttribute(HtmlAttribute.Cellpadding) ?? "";
        set => SetAttribute(HtmlAttribute.Cellpadding, value);
    }

    /// <summary>The <c>cellspacing</c> attribute, or an empty string.</summary>
    public string CellSpacing
    {
        get => GetAttribute(HtmlAttribute.Cellspacing) ?? "";
        set => SetAttribute(HtmlAttribute.Cellspacing, value);
    }

    internal TableElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
