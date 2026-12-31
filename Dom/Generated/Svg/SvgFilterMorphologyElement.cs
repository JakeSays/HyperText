// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that makes shapes thinner or thicker.</summary>
public sealed partial class SvgFilterMorphologyElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The keyword in the <c>operator</c> attribute. If this is missing or not valid, the value is
    /// <c>erode</c>.
    /// </summary>
    public SvgMorphologyOperator Operator
    {
        get => GetKeyword("operator", SvgKeywords.MorphologyOperator, SvgMorphologyOperator.Erode);
        set => SetKeyword("operator", SvgKeywords.MorphologyOperator, value);
    }

    /// <summary>
    /// The first number in the <c>radius</c> attribute. If this is missing or not valid, the value
    /// is <c>0</c>.
    /// </summary>
    public double RadiusX
    {
        get => GetFirstNumber("radius", 0);
        set => SetFirstNumber("radius", value, 0);
    }

    /// <summary>
    /// The second number in the <c>radius</c> attribute. If this is missing or not valid, the value
    /// is <c>0</c>.
    /// </summary>
    public double RadiusY
    {
        get => GetSecondNumber("radius", 0);
        set => SetSecondNumber("radius", value, 0);
    }

    internal SvgFilterMorphologyElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
