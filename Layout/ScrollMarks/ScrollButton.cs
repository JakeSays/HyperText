using System;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Snapping;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Layout.ScrollMarks;

// A button that scrolls an element by one page in a direction
internal sealed class ScrollButton
{
    public StyleTarget Target { get; }

    // The box or inline element of the button
    public LayoutNode Node { get; }

    // The box that scrolls, or null if the element does not have a box that can do this. The button
    // is always disabled then.
    public LayoutBox? Owner { get; }

    // The way in this direction as the numbers -1, 0 and 1
    public PhysicalOffset Direction { get; }

    public ScrollButton(StyleTarget target, LayoutNode node, LayoutBox? owner, CssWritingDirection direction)
    {
        Target = target;
        Node = node;
        Owner = owner;
        var step = LayoutUnit.FromPixels(1);
        var side = ScrollControl.FindSide(target.PseudoElement!.Value, direction);
        Direction = side switch
        {
            CssLogicalSide.Top => new PhysicalOffset(LayoutUnit.Zero, -step),
            CssLogicalSide.Right => new PhysicalOffset(step, LayoutUnit.Zero),
            CssLogicalSide.Bottom => new PhysicalOffset(LayoutUnit.Zero, step),
            CssLogicalSide.Left => new PhysicalOffset(-step, LayoutUnit.Zero),
            _ => throw new InvalidOperationException($"The side {side} is not one of the screen."),
        };
    }

    // Whether a click would move the content in the direction of the button. A place at which the
    // content has to stop can also be on the other side.
    public bool CanScroll(ScrollState state)
    {
        var strategy = DirectionSnapStrategy.CreateForPage(state.Position, Direction, state.PreferredArea.Size);
        var usualPosition = state.Position + DirectionSnapStrategy.FindPageStep(Direction, state.PreferredArea.Size);
        var distance = state.Limit(state.Snaps?.Find(strategy).Position ?? usualPosition) - state.Position;
        return (distance.Left.ToDouble() * Direction.Left.ToDouble()) + (distance.Top.ToDouble() * Direction.Top.ToDouble()) > 0;
    }
}
