using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;

namespace HyperText.Painting.Scrolling;

// A box that can scroll, with its place on the page. Transformed boxes count as if they were not.
internal sealed class ScrollContainer
{
    public BoxFragment Fragment { get; }

    public LayoutBox Box => (LayoutBox)Fragment.Node;

    public PhysicalOffset Offset { get; }

    public ScrollState State { get; }

    // The part of the page that displays the content
    public PhysicalRect VisibleArea => State.VisibleArea.Move(Offset);

    public ScrollContainer(BoxFragment fragment, PhysicalOffset offset, ScrollState state)
    {
        Fragment = fragment;
        Offset = offset;
        State = state;
    }

    // Whether the user can scroll in this direction. With "overflow: hidden", only a link to something in the box can do that, for example.
    public bool AllowsUser(bool isHorizontal)
    {
        var overflow = isHorizontal
            ? Box.Style.Box.OverflowX
            : Box.Style.Box.OverflowY;
        var canMove = isHorizontal
            ? State.CanMoveHorizontally
            : State.CanMoveVertically;
        return canMove && overflow is CssValueKeyword.Auto or CssValueKeyword.Scroll;
    }

    // Whether the boxes around this one stay in their places even if this one is at the end of its content.
    public bool KeepsOthers(bool isHorizontal)
    {
        var behavior = isHorizontal
            ? Box.Style.Scroll.OverscrollBehaviorX
            : Box.Style.Scroll.OverscrollBehaviorY;
        return behavior is not CssValueKeyword.Auto;
    }

    // The part of a movement that the user can do, starting at a position. Not every direction is possible.
    public PhysicalOffset LimitForUser(PhysicalOffset position, PhysicalOffset distance)
    {
        var target = State.Limit(position + distance);
        var left = AllowsUser(true)
            ? target.Left - position.Left
            : LayoutUnit.Zero;
        var top = AllowsUser(false)
            ? target.Top - position.Top
            : LayoutUnit.Zero;
        return new PhysicalOffset(left, top);
    }
}
