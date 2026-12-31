namespace HyperText.Dom.Elements;

// Each value stays in the range that the others leave to it, even if the attribute contains another
// number.
public sealed partial class MeterElement
{
    /// <summary>
    /// The lower end of the range, from the <c>min</c> attribute. The usual value is 0.
    /// </summary>
    public double Minimum
    {
        get => GetNumber(HtmlAttribute.Min, 0);
        set => SetNumber(HtmlAttribute.Min, value);
    }

    /// <summary>
    /// The upper end of the range, from the <c>max</c> attribute. The usual value is 1.
    /// </summary>
    public double Maximum
    {
        get => double.Max(GetNumber(HtmlAttribute.Max, 1), Minimum);
        set => SetNumber(HtmlAttribute.Max, value);
    }

    /// <summary>The value, from <see cref="Minimum" /> to <see cref="Maximum" />.</summary>
    public double Value
    {
        get => double.Clamp(GetNumber(HtmlAttribute.Value, 0), Minimum, Maximum);
        set => SetNumber(HtmlAttribute.Value, value);
    }

    /// <summary>
    /// The upper end of the low values. If the <c>low</c> attribute is missing, this is the
    /// minimum.
    /// </summary>
    public double Low
    {
        get => double.Clamp(GetNumber(HtmlAttribute.Low, Minimum), Minimum, Maximum);
        set => SetNumber(HtmlAttribute.Low, value);
    }

    /// <summary>
    /// The lower end of the high values. If the <c>high</c> attribute is missing, this is the
    /// maximum.
    /// </summary>
    public double High
    {
        get => double.Clamp(GetNumber(HtmlAttribute.High, Maximum), Low, Maximum);
        set => SetNumber(HtmlAttribute.High, value);
    }

    /// <summary>
    /// The best value. If the <c>optimum</c> attribute is missing, this is the middle of the range.
    /// </summary>
    public double Optimum
    {
        get => double.Clamp(GetNumber(HtmlAttribute.Optimum, Minimum + ((Maximum - Minimum) / 2)), Minimum, Maximum);
        set => SetNumber(HtmlAttribute.Optimum, value);
    }

    /// <summary>A live list of the labels.</summary>
    public NodeList Labels => GetLabels();
}
