// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that blurs an image.</summary>
public sealed partial class SvgFilterGaussianBlurElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The first number in the <c>stdDeviation</c> attribute. If this is missing or not valid, the
    /// value is <c>0</c>.
    /// </summary>
    public double StandardDeviationX
    {
        get => GetFirstNumber("stdDeviation", 0);
        set => SetFirstNumber("stdDeviation", value, 0);
    }

    /// <summary>
    /// The second number in the <c>stdDeviation</c> attribute. If this is missing or not valid, the
    /// value is <c>0</c>.
    /// </summary>
    public double StandardDeviationY
    {
        get => GetSecondNumber("stdDeviation", 0);
        set => SetSecondNumber("stdDeviation", value, 0);
    }

    /// <summary>
    /// The keyword in the <c>edgeMode</c> attribute. If this is missing or not valid, the value is
    /// <c>none</c>.
    /// </summary>
    public SvgEdgeMode EdgeMode
    {
        get => GetKeyword("edgeMode", SvgKeywords.EdgeMode, SvgEdgeMode.None);
        set => SetKeyword("edgeMode", SvgKeywords.EdgeMode, value);
    }

    internal SvgFilterGaussianBlurElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
