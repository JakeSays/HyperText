using HyperText.Layout.Geometry;
using HyperText.Layout.Snapping;

namespace HyperText.Layout.Scrolling;

// Where the user is in the content of a box that can scroll. All coordinates start at the corner of
// the box.
internal sealed class ScrollState
{
    // The part of the box that displays the content, inside of the border and beside the scroll
    // bars
    public PhysicalRect VisibleArea { get; }

    // The part of the visible area inside of the property "scroll-padding". Something that the user
    // looks for should appear there.
    public PhysicalRect PreferredArea { get; }

    // Everything that the user can scroll to, at its place before scrolling. It contains the
    // visible area.
    public PhysicalRect ContentArea { get; }

    // How far the content has moved to the left and up. The numbers are whole pixels of the screen.
    public PhysicalOffset Position { get; }

    // The limits of the position. The smallest one is negative if the content starts at the right
    // side or at the bottom.
    public PhysicalOffset Minimum { get; }

    public PhysicalOffset Maximum { get; }

    // The places at which the content stops, or null if it can stop everywhere
    public SnapContainer? Snaps { get; }

    public bool CanMoveHorizontally => Minimum.Left != Maximum.Left;

    public bool CanMoveVertically => Minimum.Top != Maximum.Top;

    public ScrollState(PhysicalRect visibleArea, PhysicalRect preferredArea, PhysicalRect contentArea, PhysicalOffset position)
    {
        VisibleArea = visibleArea;
        PreferredArea = preferredArea;
        ContentArea = contentArea;
        var width = FindDistance(contentArea.Size.Width, visibleArea.Size.Width);
        var height = FindDistance(contentArea.Size.Height, visibleArea.Size.Height);
        Minimum = new PhysicalOffset(
            LayoutUnit.FromPixels((contentArea.Left - visibleArea.Left).ToCeiling()),
            LayoutUnit.FromPixels((contentArea.Top - visibleArea.Top).ToCeiling()));
        Maximum = new PhysicalOffset(Minimum.Left + width, Minimum.Top + height);
        Position = Limit(position);
    }

    // The same box at another position
    public ScrollState(ScrollState other, PhysicalOffset position, SnapContainer? snaps)
    {
        VisibleArea = other.VisibleArea;
        PreferredArea = other.PreferredArea;
        ContentArea = other.ContentArea;
        Minimum = other.Minimum;
        Maximum = other.Maximum;
        Position = Limit(position);
        Snaps = snaps;
    }

    // The closest possible position
    public PhysicalOffset Limit(PhysicalOffset position)
    {
        return new PhysicalOffset(
            LayoutUnit.Max(Minimum.Left, LayoutUnit.Min(position.Left, Maximum.Left)),
            LayoutUnit.Max(Minimum.Top, LayoutUnit.Min(position.Top, Maximum.Top)));
    }

    // As in Chrome, less than half a pixel does not count.
    private static LayoutUnit FindDistance(LayoutUnit contentSize, LayoutUnit visibleSize)
    {
        return LayoutUnit.FromPixels(int.Max(contentSize.ToNearestInteger() - visibleSize.ToNearestInteger(), 0));
    }
}
