using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Creates the paths of Skia. The caller disposes them.
internal static class SkiaPaths
{
    // The weight of the middle point of a quarter of a circle
    private const float ArcWeight = 0.70710678f;

    public static SKPath Create(PaintPath source)
    {
        return Create(source, source.Commands.Length);
    }

    // The same for calculations with areas. Skia finds a wrong area if a path ends with a movement.
    private static SKPath CreateArea(PaintPath source)
    {
        var commandCount = source.Commands.Length;
        while (commandCount > 0 && source.Commands[commandCount - 1] is PathCommand.Move)
        {
            commandCount--;
        }

        return Create(source, commandCount);
    }

    private static SKPath Create(PaintPath source, int commandCount)
    {
        var path = new SKPath
        {
            FillType = source.IsEvenOdd
                ? SKPathFillType.EvenOdd
                : SKPathFillType.Winding,
        };
        var index = 0;
        foreach (var command in source.Commands.AsSpan(0, commandCount))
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
            using var path = CreateArea(source);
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

    // The area of a path outside of all others, or null if Skia cannot calculate it
    public static PaintPath? Subtract(PaintPath source, List<PaintPath> others)
    {
        using var result = CreateArea(source);
        foreach (var other in others)
        {
            using var path = CreateArea(other);
            if (!result.Op(path, SKPathOp.Difference, result))
            {
                return null;
            }
        }

        return ToPaintPath(result);
    }

    // The area that belongs to both paths, or the first one if Skia cannot calculate it
    public static PaintPath Intersect(PaintPath first, PaintPath second)
    {
        using var result = CreateArea(first);
        using var path = CreateArea(second);
        return result.Op(path, SKPathOp.Intersect, result)
            ? ToPaintPath(result)
            : first;
    }

    // The area of a path together with that of a line around it, or only the part inside of the line
    public static PaintPath Widen(PaintPath source, StrokeStyle stroke, bool isLarger)
    {
        using var result = CreateArea(source);
        using var line = CreateOutline(source, stroke);
        var operation = isLarger
            ? SKPathOp.Union
            : SKPathOp.Difference;
        return line is not null && result.Op(line, operation, result)
            ? ToPaintPath(result)
            : source;
    }

    // The area of a line along the path
    public static PaintPath FindStrokeArea(PaintPath source, StrokeStyle stroke)
    {
        using var line = CreateOutline(source, stroke);
        return line is null
            ? PaintPath.Empty
            : ToPaintPath(line);
    }

    private static PaintPath ToPaintPath(SKPath source)
    {
        const int MaximumPointCount = 4;
        const int QuadraticsPerConic = 4;
        const int QuadraticExponent = 2;
        var path = new PaintPathBuilder();
        var points = new SKPoint[MaximumPointCount];
        var quadratics = new SKPoint[1 + (2 * QuadraticsPerConic)];
        using var iterator = source.CreateRawIterator();
        while (iterator.Next(points) is var verb and not SKPathVerb.Done)
        {
            switch (verb)
            {
                case SKPathVerb.Move:
                    path.MoveTo(points[0].ToVector());
                    break;
                case SKPathVerb.Line:
                    path.LineTo(points[1].ToVector());
                    break;
                case SKPathVerb.Quad:
                    AddQuadratic(path, points[0].ToVector(), points[1].ToVector(), points[2].ToVector());
                    break;
                case SKPathVerb.Conic:
                    // Our own paths only have conics for quarters of an ellipse. This is a cut one with another weight.
                    var count = SKPath.ConvertConicToQuads(points[0], points[1], points[2], iterator.ConicWeight(), quadratics, QuadraticExponent);
                    for (var i = 0; i < count; i++)
                    {
                        AddQuadratic(path, quadratics[2 * i].ToVector(), quadratics[(2 * i) + 1].ToVector(), quadratics[(2 * i) + 2].ToVector());
                    }

                    break;
                case SKPathVerb.Cubic:
                    path.CurveTo(points[1].ToVector(), points[2].ToVector(), points[3].ToVector());
                    break;
                case SKPathVerb.Close:
                    path.Close();
                    break;
                case SKPathVerb.Done:
                default:
                    throw new InvalidOperationException($"The verb {verb} is not defined.");
            }
        }

        return path.Build().WithRule(source.FillType is SKPathFillType.EvenOdd);
    }

    private static void AddQuadratic(PaintPathBuilder path, Vector2 start, Vector2 control, Vector2 end)
    {
        const float ControlPart = 2f / 3;
        path.CurveTo(Vector2.Lerp(start, control, ControlPart), Vector2.Lerp(end, control, ControlPart), end);
    }

    // An element can have thousands of lines. Each step combines two areas of about the same size, because Skia copies both of them.
    private static SKRegion CreateRegion(ReadOnlySpan<PaintRect> rects)
    {
        if (rects.IsEmpty)
        {
            return new SKRegion();
        }

        if (rects.Length == 1)
        {
            return new SKRegion(new SKRectI((int)rects[0].Left, (int)rects[0].Top, (int)rects[0].Right, (int)rects[0].Bottom));
        }

        var middle = rects.Length / 2;
        var region = CreateRegion(rects[..middle]);
        using var other = CreateRegion(rects[middle..]);
        region.Op(other, SKRegionOperation.Union);
        return region;
    }

    // The points of each closed line around the area that the rectangles cover together. A line goes clockwise around the area, and in the
    // other direction around a hole. The rectangles are on whole pixels.
    public static List<List<Vector2>> FindBoundary(List<PaintRect> rects)
    {
        var contours = new List<List<Vector2>>();
        using var region = CreateRegion(CollectionsMarshal.AsSpan(rects));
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
                    contours.Add([points[0].ToVector()]);
                    break;
                case SKPathVerb.Line:
                    // The last line can go back to the start.
                    var point = points[1].ToVector();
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
