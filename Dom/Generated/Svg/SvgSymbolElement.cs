// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>An SVG image to use at several places.</summary>
public sealed partial class SvgSymbolElement : SvgGraphicsElement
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

    internal SvgSymbolElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
