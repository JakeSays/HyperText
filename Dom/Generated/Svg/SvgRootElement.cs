// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>An SVG image, or a part of one with its own coordinates.</summary>
public sealed partial class SvgRootElement : SvgGraphicsElement
{
    /// <summary>
    /// The length in the <c>x</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength X
    {
        get => GetLength("x", 0);
        set => SetText("x", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Y
    {
        get => GetLength("y", 0);
        set => SetText("y", value.ToString());
    }

    /// <summary>
    /// The length in the <c>width</c> attribute. If this is missing or not valid, the value is
    /// <c>100%</c>.
    /// </summary>
    public SvgLength Width
    {
        get => GetLength("width", new(100, LengthUnit.Percentage));
        set => SetText("width", value.ToString());
    }

    /// <summary>
    /// The length in the <c>height</c> attribute. If this is missing or not valid, the value is
    /// <c>100%</c>.
    /// </summary>
    public SvgLength Height
    {
        get => GetLength("height", new(100, LengthUnit.Percentage));
        set => SetText("height", value.ToString());
    }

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

    internal SvgRootElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
