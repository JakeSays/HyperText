// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A circle.</summary>
public sealed partial class SvgCircleElement : SvgGeometryElement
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
    /// The length in the <c>r</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Radius
    {
        get => GetLength("r", 0);
        set => SetText("r", value.ToString());
    }

    internal SvgCircleElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
