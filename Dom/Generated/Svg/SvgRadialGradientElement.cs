// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A gradient between two circles.</summary>
public sealed partial class SvgRadialGradientElement : SvgGradientElement
{
    /// <summary>
    /// The length in the <c>cx</c> attribute. If this is missing or not valid, the value is
    /// <c>50%</c>.
    /// </summary>
    public SvgLength CenterX
    {
        get => GetLength("cx", new(50, LengthUnit.Percentage));
        set => SetText("cx", value.ToString());
    }

    /// <summary>
    /// The length in the <c>cy</c> attribute. If this is missing or not valid, the value is
    /// <c>50%</c>.
    /// </summary>
    public SvgLength CenterY
    {
        get => GetLength("cy", new(50, LengthUnit.Percentage));
        set => SetText("cy", value.ToString());
    }

    /// <summary>
    /// The length in the <c>r</c> attribute. If this is missing or not valid, the value is
    /// <c>50%</c>.
    /// </summary>
    public SvgLength Radius
    {
        get => GetLength("r", new(50, LengthUnit.Percentage));
        set => SetText("r", value.ToString());
    }

    /// <summary>
    /// The length in the <c>fx</c> attribute. If this is missing or not valid, the value is
    /// <c>50%</c>.
    /// </summary>
    public SvgLength FocusX
    {
        get => GetLength("fx", new(50, LengthUnit.Percentage));
        set => SetText("fx", value.ToString());
    }

    /// <summary>
    /// The length in the <c>fy</c> attribute. If this is missing or not valid, the value is
    /// <c>50%</c>.
    /// </summary>
    public SvgLength FocusY
    {
        get => GetLength("fy", new(50, LengthUnit.Percentage));
        set => SetText("fy", value.ToString());
    }

    /// <summary>
    /// The length in the <c>fr</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength FocusRadius
    {
        get => GetLength("fr", new(0, LengthUnit.Percentage));
        set => SetText("fr", value.ToString());
    }

    internal SvgRadialGradientElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
