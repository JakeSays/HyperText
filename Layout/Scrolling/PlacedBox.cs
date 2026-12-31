using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Scrolling;

// A box with its current place on the page, and with the boxes around it. Transforms do not count.
internal sealed class PlacedBox
{
    public BoxFragment Fragment { get; }

    public PhysicalOffset Place { get; }

    // The box around this one, or null for the page
    public PlacedBox? Outer { get; }

    // The closest boxes that move this content when the user scrolls, or null if there is none.
    // They can be this box.
    public PlacedBox? HorizontalScroller { get; }

    public PlacedBox? VerticalScroller { get; }

    // The visible part of the content. This only matters for a box that can scroll.
    public PhysicalRect VisibleArea { get; }

    // Everything that the user can scroll to, at its current place. This is null for the page.
    public PhysicalRect? ContentArea { get; }

    // A box on the page. The state is null if it cannot scroll.
    public PlacedBox(BoxFragment fragment, PhysicalOffset place, PlacedBox outer, ScrollState? state)
    {
        Fragment = fragment;
        Place = place;
        Outer = outer;
        HorizontalScroller = outer.HorizontalScroller;
        VerticalScroller = outer.VerticalScroller;
        if (state is null)
        {
            return;
        }

        VisibleArea = new PhysicalRect(default, fragment.Size).Shrink(fragment.Borders + FindScrollbarRoom(fragment)).Move(place);
        ContentArea = state.ContentArea.Move(place - state.Position);
        if (fragment.Style.CanScroll(true))
        {
            HorizontalScroller = this;
        }

        if (fragment.Style.CanScroll(false))
        {
            VerticalScroller = this;
        }
    }

    // The page itself, which the window can scroll
    public PlacedBox(BoxFragment page, PhysicalRect window)
    {
        Fragment = page;
        VisibleArea = window;
        HorizontalScroller = this;
        VerticalScroller = this;
    }

    // A box that lacks a window, for example in an SVG image
    public PlacedBox(BoxFragment root)
    {
        Fragment = root;
    }

    // As in Chrome, a sticky box can cover the room for a scroll bar that is not necessary.
    private static PhysicalStrut FindScrollbarRoom(BoxFragment fragment)
    {
        var room = fragment.ScrollbarRoom;
        var horizontalRoom = fragment.Scrollbars.HasFlag(Scrollbars.Horizontal)
            ? new PhysicalStrut(room.Top, LayoutUnit.Zero, room.Bottom, LayoutUnit.Zero)
            : default;
        var verticalRoom = fragment.Scrollbars.HasFlag(Scrollbars.Vertical)
            ? new PhysicalStrut(LayoutUnit.Zero, room.Right, LayoutUnit.Zero, room.Left)
            : default;
        return horizontalRoom + verticalRoom;
    }
}
