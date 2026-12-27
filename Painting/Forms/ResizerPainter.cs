// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Forms;

// Draws the two short lines in the corner of a box that the user can make larger, for example of a text area.
internal static class ResizerPainter
{
    private const float CornerSize = 15;
    private const float LineDistance = 2;
    private const float LineSize = 7;

    // The colors of the lines and of their shadows. The shadows make the lines visible on a dark background.
    private static readonly PaintColor Dark = PaintColor.Black.WithAlpha(0.6f);
    private static readonly PaintColor Bright = PaintColor.White.WithAlpha(0.6f);

    public static bool IsNecessary(BoxFragment box)
    {
        return box.Style.Rare.Resize is not CssValueKeyword.None
            && box.Node is LayoutBlock
            && !box.IsInlineBox
            && box.Style.IsScrollContainer;
    }

    // The rectangle is the box with its border. The scale is that of the screen, without the zoom.
    public static void Draw(DisplayListBuilder list, BoxFragment box, PaintRect rect, float scale)
    {
        const float SmallestPart = 4;
        var isOnLeft = box.Style.Direction is { IsHorizontal: true, IsRightToLeft: true };
        var cornerSize = Round(CornerSize * scale);
        var bottom = rect.Bottom - MathF.Floor(box.Borders.Bottom.ToSingle());
        var distance = MathF.Max(1, MathF.Min(Round(LineDistance * scale), MathF.Floor(cornerSize / SmallestPart)));
        var size = MathF.Max(1, MathF.Min(Round(LineSize * scale), cornerSize - distance));
        var smallSize = MathF.Max(1, MathF.Floor(size / 2));

        // The lines go from the outer side of the corner to its middle.
        var outer = isOnLeft
            ? rect.Left + MathF.Floor(box.Borders.Left.ToSingle()) + distance
            : rect.Right - MathF.Floor(box.Borders.Right.ToSingle()) - distance;
        var inward = isOnLeft
            ? 1
            : -1;
        var lower = bottom - distance;
        var width = MathF.Ceiling(scale);
        DrawLine(size, 0, Dark);
        DrawLine(smallSize, 0, Dark);
        DrawLine(size, width, Bright);
        DrawLine(smallSize, width, Bright);

        void DrawLine(float length, float shadow, PaintColor color)
        {
            var start = new Vector2(outer, lower - length + shadow);
            var end = new Vector2(outer + (inward * (length - shadow)), lower);
            list.DrawPath(PaintPath.CreateLines([start, end]), color, width, false);
        }
    }

    private static float Round(float value)
    {
        return MathF.Round(value, MidpointRounding.AwayFromZero);
    }
}
