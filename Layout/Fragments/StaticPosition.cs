using HyperText.Css.Properties;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragments;

// The place where an absolute box would be if it was not absolute. It counts if the style does not
// define a place.
internal readonly struct StaticPosition
{
    public LogicalOffset Offset { get; }

    public StaticEdge InlineEdge { get; }

    public StaticEdge BlockEdge { get; }

    // Whether the property "align-self" moves the box along the lines, as in a flexbox with a
    // column
    public bool IsAlignedInline { get; }

    public StaticPosition(
        LogicalOffset offset,
        StaticEdge inlineEdge = StaticEdge.Start,
        StaticEdge blockEdge = StaticEdge.Start,
        bool isAlignedInline = false)
    {
        Offset = offset;
        InlineEdge = inlineEdge;
        BlockEdge = blockEdge;
        IsAlignedInline = isAlignedInline;
    }

    public StaticPosition Move(LogicalOffset distance)
    {
        return new StaticPosition(Offset + distance, InlineEdge, BlockEdge, IsAlignedInline);
    }

    // The same place in a box with another direction. Both directions have the same outer size.
    public StaticPosition Convert(CssWritingDirection source, CssWritingDirection target, PhysicalSize outerSize)
    {
        if (source == target)
        {
            return this;
        }

        var offset = target.ToLogical(source.ToPhysical(Offset, outerSize, default), outerSize, default);
        var horizontalEdge = source.IsHorizontal
            ? Flip(InlineEdge, source.HasReversedLines)
            : Flip(BlockEdge, source.HasReversedBlocks);
        var verticalEdge = source.IsHorizontal
            ? Flip(BlockEdge, source.HasReversedBlocks)
            : Flip(InlineEdge, source.HasReversedLines);
        var inlineEdge = target.IsHorizontal
            ? horizontalEdge
            : verticalEdge;
        var blockEdge = target.IsHorizontal
            ? verticalEdge
            : horizontalEdge;
        return new StaticPosition(
            offset,
            Flip(inlineEdge, target.HasReversedLines),
            Flip(blockEdge, target.HasReversedBlocks),
            IsAlignedInline == source.IsParallelTo(target));
    }

    private static StaticEdge Flip(StaticEdge edge, bool isReversed)
    {
        return edge switch
        {
            StaticEdge.Start when isReversed => StaticEdge.End,
            StaticEdge.End when isReversed => StaticEdge.Start,
            _ => edge,
        };
    }
}
