using System.Drawing;

namespace HyperText.Layout.Placements;

/// <summary>
/// A line or curve of a <see cref="ShapePath" />. It starts where the previous segment ends.
/// </summary>
public readonly struct PathSegment
{
    /// <summary>What the segment does.</summary>
    public PathSegmentKind Kind { get; }

    /// <summary>
    /// The first control point of a curve. For all other segments, it is the end point.
    /// </summary>
    public PointF FirstControl { get; }

    /// <summary>
    /// The second control point of a curve. For all other segments, it is the end point.
    /// </summary>
    public PointF SecondControl { get; }

    /// <summary>Where the segment ends.</summary>
    public PointF End { get; }

    internal PathSegment(PathSegmentKind kind, PointF end)
        : this(kind, end, end, end)
    {
    }

    internal PathSegment(PathSegmentKind kind, PointF firstControl, PointF secondControl, PointF end)
    {
        Kind = kind;
        FirstControl = firstControl;
        SecondControl = secondControl;
        End = end;
    }
}
