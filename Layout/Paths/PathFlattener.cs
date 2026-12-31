using System;
using System.Collections.Generic;
using System.Numerics;

namespace HyperText.Layout.Paths;

// Replaces the curves of a path by short lines, for calculations with its area.
internal static class PathFlattener
{
    // The largest distance between a curve and its lines, in pixels. Nobody can see it.
    private const float Tolerance = 0.01f;

    private const int MaximumLineCount = 1000;

    // The points of each part. The last point is connected with the first one, because an area does
    // not have an open side.
    public static List<List<Vector2>> Flatten(CurvePath path)
    {
        var parts = new List<List<Vector2>>();
        var reader = new CurvePathReader(path, false);
        while (reader.MoveNext())
        {
            var segment = reader.Current;
            switch (segment.Command)
            {
                case CurveCommand.Move:
                    parts.Add([segment.End]);
                    break;
                case CurveCommand.Line:
                    parts[^1].Add(segment.End);
                    break;
                case CurveCommand.Quadratic:
                    const float QuadraticFactor = 0.25f;
                    Add(parts[^1], segment.ToQuadratic().Evaluate, FindLineCount(QuadraticFactor * FindBend(segment.Start, segment.Control1, segment.End)));
                    break;
                case CurveCommand.Conic:
                    const float ConicFactor = 0.5f;
                    Add(parts[^1], segment.ToConic().Evaluate, FindLineCount(ConicFactor * FindBend(segment.Start, segment.Control1, segment.End)));
                    break;
                case CurveCommand.Cubic:
                    const float CubicFactor = 0.75f;
                    var bend = float.Max(
                        FindBend(segment.Start, segment.Control1, segment.Control2),
                        FindBend(segment.Control1, segment.Control2, segment.End));
                    Add(parts[^1], segment.ToCubic().Evaluate, FindLineCount(CubicFactor * bend));
                    break;
                case CurveCommand.Close:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(path), segment.Command, "The command is not defined.");
            }
        }

        return parts;
    }

    // How far three points are from a straight line with equal distances
    private static float FindBend(Vector2 first, Vector2 second, Vector2 third)
    {
        return (first - (2 * second) + third).Length();
    }

    // The error of a line decreases with the square of the number of lines.
    private static int FindLineCount(float error)
    {
        return int.Clamp((int)float.Ceiling(float.Sqrt(error / Tolerance)), 1, MaximumLineCount);
    }

    private static void Add(List<Vector2> points, Func<float, Vector2> evaluate, int count)
    {
        for (var i = 1; i <= count; i++)
        {
            points.Add(evaluate((float)i / count));
        }
    }
}
