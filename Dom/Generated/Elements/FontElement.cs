// CodeGenerator produced this file from html.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Elements;

/// <summary>Text with another font.</summary>
public sealed partial class FontElement : HtmlElement
{
    /// <summary>The <c>color</c> attribute, or an empty string.</summary>
    public string Color
    {
        get => GetAttribute(HtmlAttribute.Color) ?? "";
        set => SetAttribute(HtmlAttribute.Color, value);
    }

    /// <summary>The <c>face</c> attribute, or an empty string.</summary>
    public string Face
    {
        get => GetAttribute(HtmlAttribute.Face) ?? "";
        set => SetAttribute(HtmlAttribute.Face, value);
    }

    /// <summary>The <c>size</c> attribute, or an empty string.</summary>
    public string Size
    {
        get => GetAttribute(HtmlAttribute.Size) ?? "";
        set => SetAttribute(HtmlAttribute.Size, value);
    }

    internal FontElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
