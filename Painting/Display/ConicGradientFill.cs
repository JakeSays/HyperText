using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Gradients;

namespace HyperText.Painting.Display;

// A gradient around a point.
internal sealed class ConicGradientFill : GradientFill
{
    public Vector2 Center { get; }

    // The direction of the first color in degrees. Zero is at the top.
    public float Rotation { get; }

    // The angles of the first and the last stop, from the rotation
    public float StartAngle { get; }

    public float EndAngle { get; }

    public ConicGradientFill(
        Vector2 center,
        float rotation,
        float startAngle,
        float endAngle,
        ImmutableArray<GradientStop> stops,
        GradientSpread spread)
        : base(stops, spread)
    {
        Center = center;
        Rotation = rotation;
        StartAngle = startAngle;
        EndAngle = endAngle;
    }

    public override GradientFill WithStops(ImmutableArray<GradientStop> stops)
    {
        return new ConicGradientFill(Center, Rotation, StartAngle, EndAngle, stops, Spread);
    }
}
