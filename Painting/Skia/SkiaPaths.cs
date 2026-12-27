using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using SkiaSharp;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Skia;

// Creates the paths of Skia. The caller disposes them.
internal static class SkiaPaths
{
    // The weight of the middle point of a quarter of a circle
    private const float ArcWeight = 0.70710678f;

    public static SKPath Create(PaintPath source)
    {
        var path = new SKPath
        {
            FillType = source.IsEvenOdd
                ? SKPathFillType.EvenOdd
                : SKPathFillType.Winding,
        };
        var index = 0;
        foreach (var command in source.Commands)
        {
            var count = PathCommands.GetPointCount(command);
            Add(path, command, source.Points.AsSpan(index, count));
            index += count;
        }

        return path;
    }

    // The area inside of any of the paths, or null if Skia cannot calculate it
    public static SKPath? Unite(ImmutableArray<PaintPath> paths)
    {
        if (paths.Length == 1)
        {
            return Create(paths[0]);
        }

        using var builder = new SKPath.OpBuilder();
        foreach (var source in paths)
        {
            using var path = Create(source);
            builder.Add(path, SKPathOp.Union);
        }

        var result = new SKPath();
        if (builder.Resolve(result))
        {
            return result;
        }

        result.Dispose();
        return null;
    }

    // The points of each closed line around the area that the rectangles cover together. A line goes clockwise around the area, and in the
    // other direction around a hole. The rectangles are on whole pixels.
    public static List<List<Vector2>> FindBoundary(List<PaintRect> rects)
    {
        var contours = new List<List<Vector2>>();
        using var region = new SKRegion();
        foreach (var rect in rects)
        {
            region.Op((int)rect.Left, (int)rect.Top, (int)rect.Right, (int)rect.Bottom, SKRegionOperation.Union);
        }

        using var path = region.GetBoundaryPath();
        if (path is null)
        {
            return contours;
        }

        const int MaximumPointCount = 4;
        using var iterator = path.CreateRawIterator();
        var points = new SKPoint[MaximumPointCount];
        while (iterator.Next(points) is var verb and not SKPathVerb.Done)
        {
            switch (verb)
            {
                case SKPathVerb.Move:
                    contours.Add([ToVector(points[0])]);
                    break;
                case SKPathVerb.Line:
                    // The last line can go back to the start.
                    var point = ToVector(points[1]);
                    if (point != contours[^1][0])
                    {
                        contours[^1].Add(point);
                    }

                    break;
                case SKPathVerb.Close:
                    break;
                case SKPathVerb.Quad:
                case SKPathVerb.Conic:
                case SKPathVerb.Cubic:
                case SKPathVerb.Done:
                default:
                    throw new InvalidOperationException("The edge of a region only consists of lines.");
            }
        }

        return contours;

        static Vector2 ToVector(SKPoint point)
        {
            return new Vector2(point.X, point.Y);
        }
    }

    public static float GetLength(PaintPath source)
    {
        using var path = Create(source);
        using var measure = new SKPathMeasure(path);
        var length = 0f;
        do
        {
            length += measure.Length;
        }
        while (measure.NextContour());

        return length;
    }

    // Whether the point is inside of the path.
    public static bool Contains(PaintPath source, Vector2 point)
    {
        using var path = Create(source);
        return path.Contains(point.X, point.Y);
    }

    // Whether the point is on a line along the path.
    public static bool StrokeContains(PaintPath source, StrokeStyle stroke, Vector2 point)
    {
        // The image can be much larger on the screen than its own coordinates.
        const float Precision = 16;
        using var outline = CreateOutline(source, stroke, Precision);
        return outline is not null && outline.Contains(point.X, point.Y);
    }

    // The smallest rectangle around a line along the path
    public static PaintRect FindStrokeBounds(PaintPath source, StrokeStyle stroke)
    {
        using var outline = CreateOutline(source, stroke);
        if (outline is null)
        {
            return default;
        }

        var bounds = outline.ComputeTightBounds();
        return new PaintRect(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
    }

    // The area of a line along the path. The precision is the size of a unit in pixels.
    private static SKPath? CreateOutline(PaintPath source, StrokeStyle stroke, float precision = 1)
    {
        using var path = Create(source);
        using var paint = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = stroke.Width,
            StrokeMiter = stroke.MiterLimit,
            StrokeCap = stroke.Cap.ToSkia(),
            StrokeJoin = stroke.Join.ToSkia(),
        };
        using var dashes = stroke.Dashes.IsEmpty
            ? null
            : SKPathEffect.CreateDash([.. stroke.Dashes], stroke.DashOffset);
        paint.PathEffect = dashes;
        return paint.GetFillPath(path, precision);
    }

    public static SKPath CreatePolygon(ReadOnlySpan<Vector2> points)
    {
        var path = new SKPath();
        path.MoveTo(points[0].ToSkia());
        foreach (var point in points[1..])
        {
            path.LineTo(point.ToSkia());
        }

        path.Close();
        return path;
    }

    private static void Add(SKPath path, PathCommand command, ReadOnlySpan<Vector2> points)
    {
        switch (command)
        {
            case PathCommand.Move:
                path.MoveTo(points[0].ToSkia());
                break;
            case PathCommand.Line:
                path.LineTo(points[0].ToSkia());
                break;
            case PathCommand.Curve:
                path.CubicTo(points[0].ToSkia(), points[1].ToSkia(), points[2].ToSkia());
                break;
            case PathCommand.Arc:
                path.ConicTo(points[0].ToSkia(), points[1].ToSkia(), ArcWeight);
                break;
            case PathCommand.Close:
                path.Close();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command), command, "The command is not defined.");
        }
    }
}
