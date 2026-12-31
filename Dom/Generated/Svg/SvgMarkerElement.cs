// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

using HyperText.Dom.Geometry;

namespace HyperText.Dom.Svg;

/// <summary>A symbol for the ends and corners of lines, such as an arrowhead.</summary>
public sealed partial class SvgMarkerElement : SvgElement
{
    /// <summary>
    /// The length in the <c>refX</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength ReferenceX
    {
        get => GetLength("refX", 0);
        set => SetText("refX", value.ToString());
    }

    /// <summary>
    /// The length in the <c>refY</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength ReferenceY
    {
        get => GetLength("refY", 0);
        set => SetText("refY", value.ToString());
    }

    /// <summary>
    /// The keyword in the <c>markerUnits</c> attribute. If this is missing or not valid, the value
    /// is <c>strokeWidth</c>.
    /// </summary>
    public SvgMarkerUnits MarkerUnits
    {
        get => GetKeyword("markerUnits", SvgKeywords.MarkerUnits, SvgMarkerUnits.StrokeWidth);
        set => SetKeyword("markerUnits", SvgKeywords.MarkerUnits, value);
    }

    /// <summary>
    /// The length in the <c>markerWidth</c> attribute. If this is missing or not valid, the value
    /// is <c>3</c>.
    /// </summary>
    public SvgLength MarkerWidth
    {
        get => GetLength("markerWidth", 3);
        set => SetText("markerWidth", value.ToString());
    }

    /// <summary>
    /// The length in the <c>markerHeight</c> attribute. If this is missing or not valid, the value
    /// is <c>3</c>.
    /// </summary>
    public SvgLength MarkerHeight
    {
        get => GetLength("markerHeight", 3);
        set => SetText("markerHeight", value.ToString());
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

    internal SvgMarkerElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
