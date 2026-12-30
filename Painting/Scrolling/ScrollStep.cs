using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Snapping;

namespace HyperText.Painting.Scrolling;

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
