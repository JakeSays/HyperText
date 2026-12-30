using System;
using System.Numerics;
using HyperText.Painting.Geometry;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Finds places on a path from their distance to its start.
internal sealed class PathMeasure : IDisposable
{
    private readonly SKPath _path;

    public float Length { get; }

    public PathMeasure(PaintPath path)
    {
        _path = SkiaPaths.Create(path);
        Length = SkiaPaths.GetLength(path);
    }

    public void Dispose()
    {
        _path.Dispose();
    }

    // The place, and the direction of the path there in degrees. Outside of the path, the result is its start.
    public Vector2 GetPoint(float distance, out float angle)
    {
        using var measure = new SKPathMeasure(_path);
        var start = 0f;
        do
        {
            var end = start + measure.Length;
            if (distance <= end && measure.GetPositionAndTangent(distance - start, out var position, out var tangent))
            {
                angle = float.RadiansToDegrees(MathF.Atan2(tangent.Y, tangent.X));
                return new Vector2(position.X, position.Y);
            }

            start = end;
        }
        while (measure.NextContour());

        angle = 0;
        var first = _path.PointCount > 0
            ? _path[0]
            : default;
        return new Vector2(first.X, first.Y);
    }
}
