// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>A change of topic between paragraphs, usually displayed as a line.</summary>
public sealed partial class HorizontalRuleElement : HtmlElement
{
    /// <summary>The <c>align</c> attribute, or an empty string.</summary>
    public string Align
    {
        get => GetAttribute(HtmlAttribute.Align) ?? "";
        set => SetAttribute(HtmlAttribute.Align, value);
    }

    /// <summary>The <c>color</c> attribute, or an empty string.</summary>
    public string Color
    {
        get => GetAttribute(HtmlAttribute.Color) ?? "";
        set => SetAttribute(HtmlAttribute.Color, value);
    }

    /// <summary>Whether the element has the <c>noshade</c> attribute.</summary>
    public bool LacksShade
    {
        get => HasAttribute(HtmlAttribute.Noshade);
        set => SetFlag(HtmlAttribute.Noshade, value);
    }

    /// <summary>The <c>size</c> attribute, or an empty string.</summary>
    public string Size
    {
        get => GetAttribute(HtmlAttribute.Size) ?? "";
        set => SetAttribute(HtmlAttribute.Size, value);
    }

    /// <summary>The <c>width</c> attribute, or an empty string.</summary>
    public string Width
    {
        get => GetAttribute(HtmlAttribute.Width) ?? "";
        set => SetAttribute(HtmlAttribute.Width, value);
    }

    internal HorizontalRuleElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
