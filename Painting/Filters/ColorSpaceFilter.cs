namespace HyperText.Painting.Filters;

// Converts colors between sRGB and values that are proportional to the light.
internal sealed class ColorSpaceFilter : PaintFilter
{
    public bool IsLinearResult { get; }

    public ColorSpaceFilter(PaintFilter? input, bool isLinearResult)
        : base([input], null)
    {
        IsLinearResult = isLinearResult;
    }
}
