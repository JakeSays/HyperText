using HyperText.Layout.Geometry;

namespace HyperText.Layout.Scrolling;

// Where a sticky box is at the current scroll position. A direction is null if nothing can scroll
// in it.
internal sealed class StickyState
{
    public StickyAxis? Horizontal { get; }

    public StickyAxis? Vertical { get; }

    // How far the box has moved from the place that the layout defines
    public PhysicalOffset Distance => new(Horizontal?.Distance ?? LayoutUnit.Zero, Vertical?.Distance ?? LayoutUnit.Zero);

    public StickyState(StickyAxis? horizontal, StickyAxis? vertical)
    {
        Horizontal = horizontal;
        Vertical = vertical;
    }
}
