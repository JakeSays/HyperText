// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A straight line.</summary>
public sealed partial class SvgLineElement : SvgGeometryElement
{
    /// <summary>
    /// The length in the <c>x1</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength X1
    {
        get => GetLength("x1", 0);
        set => SetText("x1", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y1</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Y1
    {
        get => GetLength("y1", 0);
        set => SetText("y1", value.ToString());
    }

    /// <summary>
    /// The length in the <c>x2</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength X2
    {
        get => GetLength("x2", 0);
        set => SetText("x2", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y2</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Y2
    {
        get => GetLength("y2", 0);
        set => SetText("y2", value.ToString());
    }

    internal SvgLineElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
