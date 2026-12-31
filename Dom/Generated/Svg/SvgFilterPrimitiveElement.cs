// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>The base of the steps of a filter.</summary>
public abstract partial class SvgFilterPrimitiveElement : SvgElement
{
    /// <summary>
    /// The length in the <c>x</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength X
    {
        get => GetLength("x", new(0, LengthUnit.Percentage));
        set => SetText("x", value.ToString());
    }

    /// <summary>
    /// The length in the <c>y</c> attribute. If this is missing or not valid, the value is
    /// <c>0%</c>.
    /// </summary>
    public SvgLength Y
    {
        get => GetLength("y", new(0, LengthUnit.Percentage));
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

    /// <summary>The <c>result</c> attribute, or an empty string.</summary>
    public string ResultName
    {
        get => GetText("result");
        set => SetText("result", value);
    }

    private protected SvgFilterPrimitiveElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
