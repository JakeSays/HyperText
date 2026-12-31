using HyperText.Layout.Geometry;

namespace HyperText.Layout.Absolute;

// The place of an absolute box in one of the two directions: its margins, and the distances of its
// borders from both sides of the area that it relates to
internal readonly struct AxisPlace
{
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; }

    public LayoutUnit MarginStart { get; }

    public LayoutUnit MarginEnd { get; }

    public AxisPlace(LayoutUnit start, LayoutUnit end, LayoutUnit marginStart, LayoutUnit marginEnd)
    {
        Start = start;
        End = end;
        MarginStart = marginStart;
        MarginEnd = marginEnd;
    }
}
