// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that combines two images.</summary>
public sealed partial class SvgFilterCompositeElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>The <c>in2</c> attribute, or an empty string.</summary>
    public string Input2
    {
        get => GetText("in2");
        set => SetText("in2", value);
    }

    /// <summary>
    /// The keyword in the <c>operator</c> attribute. If this is missing or not valid, the value is
    /// <c>over</c>.
    /// </summary>
    public SvgCompositeOperator Operator
    {
        get => GetKeyword("operator", SvgKeywords.CompositeOperator, SvgCompositeOperator.Over);
        set => SetKeyword("operator", SvgKeywords.CompositeOperator, value);
    }

    /// <summary>
    /// The number in the <c>k1</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double K1
    {
        get => GetNumber("k1", 0);
        set => SetNumber("k1", value);
    }

    /// <summary>
    /// The number in the <c>k2</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double K2
    {
        get => GetNumber("k2", 0);
        set => SetNumber("k2", value);
    }

    /// <summary>
    /// The number in the <c>k3</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double K3
    {
        get => GetNumber("k3", 0);
        set => SetNumber("k3", value);
    }

    /// <summary>
    /// The number in the <c>k4</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double K4
    {
        get => GetNumber("k4", 0);
        set => SetNumber("k4", value);
    }

    internal SvgFilterCompositeElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
