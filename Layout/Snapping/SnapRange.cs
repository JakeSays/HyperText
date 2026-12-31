using System;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Snapping;

// A part of one direction. Both ends belong to the range, so an empty one still contains its place.
internal readonly struct SnapRange
{
    public double Start { get; }

    public double End { get; }

    public double Length => End - Start;

    public double Center => (Start + End) / 2;

    public SnapRange(double start, double end)
    {
        Start = start;
        End = end;
    }

    // A large "scroll-padding" or a negative "scroll-margin" can make the rectangle smaller than
    // nothing. As in Chrome, only its start counts then.
    public static SnapRange Create(PhysicalRect rect, bool isHorizontal)
    {
        var start = isHorizontal
            ? rect.Left.ToDouble()
            : rect.Top.ToDouble();
        var length = isHorizontal
            ? rect.Size.Width.ToDouble()
            : rect.Size.Height.ToDouble();
        return new SnapRange(start, start + Math.Max(0, length));
    }

    public bool Contains(double place)
    {
        return place >= Start && place <= End;
    }

    public bool Contains(SnapRange other)
    {
        return other.Start >= Start && other.End <= End;
    }

    // Whether both have more in common than an end.
    public bool Overlaps(SnapRange other)
    {
        return Math.Max(Start, other.Start) < Math.Min(End, other.End) || Contains(other) || other.Contains(this);
    }

    // The common part, or null
    public SnapRange? Intersect(SnapRange other)
    {
        var start = Math.Max(Start, other.Start);
        var end = Math.Min(End, other.End);
        return start <= end
            ? new SnapRange(start, end)
            : null;
    }

    public SnapRange Unite(SnapRange other)
    {
        return new SnapRange(Math.Min(Start, other.Start), Math.Max(End, other.End));
    }

    // The closest place in the range
    public double Limit(double place)
    {
        return Math.Max(Start, Math.Min(place, End));
    }
}
