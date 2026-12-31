using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The free space for one line.
internal readonly struct LineOpportunity
{
    public LayoutUnit Left { get; }

    public LayoutUnit Right { get; }

    // The free space for floating boxes, which can be outside of the block. Text never is.
    public LayoutUnit FloatLeft { get; }

    public LayoutUnit FloatRight { get; }

    public LayoutUnit BlockOffset { get; }

    // The height that the shapes of floating boxes have to leave free. It is zero until the line
    // has content.
    public LayoutUnit LineHeight { get; }

    public LayoutUnit AvailableSize => Right - Left;

    public LayoutUnit AvailableFloatSize => FloatRight - FloatLeft;

    public LineOpportunity(LayoutUnit size)
    {
        Right = size;
        FloatRight = size;
    }

    // The distance is that of the line from the start of the area.
    public LineOpportunity(
        FreeArea area,
        LayoutUnit blockLeft,
        LayoutUnit blockSize,
        bool isRightToLeft,
        LayoutUnit lineHeight = default,
        LayoutUnit distance = default)
    {
        FloatLeft = area.Rect.LineStart;
        FloatRight = area.Rect.LineEnd;
        BlockOffset = area.Rect.BlockStart + distance;
        LineHeight = lineHeight;
        var blockRight = blockLeft + blockSize;
        var left = area.Shapes?.FindLeft(area.Rect, blockLeft, BlockOffset, lineHeight) ?? FloatLeft;
        var right = area.Shapes?.FindRight(area.Rect, blockRight, BlockOffset, lineHeight) ?? FloatRight;
        if (isRightToLeft)
        {
            Left = LayoutUnit.Min(LayoutUnit.Max(left, blockLeft), right);
            Right = right;
        }
        else
        {
            Left = left;
            Right = LayoutUnit.Max(LayoutUnit.Min(right, blockRight), left);
        }
    }

    // Whether floating boxes leave the full width free.
    public bool IsUnlimited(LayoutUnit size)
    {
        return FloatLeft + size == FloatRight;
    }
}
