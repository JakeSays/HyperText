// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

namespace HyperText.Dom.Svg;

/// <summary>A step of a filter that illuminates an image like a shiny surface.</summary>
public sealed partial class SvgFilterSpecularLightingElement : SvgFilterPrimitiveElement
{
    /// <summary>The <c>in</c> attribute, or an empty string.</summary>
    public string Input1
    {
        get => GetText("in");
        set => SetText("in", value);
    }

    /// <summary>
    /// The number in the <c>surfaceScale</c> attribute. If this is missing or not valid, the value
    /// is <c>1</c>.
    /// </summary>
    public double SurfaceScale
    {
        get => GetNumber("surfaceScale", 1);
        set => SetNumber("surfaceScale", value);
    }

    /// <summary>
    /// The number in the <c>specularConstant</c> attribute. If this is missing or not valid, the
    /// value is <c>1</c>.
    /// </summary>
    public double SpecularConstant
    {
        get => GetNumber("specularConstant", 1);
        set => SetNumber("specularConstant", value);
    }

    /// <summary>
    /// The number in the <c>specularExponent</c> attribute. If this is missing or not valid, the
    /// value is <c>1</c>.
    /// </summary>
    public double SpecularExponent
    {
        get => GetNumber("specularExponent", 1);
        set => SetNumber("specularExponent", value);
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

    internal SvgFilterSpecularLightingElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
