using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Gradients;

namespace HyperText.Painting.Display;

internal sealed class LinearGradientFill : GradientFill
{
    // The place of the first stop, from the corner of the area at the top left
    public Vector2 Start { get; }

    public Vector2 End { get; }

    public LinearGradientFill(Vector2 start, Vector2 end, ImmutableArray<GradientStop> stops, GradientSpread spread)
        : base(stops, spread)
    {
        Start = start;
        End = end;
    }

    public override GradientFill WithStops(ImmutableArray<GradientStop> stops)
    {
        return new LinearGradientFill(Start, End, stops, Spread);
    }
}
