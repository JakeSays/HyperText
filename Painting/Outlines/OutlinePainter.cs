// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Outlines;

// Draws the property "outline". It surrounds everything that belongs to an element, for example all lines of a link.
internal static class OutlinePainter
{
    public static bool IsVisible(ComputedStyle style)
    {
        var border = style.Border;
        return style.Text.Visibility is CssValueKeyword.Visible && border.OutlineStyle switch
        {
            CssValueKeyword.None or CssValueKeyword.Hidden => false,
            CssValueKeyword.Auto => true,
            _ => border.OutlineWidth >= 1,
        };
    }

    // The first rectangle is that of the box, or of the first line of an inline element.
    public static void Draw(DisplayListBuilder list, ComputedStyle style, List<PhysicalRect> rects)
    {
        Draw(list, style, rects, (int)style.Border.OutlineWidth, (int)style.Border.OutlineOffset);
    }

    // The same with another unit for the width and for the distance between the rectangles and the outline
    public static void Draw(DisplayListBuilder list, ComputedStyle style, List<PhysicalRect> rects, int width, int distance)
    {
        var isFocusRing = style.Border.OutlineStyle is CssValueKeyword.Auto;
        var snappedRects = rects.ConvertAll(PaintRect.Snap);
        if (isFocusRing)
        {
            snappedRects.RemoveAll(static rect => rect.IsEmpty);
        }

        if (snappedRects.Count == 0)
        {
            return;
        }

        if (isFocusRing)
        {
            FocusRingPainter.Draw(list, style, snappedRects, rects[0], distance);
            return;
        }

        if (BorderPath.Find(style, rects[0])?.DrawOutline(list, width, distance) is true)
        {
            return;
        }

        var firstRect = snappedRects[0];
        if (snappedRects.TrueForAll(rect => Contains(firstRect, rect)))
        {
            BorderPainter.DrawOutline(list, style, rects[0], width, RightAnglePath.LimitDistance(firstRect, distance));
            return;
        }

        new JoinedOutlinePainter(list, style, snappedRects, rects[0], width, distance).Draw();
    }

    private static bool Contains(PaintRect outer, PaintRect inner)
    {
        return inner.Left >= outer.Left && inner.Top >= outer.Top && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;
    }
}
