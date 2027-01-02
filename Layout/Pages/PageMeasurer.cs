using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Planes;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Pages;

// Finds the size of the whole page. Boxes can be larger than the box around them, and the user can
// scroll to all of them.
internal static class PageMeasurer
{
    // The user cannot scroll to anything on the left of the page or above it, as in all browsers.
    public static PhysicalSize Measure(BoxFragment page)
    {
        var bounds = MeasureContent(page, default);
        if (page.ContentBounds is { } content)
        {
            // The margin of the root element also belongs to the page.
            bounds = Unite(bounds, PaintRect.FromExactRect(content));
        }

        return new PhysicalSize(
            LayoutUnit.Ceiling(float.Max(0, bounds.Right)),
            LayoutUnit.Ceiling(float.Max(0, bounds.Bottom)));
    }

    // The area inside the borders and scroll bars of a box, together with everything in it that
    // the user can see or scroll to. The coordinates start at the corner of the box.
    public static PhysicalRect MeasureContentArea(BoxFragment box)
    {
        // Shared borders belong to the content of their table.
        var area = new PhysicalRect(default, box.Size);
        if (box.Table?.SharedBorders is null)
        {
            area = area.Shrink(box.Borders + box.ScrollbarRoom);
        }

        var style = box.Style;
        var isScrollContainer = style.IsScrollContainer;
        if (style.HidesOverflow && !isScrollContainer)
        {
            return area;
        }

        var content = MeasureContent(box, default);
        var result = content.IsEmpty
            ? area
            : area.UniteEvenIfEmpty(content.ToPhysicalRect());
        if (!isScrollContainer)
        {
            return result;
        }

        if (box.ContentBounds is { } bounds)
        {
            // The padding is also visible after the end of the content.
            result = result.UniteEvenIfEmpty(bounds.Expand(box.Padding));
        }

        // Nobody can scroll to anything before the start of the content.
        var direction = style.Direction;
        var sides = (box.Node as LayoutBox)?.ScrollableSides ?? LogicalSides.None;
        var limit = direction.ToLogical(area, box.Size);
        var rect = direction.ToLogical(result, box.Size);
        var inlineStart = rect.Offset.Inline;
        var inlineEnd = rect.InlineEnd;
        var blockStart = rect.Offset.Block;
        var blockEnd = rect.BlockEnd;
        if (sides.HasFlag(LogicalSides.InlineStart))
        {
            inlineEnd = LayoutUnit.Min(inlineEnd, limit.InlineEnd);
        }
        else
        {
            inlineStart = LayoutUnit.Max(inlineStart, limit.Offset.Inline);
        }

        if (sides.HasFlag(LogicalSides.BlockStart))
        {
            blockEnd = LayoutUnit.Min(blockEnd, limit.BlockEnd);
        }
        else
        {
            blockStart = LayoutUnit.Max(blockStart, limit.Offset.Block);
        }

        var offset = new LogicalOffset(inlineStart, blockStart);
        result = direction.ToPhysical(new LogicalRect(offset, new LogicalSize(inlineEnd - inlineStart, blockEnd - blockStart)), box.Size);
        foreach (var item in box.OriginalLines)
        {
            // In Chrome, the limits do not apply to lines, so a line with a negative "text-indent"
            // is reachable.
            if (item is { Kind: LineItemKind.Line, IsHidden: false } && !item.Rect.IsEmpty)
            {
                result = result.UniteEvenIfEmpty(item.Rect);
            }
        }

        // As in Chrome, nobody can scroll if all of the content together has a width or a height of
        // zero.
        return result.IsEmpty
            ? area
            : result;
    }

