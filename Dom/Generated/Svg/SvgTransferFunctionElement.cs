// CodeGenerator produced this file from filter-effects.idl and ElementClasses.txt. Change them and
// run the tool again.

using System.Collections.Immutable;

namespace HyperText.Dom.Svg;

/// <summary>The base of the elements that change a color component of a filtered image.</summary>
public abstract partial class SvgTransferFunctionElement : SvgElement
{
    /// <summary>
    /// The keyword in the <c>type</c> attribute. If this is missing or not valid, the value is
    /// <c>identity</c>.
    /// </summary>
    public SvgTransferFunctionKind Type
    {
        get => GetKeyword("type", SvgKeywords.TransferFunctionKind, SvgTransferFunctionKind.Identity);
        set => SetKeyword("type", SvgKeywords.TransferFunctionKind, value);
    }

    /// <summary>
    /// The numbers in the <c>tableValues</c> attribute. If this is missing or not valid, the list
    /// is empty.
    /// </summary>
    public ImmutableArray<double> TableValues
    {
        get => GetNumbers("tableValues");
        set => SetText("tableValues", SvgValues.Join(value));
    }

    /// <summary>
    /// The number in the <c>slope</c> attribute. If this is missing or not valid, the value is
    /// <c>1</c>.
    /// </summary>
    public double Slope
    {
        get => GetNumber("slope", 1);
        set => SetNumber("slope", value);
    }

    /// <summary>
    /// The number in the <c>intercept</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Intercept
    {
        get => GetNumber("intercept", 0);
        set => SetNumber("intercept", value);
    }

    /// <summary>
    /// The number in the <c>amplitude</c> attribute. If this is missing or not valid, the value is
    /// <c>1</c>.
    /// </summary>
    public double Amplitude
    {
        get => GetNumber("amplitude", 1);
        set => SetNumber("amplitude", value);
    }

    /// <summary>
    /// The number in the <c>exponent</c> attribute. If this is missing or not valid, the value is
    /// <c>1</c>.
    /// </summary>
    public double Exponent
    {
        get => GetNumber("exponent", 1);
        set => SetNumber("exponent", value);
    }

    /// <summary>
    /// The number in the <c>offset</c> attribute. If this is missing or not valid, the value is
    /// <c>0</c>.
    /// </summary>
    public double Offset
    {
        get => GetNumber("offset", 0);
        set => SetNumber("offset", value);
    }

    private protected SvgTransferFunctionElement(Document document, ElementName name, AttributeSet attributes)
        : base(document, name, attributes)
    {
    }
}
