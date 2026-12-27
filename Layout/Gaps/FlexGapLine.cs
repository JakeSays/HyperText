using System.Collections.Generic;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Gaps;

// The gaps between the items in a line of a flexbox
internal sealed class FlexGapLine
{
    private readonly List<LayoutUnit> _centers = [];

    // The place of the line in the flexbox
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; }

    // The place of the first item in the line
    public LayoutUnit FirstOffset { get; private set; }

    // The size of a gap, with the space that the alignment adds between two items
    public LayoutUnit GapSize { get; private set; }

    public int ItemCount { get; private set; }

    public int GapCount => _centers.Count;

    public FlexGapLine(LayoutUnit start, LayoutUnit end)
    {
        Start = start;
        End = end;
    }

    // Adds the next item with the gap after it. As in Chromium, the size of the first gap counts for the whole line.
    public void AddItem(LayoutUnit offset, LayoutUnit gapAfter)
    {
        if (ItemCount == 0)
        {
            FirstOffset = offset;
            GapSize = gapAfter;
        }
        else
        {
            _centers.Add(offset - (GapSize / 2));
        }

        ItemCount++;
    }

    public LayoutUnit GetCenter(int gap)
    {
        return _centers[gap];
    }
}
