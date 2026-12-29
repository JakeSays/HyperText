using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Snapping;

namespace Std.Html.Painting.Scrolling;

// The new scroll position of a box
internal sealed class ScrollStep
{
    public LayoutBox Box { get; }

    public PhysicalOffset Position { get; }

    // The areas at which the content of the box stops then
    public SnapTargets Targets { get; }

    // Whether the content moves there smoothly.
    public bool IsSmooth => Box.Style.Scroll.ScrollBehavior is CssValueKeyword.Smooth;

    public ScrollStep(LayoutBox box, PhysicalOffset position, SnapTargets targets)
    {
        Box = box;
        Position = position;
        Targets = targets;
    }
}
