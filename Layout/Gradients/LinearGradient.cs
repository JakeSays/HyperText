using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Layout.Gradients;

internal sealed class LinearGradient : Gradient
{
    // The place of the first color
    public Vector2 Start { get; }

    public Vector2 End { get; }

    public LinearGradient(Vector2 start, Vector2 end, ImmutableArray<GradientColor> colors, GradientSpread spread)
        : base(colors, spread)
    {
        Start = start;
        End = end;
    }

    // If the line does not have a length, only the last color is visible.
    protected override float? FindPosition(Vector2 point)
    {
        var direction = End - Start;
        var squaredLength = direction.LengthSquared();
        return squaredLength > 0
            ? Vector2.Dot(point - Start, direction) / squaredLength
            : 1;
    }
}
