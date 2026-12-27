// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Geometry;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Layers;

// The areas to which boxes limit their content.
internal static class BoxClips
{
    // The inside of the border if the box cuts off its content, or null. A direction with "visible" does not have a limit.
    public static RoundedRect? FindOverflowClip(BoxFragment box, PhysicalOffset offset)
    {
        const float Infinity = 1e7f;
        if (box.Node is not LayoutBox { IsWindowScroller: false, IsTablePart: false } && box.Node is not LayoutTableCell)
        {
            return null;
        }

        var style = box.Style;
        if (!style.HasClippedOverflow)
        {
            return null;
        }

        var shape = BorderShapes.GetInnerBorder(style, new PhysicalRect(offset, box.Size), BoxSides.All);
        var rect = shape.Rect;
        var clipsX = style.Box.OverflowX is not CssValueKeyword.Visible;
        var clipsY = style.Box.OverflowY is not CssValueKeyword.Visible;
        return clipsX && clipsY
            ? shape
            : new RoundedRect(new PaintRect(
                clipsX ? rect.Left : -Infinity,
                clipsY ? rect.Top : -Infinity,
                clipsX ? rect.Right : Infinity,
                clipsY ? rect.Bottom : Infinity));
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

    private static LayoutUnit FindEdge(CssValue value, LayoutUnit size, LayoutUnit defaultEdge)
    {
        var length = StyleLength.Create(value);
        return length.IsAuto
            ? defaultEdge
            : length.ToLayoutUnit(size);
    }
}
