using HyperText.Layout.Geometry;

namespace HyperText.Layout.Ruby;

// The height of annotations and marks beyond the upper and the lower edge of their line, or else
// the free space at these edges
internal readonly struct AnnotationRoom
{
    public LayoutUnit OverflowAbove { get; }

    public LayoutUnit OverflowBelow { get; }

    public LayoutUnit SpaceAbove { get; }

    public LayoutUnit SpaceBelow { get; }

    // Both edges relate to the top of the line.
    public AnnotationRoom(LayoutUnit contentTop, LayoutUnit contentBottom, LayoutUnit lineHeight)
    {
        OverflowAbove = (-contentTop).ClampNegativeToZero();
        OverflowBelow = (contentBottom - lineHeight).ClampNegativeToZero();
        SpaceAbove = contentTop.ClampNegativeToZero();
        SpaceBelow = (lineHeight - contentBottom).ClampNegativeToZero();
    }

    // Some vertical lines have their upper edge at the end of the block.
    private AnnotationRoom(AnnotationRoom other)
    {
        OverflowAbove = other.OverflowBelow;
        OverflowBelow = other.OverflowAbove;
        SpaceAbove = other.SpaceBelow;
        SpaceBelow = other.SpaceAbove;
    }

    public AnnotationRoom Flip(bool isFlipped)
    {
        return isFlipped
            ? new AnnotationRoom(this)
            : this;
    }
}
