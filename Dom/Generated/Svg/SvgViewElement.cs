// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>A section of an SVG image that a URI can refer to.</summary>
public sealed partial class SvgViewElement : SvgElement
{
    /// <summary>
    /// The rectangle in the <c>viewBox</c> attribute, or null if this is missing or not valid.
    /// </summary>
    public DomRectangle? ViewBox
    {
        get => GetRectangle("viewBox");
        set => SetOptionalText("viewBox", value?.ToString());
    }

    /// <summary>
    /// The size and the place of the image, from the <c>preserveAspectRatio</c> attribute.
    /// </summary>
    public SvgAspectRatio AspectRatio
    {
        get => GetAspectRatio("preserveAspectRatio");
        set => SetText("preserveAspectRatio", value.ToString());
    }

    internal SvgViewElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
