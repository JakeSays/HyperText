// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>An ellipse.</summary>
public sealed partial class SvgEllipseElement : SvgGeometryElement
{
    /// <summary>
    /// The length in the <c>cx</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength CenterX
    {
        get => GetLength("cx", 0);
        set => SetText("cx", value.ToString());
    }

    /// <summary>
    /// The length in the <c>cy</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength CenterY
    {
        get => GetLength("cy", 0);
        set => SetText("cy", value.ToString());
    }

    /// <summary>
    /// The length in the <c>rx</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength RadiusX
    {
        get => GetLength("rx", 0);
        set => SetText("rx", value.ToString());
    }

    /// <summary>
    /// The length in the <c>ry</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength RadiusY
    {
        get => GetLength("ry", 0);
        set => SetText("ry", value.ToString());
    }

    internal SvgEllipseElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
