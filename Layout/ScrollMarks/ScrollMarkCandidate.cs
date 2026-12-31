using HyperText.Layout.Boxes;

namespace HyperText.Layout.ScrollMarks;

// Something in the content of a box that can be the visible part: the destination of a mark, or
// another box that scrolls to such destinations
internal sealed class ScrollMarkCandidate
{
    // The mark, or null for a box that scrolls
    public ScrollMark? Mark { get; }

    // The node whose place counts, or null if the target of a link is not displayed
    public LayoutNode? Node { get; }

    public int? ColumnIndex => Mark?.ColumnIndex;

    public ScrollMarkCandidate(ScrollMark mark)
    {
        Mark = mark;
        Node = mark.Destination;
    }

    public ScrollMarkCandidate(LayoutBox scroller)
    {
        Node = scroller;
    }
}
