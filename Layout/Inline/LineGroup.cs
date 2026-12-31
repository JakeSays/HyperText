using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Inline;

// Neighboring lines from an earlier layout that a block uses again as a whole.
internal sealed class LineGroup
{
    private readonly FinishedLines _lines;
    private readonly int _firstLine;
    private readonly int _itemDistance;

    public int Count { get; }

    // How far the characters have moved since the earlier layout
    public int TextDistance { get; }

    // The place of the first line in the earlier layout
    public LayoutUnit OldBlockOffset { get; }

    public LayoutUnit BlockSize { get; }

    // The baselines of the first and of the last line, from the top of the group
    public LayoutUnit FirstBaseline { get; }

    public LayoutUnit LastBaseline { get; }

    // Whether something in the earlier block depends on a scroll position, although not necessarily
    // in these lines.
    public bool DependsOnScrolling => _lines.DependsOnScrolling;

    // The line after the group, or null if the group contains the last line of the block
    public LineContinuation? Next { get; }

    // The lines with everything in them, as they were in the earlier layout
    public ImmutableArray<LineItem> Items => _lines.GetItems(_firstLine, Count);

    public LineGroup(FinishedLines lines, int firstLine, int count, int itemDistance, int textDistance)
    {
        _lines = lines;
        _firstLine = firstLine;
        _itemDistance = itemDistance;
        Count = count;
        TextDistance = textDistance;
        var first = lines.GetLine(firstLine);
        var last = lines.GetLine(firstLine + count - 1);
        OldBlockOffset = first.Rect.Top;
        BlockSize = last.Rect.Bottom - OldBlockOffset;
        FirstBaseline = first.Baseline;
        LastBaseline = last.Rect.Top + last.Baseline - OldBlockOffset;
        Next = firstLine + count < lines.Starts.Length
            ? lines.Starts[firstLine + count].Move(itemDistance, textDistance).CreateContinuation()
            : null;
    }

    // The common area of the lines in a block with the given width. It starts at the top of the
    // group.
    public LogicalRect FindArea(CssWritingDirection direction, LayoutUnit blockWidth)
    {
        var area = _lines.GetLine(_firstLine).Rect;
        for (var i = 1; i < Count; i++)
        {
            area = area.UniteEvenIfEmpty(_lines.GetLine(_firstLine + i).Rect);
        }

        // All lines are horizontal, so the height of the block does not matter.
        return direction.ToLogical(area.Move(new PhysicalOffset(LayoutUnit.Zero, -OldBlockOffset)), new PhysicalSize(blockWidth, LayoutUnit.Zero));
    }

    // Where a line of the group starts now
    public LineStart GetStart(int index)
    {
        return _lines.Starts[_firstLine + index].Move(_itemDistance, TextDistance);
    }
}
