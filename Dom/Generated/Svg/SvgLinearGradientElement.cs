// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A gradient along a line.</summary>
public sealed partial class SvgLinearGradientElement : SvgGradientElement
{
    /// <summary>
    /// The length in the <c>x1</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength X1
    {
        get => GetLength("x1", new(0, LengthUnit.Percentage));
        set => SetText("x1", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y1</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength Y1
    {
        get => GetLength("y1", new(0, LengthUnit.Percentage));
        set => SetText("y1", value.ToString());
    }

    /// <summary>
    /// The length in the <c>x2</c> attribute. If this is missing or not valid, the value is
    /// <c>100%</c>.
    /// </summary>
    public SvgLength X2
    {
        get => GetLength("x2", new(100, LengthUnit.Percentage));
        set => SetText("x2", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y2</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength Y2
    {
        get => GetLength("y2", new(0, LengthUnit.Percentage));
        set => SetText("y2", value.ToString());
    }

    internal SvgLinearGradientElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
