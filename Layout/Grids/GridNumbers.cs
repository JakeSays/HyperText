using System;
using HyperText.Css.Values;

namespace HyperText.Layout.Grids;

// The whole numbers in the properties of a grid
internal static class GridNumbers
{
    private const double Half = 0.5;

    // The result of a calculation can have a fraction. A number that is too large for a grid
    // becomes the largest one.
    public static int Create(CssValue value)
    {
        var number = value switch
        {
            CssNumericValue numeric => numeric.Number,
            CssMathValue calculation => calculation.FindKnownNumber() ?? 1,
            _ => throw new ArgumentException($"The value '{value}' is not a number.", nameof(value)),
        };
        return (int)double.Clamp(double.Floor(number + Half), -GridSpan.MaximumTrackCount, GridSpan.MaximumTrackCount);
    }
}
