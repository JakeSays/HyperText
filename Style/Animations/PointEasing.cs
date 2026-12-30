using System.Collections.Immutable;

namespace HyperText.Style.Animations;

// Straight lines between points: "linear(0, 0.5 20%, 1)".
internal sealed class PointEasing : EasingFunction
{
    private const double FullPercentage = 100;

    private readonly ImmutableArray<double> _heights;

    // The percentages of the time in ascending order
    private readonly ImmutableArray<double> _places;

    public PointEasing(ImmutableArray<double> heights, ImmutableArray<double> places)
    {
        _heights = heights;
        _places = places;
    }

    // Outside of the points, the first or the last line continues.
    public override double Evaluate(double progress, bool isBefore = false)
    {
        var place = progress * FullPercentage;
        var end = 1;
        while (end < _places.Length - 1 && _places[end] <= place)
        {
            end++;
        }

        // The later one of two points with the same place counts, except before the first one.
        var start = end - 1;
        var length = _places[end] - _places[start];
        if (length == 0)
        {
            return place < _places[start]
                ? _heights[start]
                : _heights[end];
        }

        return double.Lerp(_heights[start], _heights[end], (place - _places[start]) / length);
    }
}
