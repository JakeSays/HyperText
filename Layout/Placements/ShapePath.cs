using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Placements;

/// <summary>A shape of lines and curves, for example that of an SVG element.</summary>
public sealed class ShapePath
{
    /// <summary>
    /// The lines and curves in their order. A path can have several parts, and each one starts with
    /// <see cref="PathSegmentKind.Move" />.
    /// </summary>
    public ImmutableArray<PathSegment> Segments { get; }

    /// <summary>
    /// Whether the even-odd rule applies, for example because of <c>fill-rule: evenodd</c>. An area
    /// that an even number of parts surround is outside of the shape then. Otherwise, the nonzero
    /// rule applies.
    /// </summary>
    public bool IsEvenOdd { get; }

    private ShapePath(ImmutableArray<PathSegment> segments, bool isEvenOdd)
    {
        Segments = segments;
        IsEvenOdd = isEvenOdd;
    }

    internal static ShapePath Create(PaintPath path, PlacementUnits units)
    {
        // The distance of the control points of a curve that looks like a quarter of a circle
        const float CircleFactor = 0.5522847498f;
        var segments = ImmutableArray.CreateBuilder<PathSegment>(path.Commands.Length);
        var index = 0;
        var current = Vector2.Zero;
        var start = Vector2.Zero;
        foreach (var command in path.Commands)
        {
            var points = path.Points.AsSpan(index, PathCommands.GetPointCount(command));
            index += points.Length;
            switch (command)
            {
                case PathCommand.Move:
                    start = points[0];
                    current = start;
                    segments.Add(new PathSegment(PathSegmentKind.Move, units.ConvertPoint(current)));
                    break;
                case PathCommand.Line:
                    current = points[0];
                    segments.Add(new PathSegment(PathSegmentKind.Line, units.ConvertPoint(current)));
                    break;
                case PathCommand.Curve:
                    current = points[2];
                    segments.Add(CreateCurve(points[0], points[1], current));
                    break;
                case PathCommand.Arc:
                    var corner = points[0];
                    var end = points[1];
                    segments.Add(CreateCurve(Vector2.Lerp(current, corner, CircleFactor), Vector2.Lerp(end, corner, CircleFactor), end));
                    current = end;
                    break;
                case PathCommand.Close:
                    current = start;
                    segments.Add(new PathSegment(PathSegmentKind.Close, units.ConvertPoint(start)));
                    break;
                default:
                    throw new ArgumentException($"The command {command} is not defined.", nameof(path));
            }
        }

        return new ShapePath(segments.MoveToImmutable(), path.IsEvenOdd);

        PathSegment CreateCurve(Vector2 firstControl, Vector2 secondControl, Vector2 end)
        {
            return new PathSegment(PathSegmentKind.Curve, units.ConvertPoint(firstControl), units.ConvertPoint(secondControl), units.ConvertPoint(end));
        }
    }
}
