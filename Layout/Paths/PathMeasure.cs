using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Paths;

// Finds places on a path from their distance to its start.
internal sealed class PathMeasure
{
    private readonly List<ContourMeasure> _contours;
    private readonly Vector2 _start;

    public float Length { get; }

    public PathMeasure(PaintPath path)
    {
        var curves = CurvePath.Create(path);
        _contours = ContourMeasurer.Measure(curves);
        _start = curves.IsEmpty
            ? default
            : curves.Points[0];
        foreach (var contour in _contours)
        {
            Length += contour.Length;
        }
    }

    // The place, and the direction of the path there in degrees. Outside of the path, the result is
    // its start.
    public Vector2 GetPoint(float distance, out float angle)
    {
        var start = 0f;
        foreach (var contour in _contours)
        {
            var end = start + contour.Length;
            if (distance <= end && contour.FindPoint(distance - start, out var direction) is { } point)
            {
                angle = float.RadiansToDegrees(MathF.Atan2(direction.Y, direction.X));
                return point;
            }

            start = end;
        }

        angle = 0;
        return _start;
    }
}