    // Everything that a box can draw to, with its shadows and the rules in its gaps. The
    // coordinates start at the corner of the box.
    public static PaintRect MeasureVisibleArea(BoxFragment box)
    {
        var rect = PaintRect.FromExactRect(new PhysicalRect(default, box.Size));
        var bounds = Unite(rect, MeasureVisibleContent(box, default));
        if (box.Node is LayoutReplaced image && !ClipMargin.EndsAtContent(box))
        {
            // The picture can be larger than its box.
            var visibleImage = PaintRect.FromExactRect(ImagePlaces.Find(image, box, new PhysicalRect(default, box.Size)));
            if (BoxClips.FindOverflowClip(box, default) is { } clip)
            {
                visibleImage = visibleImage.Intersect(clip.Rect);
            }

            bounds = Unite(bounds, visibleImage);
        }

        if (box.Gaps is { } gaps)
        {
            bounds = Unite(bounds, PaintRect.FromExactRect(GapRuleFinder.FindBounds(box, gaps)));
        }

        if (BorderPath.Find(box.Style, new PhysicalRect(default, box.Size)) is { } path)
        {
            rect = rect.Unite(path.FindBounds());
            bounds = Unite(bounds, rect);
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

    // The area of the content of a box that lacks layers, from the corner of the box. Only a layer
    // can have a transformation, so the area does not depend on the place of the box.
    public static PaintRect FindContentArea(BoxFragment box)
    {
        box.ContentArea ??= FindContentBounds(box, default);
        return box.ContentArea.Value;
    }

    // The parent is the box around this one. Its perspective can enlarge the area.
    private static PaintRect MeasureBox(BoxFragment parent, PhysicalOffset parentOffset, BoxFragment box, PhysicalOffset offset)
    {
        // The window does not scroll fixed boxes, but a fixed box in a transformed element belongs
        // to the content of that one. Collapsed rows are invisible, although their cells still have
        // a size.
        var isFixedInWindow = box.Style.Box.Position is CssValueKeyword.Fixed && parent.Node.Parent is null;
        if (box.IsHidden || isFixedInWindow)
        {
            return default;
        }

        var rect = new PhysicalRect(offset, box.Size);
        var bounds = PaintRect.FromExactRect(rect);
        var isIsolated = box.Node is LayoutBox layoutBox && layoutBox.Containment.HasFlag(Containment.Layout);
        if (!isIsolated)
        {
            // A box with a height of zero still counts with its width if anything is in it.
            var content = MeasureVisibleContent(box, offset);
            if (!content.IsEmpty)
            {
                bounds = new PaintRect(
                    float.Min(bounds.Left, content.Left),
                    float.Min(bounds.Top, content.Top),
                    float.Max(bounds.Right, content.Right),
                    float.Max(bounds.Bottom, content.Bottom));
            }
        }

        return StackingRules.HasTransform(box.Style)
            ? bounds.Transform(PlaneTransform.FindMatrix(parent, parentOffset, box, offset))
            : bounds;
    }

    // The part of the content of a box that the box does not cut off
    private static PaintRect MeasureVisibleContent(BoxFragment box, PhysicalOffset offset)
    {
        var style = box.Style;
        if (!style.HasClippedOverflow || box.Node is not LayoutBox { IsWindowScroller: false })
        {
            return MeasureContent(box, offset);
        }

        var rect = new PhysicalRect(offset, box.Size);
        if (!style.ClipsHorizontally || !style.ClipsVertically)
        {
            // The content is limited in one direction.
            var content = MeasureContent(box, offset);
            var limit = PaintRect.FromExactRect(rect);
            if (content.IsEmpty)
            {
                return content;
            }

            return style.ClipsHorizontally
                ? new PaintRect(limit.Left, content.Top, limit.Right, content.Bottom)
                : new PaintRect(content.Left, limit.Top, content.Right, limit.Bottom);
        }

        return ClipMargin.Find(box) is { } margin
            ? MeasureContent(box, offset).Intersect(PaintRect.FromExactRect(rect.Shrink(box.Borders).Expand(margin)))
            : default;
    }

    // The current scroll position does not matter for the size of the content.
    private static PaintRect MeasureContent(BoxFragment box, PhysicalOffset offset)
    {
        if (!box.LacksLayers)
        {
            return FindContentBounds(box, offset);
        }

        var area = FindContentArea(box);
        return area.IsEmpty
            ? area
            : area.Move(offset.Left.ToSingle(), offset.Top.ToSingle());
    }

    private static PaintRect FindContentBounds(BoxFragment box, PhysicalOffset offset)
    {
        var bounds = default(PaintRect);
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return bounds;
        }

        foreach (var child in box.OriginalChildren)
        {
            bounds = Unite(bounds, MeasureBox(box, offset, child.Fragment, offset + child.Offset));
        }

        var hasHangingSpaces = false;
        var line = default(PhysicalRect);
        foreach (var item in box.OriginalLines)
        {
            // As in Chrome, only the texts and boxes of an annotation count, and not its line.
            if (item.IsHidden || item.Kind is LineItemKind.Annotation)
            {
                continue;
            }

            if (item is { Kind: LineItemKind.Box, Box: { IsInlineBox: false } atomicBox })
            {
                bounds = Unite(bounds, MeasureBox(box, offset, atomicBox, offset + item.Rect.Offset));
                continue;
            }

            var rect = item.Rect;
            if (item.Kind is LineItemKind.Line)
            {
                hasHangingSpaces = item.HasHangingSpaces;
                line = rect;
            }
            else if (hasHangingSpaces)
            {
                rect = LimitToLine(rect, line, box.Style.Direction.IsHorizontal);
            }

            bounds = Unite(bounds, PaintRect.FromExactRect(rect.Move(offset)));
        }

        return bounds;
    }

    private static PhysicalRect LimitToLine(PhysicalRect rect, PhysicalRect line, bool isHorizontal)
    {
        var left = rect.Left;
        var right = rect.Right;
        var top = rect.Top;
        var bottom = rect.Bottom;
        if (isHorizontal)
        {
            left = LayoutUnit.Max(left, line.Left);
            right = LayoutUnit.Max(left, LayoutUnit.Min(right, line.Right));
        }
        else
        {
            top = LayoutUnit.Max(top, line.Top);
            bottom = LayoutUnit.Max(top, LayoutUnit.Min(bottom, line.Bottom));
        }

        return new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(right - left, bottom - top));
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
}
