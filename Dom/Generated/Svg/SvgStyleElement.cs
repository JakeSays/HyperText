// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A style sheet inside of an SVG image.</summary>
public sealed partial class SvgStyleElement : SvgElement
{
    /// <summary>The <c>type</c> attribute, or an empty string.</summary>
    public string Type
    {
        get => GetAttribute(HtmlAttribute.Type) ?? "";
        set => SetAttribute(HtmlAttribute.Type, value);
    }

    /// <summary>The <c>media</c> attribute, or an empty string.</summary>
    public string Media
    {
        get => GetAttribute(HtmlAttribute.Media) ?? "";
        set => SetAttribute(HtmlAttribute.Media, value);
    }

    /// <summary>The <c>title</c> attribute, or an empty string.</summary>
    public string Title
    {
        get => GetAttribute(HtmlAttribute.Title) ?? "";
        set => SetAttribute(HtmlAttribute.Title, value);
    }

    internal SvgStyleElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
