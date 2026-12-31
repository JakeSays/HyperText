namespace HyperText.Dom.Svg;

public sealed partial class SvgStopElement
{
    private const string OffsetAttribute = "offset";

    /// <summary>
    /// The place in the gradient from the <c>offset</c> attribute, usually between 0 and 1. The
    /// attribute can also be a percentage. If this is missing or not valid, the value is 0.
    /// </summary>
    public double Offset
    {
        get => SvgValues.ParseProportion(GetText(OffsetAttribute)) ?? 0;
        set => SetNumber(OffsetAttribute, value);
    }
}
