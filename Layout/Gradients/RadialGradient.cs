using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Layout.Gradients;

// A gradient between two circles. With different scales for the width and the height, they become
// ellipses.
internal sealed class RadialGradient : Gradient
{
    public Vector2 StartCenter { get; }

    public float StartRadius { get; }

    public Vector2 EndCenter { get; }

    public float EndRadius { get; }

    // The width of the ellipse divided by its height
    public float AspectRatio { get; }

    public RadialGradient(
        Vector2 startCenter,
        float startRadius,
        Vector2 endCenter,
        float endRadius,
        float aspectRatio,
        ImmutableArray<GradientColor> colors,
        GradientSpread spread)
        : base(colors, spread)
    {
        StartCenter = startCenter;
        StartRadius = startRadius;
        EndCenter = endCenter;
        EndRadius = endRadius;
        AspectRatio = aspectRatio;
    }

    // The circles between both ones have a center and a radius that change evenly. The point is on
    // one or two of them, and the one closest to the end is on top.
    protected override float? FindPosition(Vector2 point)
    {
        // Both centers are the same if the scales differ.
        var circlePoint = new Vector2(point.X, EndCenter.Y + ((point.Y - EndCenter.Y) * AspectRatio));
        var centerDistance = EndCenter - StartCenter;
        var radiusDistance = EndRadius - StartRadius;
        if (centerDistance == Vector2.Zero && radiusDistance == 0)
        {
            return 1;
        }

        // The quadratic equation for the position of the circle
        double x = circlePoint.X - StartCenter.X;
        double y = circlePoint.Y - StartCenter.Y;
        var a = ((double)centerDistance.X * centerDistance.X) + ((double)centerDistance.Y * centerDistance.Y) - ((double)radiusDistance * radiusDistance);
        var b = (x * centerDistance.X) + (y * centerDistance.Y) + ((double)StartRadius * radiusDistance);
        var c = (x * x) + (y * y) - ((double)StartRadius * StartRadius);
        if (a == 0)
        {
            return b == 0
                ? null
                : FindIfVisible(c / (2 * b));
        }

        var discriminant = (b * b) - (a * c);
        if (discriminant < 0)
        {
            return null;
        }

        var root = double.Sqrt(discriminant);
        var first = (b + root) / a;
        var second = (b - root) / a;
        return FindIfVisible(double.Max(first, second)) ?? FindIfVisible(double.Min(first, second));
    }

    // A circle with a negative radius does not exist.
    private float? FindIfVisible(double position)
    {
        return StartRadius + (position * (EndRadius - StartRadius)) >= 0
            ? (float)position
            : null;
    }
}
