// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>One or more columns of a table.</summary>
public sealed partial class TableColumnElement : HtmlElement
{
    /// <summary>
    /// The number in the <c>span</c> attribute, from 1 to 1000. If this is missing or not valid,
    /// the value is 1.
    /// </summary>
    public int Span
    {
        get => GetClampedInteger(HtmlAttribute.Span, 1, 1, 1000);
        set => SetNonNegativeInteger(HtmlAttribute.Span, value, 1);
    }

    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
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

    /// <summary>The <c>valign</c> attribute, or an empty string.</summary>
    public string VerticalAlign
    {
        get => GetAttribute(HtmlAttribute.Valign) ?? "";
        set => SetAttribute(HtmlAttribute.Valign, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    internal TableColumnElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
