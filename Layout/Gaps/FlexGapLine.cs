using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Gaps;

// The gaps between the items in a line of a flexbox
internal sealed class FlexGapLine
{
    private readonly List<LayoutUnit> _centers = [];

    // The place of each gap in the whole line. On paper, some items of the line can end on an
    // earlier page.
    private readonly List<int> _indices = [];

    // The number of the line in the whole flexbox. On paper, other lines can be on other pages.
    public int Index { get; }

    // The place of the line in the flexbox
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; private set; }

    // The place of the first item in the line, or null for a column that does not have any item on
    // this page
    public LayoutUnit? FirstOffset { get; private set; }

    // The size of a gap, with the space that the alignment adds between two items
    public LayoutUnit GapSize { get; private set; }

    public int GapCount => _centers.Count;

    public FlexGapLine(LayoutUnit start, LayoutUnit end, int index)
    {
        Start = start;
        End = end;
        Index = index;
    }

    // Adds the next item with the size of the gap after it. As in Chromium, the size of the first
    // gap counts for the whole line.
    public void AddItem(LayoutUnit offset, LayoutUnit gapAfter, int itemIndex, bool hasGapBefore)
    {
        if (FirstOffset is null)
        {
            FirstOffset = offset;
            GapSize = gapAfter;
        }

        if (hasGapBefore)
        {
            _centers.Add(offset - (GapSize / 2));
            _indices.Add(itemIndex - 1);
        }
    }

    // Moves the end if the line continues on the next page.
    public void MoveEnd(LayoutUnit end)
    {
        End = end;
    }

    public LayoutUnit GetCenter(int gap)
    {
        return _centers[gap];
    }

    public int GetIndexInLine(int gap)
    {
        return _indices[gap];
    }
}
