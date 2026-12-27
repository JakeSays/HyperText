using System.Numerics;
using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Layers;

namespace Std.Html.Painting.Pages;

// Finds the size of the whole page. Boxes can be larger than the box around them, and the user can scroll to all of them.
internal static class PageMeasurer
{
    // The user cannot scroll to anything on the left of the page or above it, as in all browsers.
    public static PhysicalSize Measure(BoxFragment page)
    {
        var bounds = MeasureContent(page, default);
        return new PhysicalSize(
            LayoutUnit.Ceiling(float.Max(0, bounds.Right)),
            LayoutUnit.Ceiling(float.Max(0, bounds.Bottom)));
    }

    // Everything that a box can draw to, with its shadows and the rules in its gaps. The coordinates start at the corner of the box.
    public static PaintRect MeasureVisibleArea(BoxFragment box)
    {
        var rect = PaintRect.FromExactRect(new PhysicalRect(default, box.Size));
        var bounds = rect;
        if (!box.Style.HasClippedOverflow)
        {
            bounds = Unite(bounds, MeasureContent(box, default));
        }

        if (box.Gaps is { } gaps)
        {
            bounds = Unite(bounds, PaintRect.FromExactRect(GapRuleFinder.FindBounds(box, gaps)));
        }

        foreach (var shadow in Shadow.Create(box.Style.Effect.BoxShadow, box.Style))
        {
            if (!shadow.IsInset)
            {
                bounds = bounds.Unite(rect.Move(shadow.Offset.X, shadow.Offset.Y).Expand(shadow.Spread + shadow.Blur));
            }
        }

        return bounds;
    }

    private static PaintRect MeasureBox(BoxFragment box, PhysicalOffset offset)
    {
        // The window does not scroll these boxes.
        if (box.Style.Box.Position is CssValueKeyword.Fixed)
        {
            return default;
        }

        var rect = new PhysicalRect(offset, box.Size);
        var bounds = PaintRect.FromExactRect(rect);
        if (!box.Style.HasClippedOverflow || box.Node is not LayoutBox { IsWindowScroller: false })
        {
            bounds = Unite(bounds, MeasureContent(box, offset));
        }

        return StackingRules.HasTransform(box.Style)
            ? Transform(bounds, TransformFactory.Create(box.Style, rect))
            : bounds;
    }

    private static PaintRect MeasureContent(BoxFragment box, PhysicalOffset offset)
    {
        var bounds = default(PaintRect);
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return bounds;
        }

        foreach (var child in box.Children)
        {
            bounds = Unite(bounds, MeasureBox(child.Fragment, offset + child.Offset));
        }

        foreach (var item in box.Lines)
        {
            var itemBounds = item is { Kind: LineItemKind.Box, Box: { IsInlineBox: false } atomicBox }
                ? MeasureBox(atomicBox, offset + item.Rect.Offset)
                : PaintRect.FromExactRect(item.Rect.Move(offset));
            bounds = Unite(bounds, itemBounds);
        }

        return bounds;
    }

    // Empty boxes do not count.
    private static PaintRect Unite(PaintRect first, PaintRect second)
    {
        if (second.IsEmpty)
        {
            return first;
        }

        return first.IsEmpty
            ? second
            : first.Unite(second);
    }

    private static PaintRect Transform(PaintRect rect, Matrix4x4 matrix)
    {
        return rect.Transform(matrix);
    }
}
