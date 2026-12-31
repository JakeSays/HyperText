using System;
using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Layout.Gradients;

// A gradient for an area with a certain size. All places start at the corner of the area at the top
// left.
internal abstract class Gradient
{
    // The colors in the order of their positions. Between two of them, each channel changes evenly,
    // and so does the opacity.
    public ImmutableArray<GradientColor> Colors { get; }

    public GradientSpread Spread { get; }

    protected Gradient(ImmutableArray<GradientColor> colors, GradientSpread spread)
    {
        Colors = colors;
        Spread = spread;
    }

    // The opacity at a point, from 0 to 1
    public float FindOpacity(Vector2 point)
    {
        if (FindPosition(point) is not { } position)
        {
            return 0;
        }

        // If the gradient does not repeat, a position outside of it stays as it is, because the
        // color can change exactly at its start or its end.
        var usedPosition = Spread switch
        {
            GradientSpread.Pad => position,
            GradientSpread.Repeat => position - MathF.Floor(position),
            GradientSpread.Reflect => MathF.Abs(position - (2 * MathF.Round(position / 2))),
            _ => throw new InvalidOperationException("The spread of the gradient is not defined."),
        };
        if (usedPosition < Colors[0].Position)
        {
            return Colors[0].Color.Alpha;
        }

        for (var i = 1; i < Colors.Length; i++)
        {
            var next = Colors[i];
            if (usedPosition < next.Position)
            {
                var previous = Colors[i - 1];
                return float.Lerp(previous.Color.Alpha, next.Color.Alpha, (usedPosition - previous.Position) / (next.Position - previous.Position));
            }
        }

        return Colors[^1].Color.Alpha;
    }

    // Where the color at a point is on the way from the first color to the last one, which are at 0
    // and 1. The result is null if the gradient does not have a color there.
    protected abstract float? FindPosition(Vector2 point);
}
