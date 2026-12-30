using System;
using System.Numerics;
using HyperText.Painting.Geometry;

namespace HyperText.Painting.Display;

// Fills an area between several points.
internal sealed class PolygonStep : DrawingStep
{
    public Vector2[] Points { get; }

    public PaintColor Color { get; }

    public PolygonStep(Vector2[] points, PaintColor color)
        : base(FindBounds(points))
    {
        Points = points;
        Color = color;
    }

    private static PaintRect FindBounds(Vector2[] points)
    {
        var minimum = new Vector2(float.MaxValue);
        var maximum = new Vector2(float.MinValue);
        foreach (var point in points)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        return new PaintRect(MathF.Floor(minimum.X), MathF.Floor(minimum.Y), MathF.Ceiling(maximum.X), MathF.Ceiling(maximum.Y));
    }
}
