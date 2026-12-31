namespace HyperText.Layout.Geometry;

// The part of an area in one direction. The end can be before the start if a box is too small for
// its edges.
internal readonly struct AxisRange
{
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; }

    public LayoutUnit Length => End - Start;

    public AxisRange(LayoutUnit start, LayoutUnit end)
    {
        Start = start;
        End = end;
    }

    public static AxisRange Create(PhysicalRect rect, bool isHorizontal)
    {
        return isHorizontal
            ? new AxisRange(rect.Left, rect.Right)
            : new AxisRange(rect.Top, rect.Bottom);
    }

    // The part between the edges of a box
    public AxisRange Shrink(PhysicalStrut edges, bool isHorizontal)
    {
        return isHorizontal
            ? new AxisRange(Start + edges.Left, End - edges.Right)
            : new AxisRange(Start + edges.Top, End - edges.Bottom);
    }

    public override string ToString()
    {
        return $"{Start} to {End}";
    }
}
