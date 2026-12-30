// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Boxes;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;
using HyperText.Style.Values;

namespace HyperText.Painting.Layers;

// The areas to which boxes limit their content.
internal static class BoxClips
{
    // The inside of the border if the box cuts off its content, or null. A direction with "visible" does not have a limit. On paper, content
    // that cannot break hangs over the end of the page, so the clip is that of the whole box there.
    public static RoundedRect? FindOverflowClip(BoxFragment box, PhysicalOffset offset)
    {
        const float Infinity = 1e7f;
        if (box.Node is not LayoutBox { IsWindowScroller: false } or LayoutTableSection or LayoutTableRow)
        {
            return null;
        }

        var style = box.Style;
        if (!style.HasClippedOverflow)
        {
            return null;
        }

        // In a column, content of one part must not be visible above or below this part.
        var isPart = !BoxParts.IsWhole(box) && !box.Node.Tree.IsPrint;
        var boxRect = isPart
            ? new PhysicalRect(offset, box.Size)
            : BoxParts.FindWholeRect(box, offset);
        var sides = isPart
            ? BoxParts.FindSides(box)
            : BoxSides.All;
        var shape = box.Node is LayoutTableCell { HasSharedBorders: true }
            ? new RoundedRect(PaintRect.Snap(boxRect.Shrink(box.Borders)))
            : BorderShapes.GetInnerBorder(style, boxRect, sides);
        if (!box.ScrollbarRoom.IsZero)
        {
            shape = RemoveScrollbars(shape, PaintRect.Snap(boxRect.Shrink(box.Borders + box.ScrollbarRoom)));
        }

        var rect = shape.Rect;
        var clipsX = style.ClipsHorizontally;
        var clipsY = style.ClipsVertically;
        if (clipsX && clipsY && BorderPath.Find(style, boxRect) is { } path)
        {
            // The content ends at both edges: at the inside of the usual border, and at that with the other form.
            return new RoundedRect(rect, SkiaPaths.Intersect(path.Inner.CreatePath(), PaintPath.CreateRectangle(rect)));
        }

        if (clipsX && clipsY)
        {
            return ClipMargin.Find(box) is { } margin
                ? Expand(shape, boxRect.Shrink(box.Borders), margin, sides)
                : shape;
        }

        // The other direction does not have a limit.
        return clipsX
            ? new RoundedRect(new PaintRect(rect.Left, -Infinity, rect.Right, Infinity))
            : new RoundedRect(new PaintRect(-Infinity, rect.Top, Infinity, rect.Bottom));
    }

    // The area of the old property "clip", or null. It only works for absolute boxes, and also cuts off their borders.
    public static RoundedRect? FindClip(BoxFragment box, PhysicalOffset offset)
    {
        if (box.Style.Effect.Clip is not CssFunctionValue { Arguments: [var top, var right, var bottom, var left] } || !box.Node.IsAbsolute)
        {
            return null;
        }

        var size = box.Size;
        var leftEdge = FindEdge(left, size.Width, LayoutUnit.Zero);
        var topEdge = FindEdge(top, size.Height, LayoutUnit.Zero);
        var rightEdge = FindEdge(right, size.Width, size.Width);
        var bottomEdge = FindEdge(bottom, size.Height, size.Height);
        var clippedSize = new PhysicalSize((rightEdge - leftEdge).ClampNegativeToZero(), (bottomEdge - topEdge).ClampNegativeToZero());
        var rect = new PhysicalRect(new PhysicalOffset(leftEdge, topEdge), clippedSize).Move(offset);
        return new RoundedRect(PaintRect.Snap(rect));
    }

    // Limits the inside of a border to the part beside the scroll bars.
    private static RoundedRect RemoveScrollbars(RoundedRect shape, PaintRect rect)
    {
        return shape.IsRounded
            ? new RoundedRect(rect, SkiaPaths.Intersect(shape.CreatePath(), PaintPath.CreateRectangle(rect)))
            : new RoundedRect(rect);
    }

    // Enlarges the inside of a border by the property "overflow-clip-margin". The rectangle is the same area with its exact size.
    private static RoundedRect Expand(RoundedRect shape, PhysicalRect rect, PhysicalStrut margin, BoxSides sides)
    {
        var usedMargin = new PhysicalStrut(
            Keep(margin.Top, BoxSides.Top),
            Keep(margin.Right, BoxSides.Right),
            Keep(margin.Bottom, BoxSides.Bottom),
            Keep(margin.Left, BoxSides.Left));
        if (!shape.IsRounded)
        {
            return new RoundedRect(PaintRect.Snap(rect.Expand(usedMargin)));
        }

        return shape.ExpandForShadow(new EdgeWidths(
            usedMargin.Top.ToSingle(),
            usedMargin.Right.ToSingle(),
            usedMargin.Bottom.ToSingle(),
            usedMargin.Left.ToSingle()));

        LayoutUnit Keep(LayoutUnit width, BoxSides side)
        {
            return sides.HasFlag(side)
                ? width
                : LayoutUnit.Zero;
        }
    }

    private static LayoutUnit FindEdge(CssValue value, LayoutUnit size, LayoutUnit defaultEdge)
    {
        var length = StyleLength.Create(value);
        return length.IsAuto
            ? defaultEdge
            : length.ToLayoutUnit(size);
    }
}
