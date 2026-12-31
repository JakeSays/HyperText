using System;
using System.Collections.Immutable;
using System.Numerics;

namespace HyperText.Layout.Gradients;

// A gradient around a point.
internal sealed class ConicGradient : Gradient
{
    private const float FullCircle = 360;

    public Vector2 Center { get; }

    // The direction of the first color in degrees. Zero is at the top.
    public float Rotation { get; }

    // The angles of the first and the last color, from the rotation
    public float StartAngle { get; }

    public float EndAngle { get; }

    public ConicGradient(
        Vector2 center,
        float rotation,
        float startAngle,
        float endAngle,
        ImmutableArray<GradientColor> colors,
        GradientSpread spread)
        : base(colors, spread)
    {
        Center = center;
        Rotation = rotation;
        StartAngle = startAngle;
        EndAngle = endAngle;
    }

    protected override float? FindPosition(Vector2 point)
    {
        var direction = point - Center;
        var angle = float.RadiansToDegrees(MathF.Atan2(direction.X, -direction.Y)) - Rotation;
        angle -= MathF.Floor(angle / FullCircle) * FullCircle;
        return (angle - StartAngle) / (EndAngle - StartAngle);
    }
}
