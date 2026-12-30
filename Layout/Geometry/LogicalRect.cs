namespace HyperText.Layout.Geometry;

// An area in the coordinates of lines and blocks.
internal struct LogicalRect
{
    public LogicalOffset Offset { get; set; }

    public LogicalSize Size { get; set; }

    public readonly LayoutUnit InlineEnd => Offset.Inline + Size.Inline;

    public readonly LayoutUnit BlockEnd => Offset.Block + Size.Block;

    public LogicalRect(LogicalOffset offset, LogicalSize size)
    {
        Offset = offset;
        Size = size;
    }

    // The smallest area with both, even if one of them is empty.
    public readonly LogicalRect Unite(LogicalRect other)
    {
        var inlineStart = LayoutUnit.Min(Offset.Inline, other.Offset.Inline);
        var blockStart = LayoutUnit.Min(Offset.Block, other.Offset.Block);
        var inlineEnd = LayoutUnit.Max(InlineEnd, other.InlineEnd);
        var blockEnd = LayoutUnit.Max(BlockEnd, other.BlockEnd);
        return new LogicalRect(
            new LogicalOffset(inlineStart, blockStart),
            new LogicalSize(inlineEnd - inlineStart, blockEnd - blockStart));
    }

    public override readonly string ToString()
    {
        return $"{Offset} {Size}";
    }
}
