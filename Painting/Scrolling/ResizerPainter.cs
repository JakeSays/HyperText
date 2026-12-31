// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Scrolling;

// Draws the two short lines in the corner of a box that the user can make larger, for example of a
// text area.
internal static class ResizerPainter
{
    private const float LineDistance = 2;
    private const float LineSize = 7;

    // The colors of the lines and of their shadows. The shadows make the lines visible on a dark
    // background.
    private static readonly PaintColor Dark = PaintColor.Black.WithAlpha(0.6f);
    private static readonly PaintColor Bright = PaintColor.White.WithAlpha(0.6f);

    // The rectangle is the corner. The scale is only that of the screen, and the zoom does not
    // count.
    public static void Draw(DisplayListBuilder list, PaintRect corner, float scale, bool isOnLeft)
    {
        const float SmallestPart = 4;
        var horizontalDistance = MathF.Max(1, MathF.Min(Round(LineDistance * scale), MathF.Floor(corner.Width / SmallestPart)));
        var verticalDistance = MathF.Max(1, MathF.Min(Round(LineDistance * scale), MathF.Floor(corner.Height / SmallestPart)));
        var distance = MathF.Min(horizontalDistance, verticalDistance);
        var size = MathF.Max(1, MathF.Min(
            Round(LineSize * scale),
            MathF.Min(corner.Width - horizontalDistance, corner.Height - verticalDistance)));
        var smallSize = MathF.Max(1, MathF.Floor(size / 2));

        // The lines go from the outer side of the corner to its middle.
        var outer = isOnLeft
            ? corner.Left + distance
            : corner.Right - distance;
        var inward = isOnLeft
            ? 1
            : -1;
        var lower = corner.Bottom - distance;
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
