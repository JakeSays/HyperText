// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that adds a shadow.</summary>
public sealed partial class SvgFilterDropShadowElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The number in the <c>dx</c> attribute. If this is missing or not valid, the value is
    /// <c>2</c>.
    /// </summary>
    public double OffsetX
    {
        get => GetNumber("dx", 2);
        set => SetNumber("dx", value);
    }

    /// <summary>
    /// The number in the <c>dy</c> attribute. If this is missing or not valid, the value is
    /// <c>2</c>.
    /// </summary>
    public double OffsetY
    {
        get => GetNumber("dy", 2);
        set => SetNumber("dy", value);
    }

    /// <summary>
    /// The first number in the <c>stdDeviation</c> attribute. If this is missing or not valid, the
    /// value is <c>2</c>.
    /// </summary>
    public double StandardDeviationX
    {
        get => GetFirstNumber("stdDeviation", 2);
        set => SetFirstNumber("stdDeviation", value, 2);
    }

    /// <summary>
    /// The second number in the <c>stdDeviation</c> attribute. If this is missing or not valid, the
    /// value is <c>2</c>.
    /// </summary>
    public double StandardDeviationY
    {
        get => GetSecondNumber("stdDeviation", 2);
        set => SetSecondNumber("stdDeviation", value, 2);
    }

    internal SvgFilterDropShadowElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
