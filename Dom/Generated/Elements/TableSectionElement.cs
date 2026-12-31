// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A group of rows in a table.</summary>
public sealed partial class TableSectionElement : HtmlElement
{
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

    internal TableSectionElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
