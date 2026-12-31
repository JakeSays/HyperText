// CodeGenerator produced this file from SVG.idl and ElementClasses.txt. Change them and run the
// tool again.

namespace HyperText.Dom.Svg;

/// <summary>A rectangle, which can have round corners.</summary>
public sealed partial class SvgRectangleElement : SvgGeometryElement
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
    /// <c>0</c>.
    /// </summary>
    public SvgLength Width
    {
        get => GetLength("width", 0);
        set => SetText("width", value.ToString());
    }

    /// <summary>
    /// The length in the <c>height</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public SvgLength Height
    {
        get => GetLength("height", 0);
        set => SetText("height", value.ToString());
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

    internal SvgRectangleElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
