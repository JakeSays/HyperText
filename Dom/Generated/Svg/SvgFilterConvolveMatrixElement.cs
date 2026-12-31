// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that combines each pixel with its neighbors.</summary>
public sealed partial class SvgFilterConvolveMatrixElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The first number in the <c>order</c> attribute. If this is missing or not valid, the value
    /// is <c>3</c>.
    /// </summary>
    public int OrderX
    {
        get => GetFirstInteger("order", 3);
        set => SetFirstNumber("order", value, 3);
    }

    /// <summary>
    /// The second number in the <c>order</c> attribute. If this is missing or not valid, the value
    /// is <c>3</c>.
    /// </summary>
    public int OrderY
    {
        get => GetSecondInteger("order", 3);
        set => SetSecondNumber("order", value, 3);
    }

    /// <summary>
    /// The numbers in the <c>kernelMatrix</c> attribute. If this is missing or not valid, the list
    /// is empty.
    /// </summary>
    public ImmutableArray<double> KernelMatrix
    {
        get => GetNumbers("kernelMatrix");
        set => SetText("kernelMatrix", SvgValues.Join(value));
    }

    /// <summary>
    /// The number in the <c>divisor</c> attribute. If this is missing or not valid, the value is
    /// <c>1</c>.
    /// </summary>
    public double Divisor
    {
        get => GetNumber("divisor", 1);
        set => SetNumber("divisor", value);
    }

    /// <summary>
    /// The number in the <c>bias</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Bias
    {
        get => GetNumber("bias", 0);
        set => SetNumber("bias", value);
    }

    /// <summary>
    /// The number in the <c>targetX</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public int TargetX
    {
        get => GetInteger("targetX", 0);
        set => SetInteger("targetX", value);
    }

    /// <summary>
    /// The number in the <c>targetY</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public int TargetY
    {
        get => GetInteger("targetY", 0);
        set => SetInteger("targetY", value);
    }

    /// <summary>
    /// The keyword in the <c>edgeMode</c> attribute. If this is missing or not valid, the value is
    /// <c>duplicate</c>.
    /// </summary>
    public SvgEdgeMode EdgeMode
    {
        get => GetKeyword("edgeMode", SvgKeywords.EdgeMode, SvgEdgeMode.Duplicate);
        set => SetKeyword("edgeMode", SvgKeywords.EdgeMode, value);
    }

    /// <summary>
    /// The first number in the <c>kernelUnitLength</c> attribute. If this is missing or not valid,
    /// the value is <c>0</c>.
    /// </summary>
    public double KernelUnitLengthX
    {
        get => GetFirstNumber("kernelUnitLength", 0);
        set => SetFirstNumber("kernelUnitLength", value, 0);
    }

    /// <summary>
    /// The second number in the <c>kernelUnitLength</c> attribute. If this is missing or not valid,
    /// the value is <c>0</c>.
    /// </summary>
    public double KernelUnitLengthY
    {
        get => GetSecondNumber("kernelUnitLength", 0);
        set => SetSecondNumber("kernelUnitLength", value, 0);
    }

    /// <summary>Whether the <c>preserveAlpha</c> attribute is <c>true</c>.</summary>
    public bool PreservesAlpha
    {
        get => GetBoolean("preserveAlpha");
        set => SetBoolean("preserveAlpha", value);
    }

    internal SvgFilterConvolveMatrixElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
