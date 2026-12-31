using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using HyperText.Dom.Svg;

namespace HyperText.Layout.Geometry;

// A shape of lines and curves.
internal sealed class PaintPath
{
    public static readonly PaintPath Empty = new([], [], false);

    public ImmutableArray<PathCommand> Commands { get; }

    // The points of all commands, one after the other
    public ImmutableArray<Vector2> Points { get; }

    // Whether an area inside of two parts of the path is outside of the shape.
    public bool IsEvenOdd { get; }

    // For a simple shape, the bounds define everything.
    public PathShape Shape { get; }

    public bool IsEmpty => Commands.IsEmpty;

    // Whether the path is a single straight line.
    public bool IsLine => Commands is [PathCommand.Move, PathCommand.Line];

    private PaintPath(ImmutableArray<PathCommand> commands, ImmutableArray<Vector2> points, bool isEvenOdd, PathShape shape = PathShape.Other)
    {
        Commands = commands;
        Points = points;
        IsEvenOdd = isEvenOdd;
        Shape = shape;
    }

    // Lines from one point to the next. The last point is only connected with the first one if the
    // path is closed.
    public static PaintPath CreateLines(ReadOnlySpan<Vector2> points, bool isClosed = false)
    {
        var commands = ImmutableArray.CreateBuilder<PathCommand>(points.Length + 1);
        foreach (var _ in points)
        {
            var command = commands.Count == 0
                ? PathCommand.Move
                : PathCommand.Line;
            commands.Add(command);
        }

        if (isClosed && commands.Count > 0)
        {
            commands.Add(PathCommand.Close);
        }

        return new PaintPath(commands.DrainToImmutable(), [.. points], false);
    }

    public static PaintPath CreateRectangle(PaintRect rect)
    {
        ImmutableArray<PathCommand> commands = [PathCommand.Move, PathCommand.Line, PathCommand.Line, PathCommand.Line, PathCommand.Close];
        return new PaintPath(commands, [rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft], false, PathShape.Rectangle);
    }

    // The path starts on the right and goes clockwise, which matters for dashes.
    public static PaintPath CreateEllipse(PaintRect rect)
    {
        var center = rect.Center;
        ImmutableArray<Vector2> points =
        [
            new(rect.Right, center.Y),
            rect.BottomRight,
            new(center.X, rect.Bottom),
            rect.BottomLeft,
            new(rect.Left, center.Y),
            rect.TopLeft,
            new(center.X, rect.Top),
            rect.TopRight,
            new(rect.Right, center.Y),
        ];
        ImmutableArray<PathCommand> commands = [PathCommand.Move, PathCommand.Arc, PathCommand.Arc, PathCommand.Arc, PathCommand.Arc, PathCommand.Close];
        return new PaintPath(commands, points, false, PathShape.Ellipse);
    }

    // The path starts at the left end of the upper edge.
    public static PaintPath CreateRounded(RoundedRect shape)
    {
        var rect = shape.Rect;
        if (!shape.IsRounded)
        {
            return CreateRectangle(rect);
        }

        var radii = shape.Radii;
        ImmutableArray<Vector2> points =
        [
            new(rect.Left + radii.TopLeft.X, rect.Top),
            new(rect.Right - radii.TopRight.X, rect.Top),
            rect.TopRight,
            new(rect.Right, rect.Top + radii.TopRight.Y),
            new(rect.Right, rect.Bottom - radii.BottomRight.Y),
            rect.BottomRight,
            new(rect.Right - radii.BottomRight.X, rect.Bottom),
            new(rect.Left + radii.BottomLeft.X, rect.Bottom),
            rect.BottomLeft,
            new(rect.Left, rect.Bottom - radii.BottomLeft.Y),
            new(rect.Left, rect.Top + radii.TopLeft.Y),
            rect.TopLeft,
            new(rect.Left + radii.TopLeft.X, rect.Top),
        ];
        ImmutableArray<PathCommand> commands =
        [
            PathCommand.Move,
            PathCommand.Line,
            PathCommand.Arc,
            PathCommand.Line,
            PathCommand.Arc,
            PathCommand.Line,
            PathCommand.Arc,
            PathCommand.Line,
            PathCommand.Arc,
            PathCommand.Close,
        ];
        return new PaintPath(commands, points, false);
    }

    // The points are those of all commands, one after the other.
    public static PaintPath Create(ImmutableArray<PathCommand> commands, ImmutableArray<Vector2> points)
    {
        return new PaintPath(commands, points, false);
    }

    // Reads the attribute "d" of an SVG path.
    public static PaintPath Parse(string text)
    {
        return Create(SvgPathNormalizer.Normalize(SvgPathSegment.ParseList(text)));
    }

    // The segments only consist of the commands "M", "L", "C" and "Z".
    public static PaintPath Create(ImmutableArray<SvgPathSegment> segments)
    {
        const int CoordinatesPerPoint = 2;
        var commands = ImmutableArray.CreateBuilder<PathCommand>(segments.Length);
        var points = ImmutableArray.CreateBuilder<Vector2>();
        foreach (var segment in segments)
        {
            commands.Add(segment.Command switch
            {
                'M' => PathCommand.Move,
                'L' => PathCommand.Line,
                'C' => PathCommand.Curve,
                'Z' => PathCommand.Close,
                _ => throw new ArgumentException($"The command '{segment.Command}' is not a normal one.", nameof(segments)),
            });
            for (var i = 0; i < segment.Values.Length; i += CoordinatesPerPoint)
            {
                points.Add(new Vector2((float)segment.Values[i], (float)segment.Values[i + 1]));
            }
        }

        return new PaintPath(commands.MoveToImmutable(), points.DrainToImmutable(), false);
    }

    // The same lines with another rule for areas that several parts of the path surround
    public PaintPath WithRule(bool isEvenOdd)
    {
        return isEvenOdd == IsEvenOdd
            ? this
            : new PaintPath(Commands, Points, isEvenOdd, Shape);
    }

    public PaintPath Transform(Matrix3x2 matrix)
    {
        return matrix.IsIdentity
            ? this
            : new PaintPath(Commands, [.. Points.Select(point => Vector2.Transform(point, matrix))], IsEvenOdd);
    }

    // A rectangle around all points. The curves can be a bit smaller.
    public PaintRect FindBounds()
    {
        if (Points.IsEmpty)
        {
            return default;
        }

        var minimum = Points[0];
        var maximum = Points[0];
        foreach (var point in Points)
        {
            minimum = Vector2.Min(minimum, point);
            maximum = Vector2.Max(maximum, point);
        }

        return new PaintRect(minimum.X, minimum.Y, maximum.X, maximum.Y);
    }

    // The smallest rectangle around the lines and curves
    public PaintRect FindTightBounds()
    {
        return PathBounds.Find(this);
    }
}
