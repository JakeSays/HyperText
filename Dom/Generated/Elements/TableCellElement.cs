// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A cell of a table.</summary>
public sealed partial class TableCellElement : HtmlElement
{
    /// <summary>
    /// The number in the <c>colspan</c> attribute, from 1 to 1000. If this is missing or not valid,
    /// the value is 1.
    /// </summary>
    public int ColumnSpan
    {
        get => GetClampedInteger(HtmlAttribute.Colspan, 1, 1, 1000);
        set => SetNonNegativeInteger(HtmlAttribute.Colspan, value, 1);
    }

    /// <summary>
    /// The number in the <c>rowspan</c> attribute, from 0 to 65534. If this is missing or not
    /// valid, the value is 1.
    /// </summary>
    public int RowSpan
    {
        get => GetClampedInteger(HtmlAttribute.Rowspan, 1, 0, 65534);
        set => SetNonNegativeInteger(HtmlAttribute.Rowspan, value, 1);
    }

    /// <summary>The <c>headers</c> attribute, or an empty string.</summary>
    public string Headers
    {
        get => GetAttribute(HtmlAttribute.Headers) ?? "";
        set => SetAttribute(HtmlAttribute.Headers, value);
    }

    /// <summary>
    /// The keyword in the <c>scope</c> attribute: <c>row</c>, <c>col</c>, <c>rowgroup</c> or
    /// <c>colgroup</c>. This is an empty string if the attribute is missing or has another value.
    /// </summary>
    public string Scope
    {
        get => AttributeKeywords.CellScope.Find(GetAttribute(HtmlAttribute.Scope)) ?? "";
        set => SetAttribute(HtmlAttribute.Scope, value);
    }

    /// <summary>The <c>abbr</c> attribute, or an empty string.</summary>
    public string Abbreviation
    {
        get => GetAttribute(HtmlAttribute.Abbr) ?? "";
        set => SetAttribute(HtmlAttribute.Abbr, value);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>axis</c> attribute, or an empty string.</summary>
    public string Axis
    {
        get => GetAttribute(HtmlAttribute.Axis) ?? "";
        set => SetAttribute(HtmlAttribute.Axis, value);
    }

    /// <summary>The <c>height</c> attribute, or an empty string.</summary>
    public string Height
    {
        get => GetAttribute(HtmlAttribute.Height) ?? "";
        set => SetAttribute(HtmlAttribute.Height, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    /// <summary>The <c>char</c> attribute, or an empty string.</summary>
    public string AlignmentCharacter
    {
        get => GetAttribute(HtmlAttribute.Char) ?? "";
        set => SetAttribute(HtmlAttribute.Char, value);
    }

    /// <summary>The <c>charoff</c> attribute, or an empty string.</summary>
    public string AlignmentCharacterOffset
    {
        get => GetAttribute(HtmlAttribute.Charoff) ?? "";
        set => SetAttribute(HtmlAttribute.Charoff, value);
    }

    /// <summary>Whether the element has the <c>nowrap</c> attribute.</summary>
    public bool PreventsLineBreaks
    {
        get => HasAttribute(HtmlAttribute.Nowrap);
        set => SetFlag(HtmlAttribute.Nowrap, value);
    }

    /// <summary>The <c>valign</c> attribute, or an empty string.</summary>
    public string VerticalAlign
    {
        get => GetAttribute(HtmlAttribute.Valign) ?? "";
        set => SetAttribute(HtmlAttribute.Valign, value);
    }

    /// <summary>The <c>bgcolor</c> attribute, or an empty string.</summary>
    public string BackgroundColor
    {
        get => GetAttribute(HtmlAttribute.Bgcolor) ?? "";
        set => SetAttribute(HtmlAttribute.Bgcolor, value);
    }

    internal TableCellElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
