using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Fragments;

// A part of the height of a page. A large page has thousands of blocks, and nearly all of them are
// far away from what the user sees.
internal readonly struct VerticalRange
{
    private readonly float _top;
    private readonly float _bottom;

    public VerticalRange(LayoutUnit top, LayoutUnit bottom)
    {
        _top = top.ToSingle();
        _bottom = bottom.ToSingle();
    }

    // Whether something in a box at this height can be in the range. The result is also true if the
    // box can contain layers, because these can be anywhere.
    public bool CanContain(BoxFragment box, LayoutUnit top)
    {
        // Nothing is visible outside a box that cuts off its content.
        var isCut = box.Style.ClipsVertically && !box.Style.HasTransform && box.Node is LayoutBox { IsWindowScroller: false };
        var contentTop = 0f;
        var contentBottom = box.Size.Height.ToSingle();
        if (!isCut)
        {
            if (!box.LacksLayers)
            {
                return true;
            }

            var content = PageMeasurer.FindContentArea(box);
            contentTop = float.Min(contentTop, content.Top);
            contentBottom = float.Max(contentBottom, content.Bottom);
        }

        // A number of the type "float" is not exact on a very high page.
        const float Tolerance = 1;
        var start = top.ToSingle() + contentTop - Tolerance;
        var end = top.ToSingle() + contentBottom + Tolerance;
        return start < _bottom && end > _top;
    }
}
