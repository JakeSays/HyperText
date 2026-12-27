using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Floats;

// The free space for one line.
internal readonly struct LineOpportunity
{
    public LayoutUnit Left { get; }

    public LayoutUnit Right { get; }

    // The free space for floating boxes, which can be outside of the block. Text never is.
    public LayoutUnit FloatLeft { get; }

    public LayoutUnit FloatRight { get; }

    public LayoutUnit BlockOffset { get; }

    public LayoutUnit AvailableSize => Right - Left;

    public LayoutUnit AvailableFloatSize => FloatRight - FloatLeft;

    public LineOpportunity(LayoutUnit size)
    {
        Right = size;
        FloatRight = size;
    }

    public LineOpportunity(FlowRect area, LayoutUnit blockLeft, LayoutUnit blockSize, bool isRightToLeft)
    {
        FloatLeft = area.LineStart;
        FloatRight = area.LineEnd;
        BlockOffset = area.BlockStart;
        if (isRightToLeft)
        {
            Left = LayoutUnit.Min(LayoutUnit.Max(FloatLeft, blockLeft), FloatRight);
            Right = FloatRight;
        }
        else
        {
            Left = FloatLeft;
            Right = LayoutUnit.Max(LayoutUnit.Min(FloatRight, blockLeft + blockSize), FloatLeft);
        }
    }

    // Whether floating boxes leave the full width free.
    public bool IsUnlimited(LayoutUnit size)
    {
        return FloatLeft + size == FloatRight;
    }
}
