// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Scrolling;

// Draws a button with an arrow, at the end of a scroll bar or in a field for numbers.
internal static class ArrowButtonPainter
{
    // The sizes of the theme in CSS pixels
    private const float ArrowSize = 9;
    private const float PressedArrowSize = 7;
    private const float ButtonLength = 18;

    // The arrow is a triangle that consists of whole pixels. It points to the left or up if the
    // button goes back.
    public static void Draw(DisplayListBuilder list, PaintRect button, bool isHorizontal, bool isBack, bool isPressed, PaintColor background, PaintColor color)
    {
        list.Fill(button, background);
        var themeSize = isPressed
            ? PressedArrowSize
            : ArrowSize;
        var scale = MathF.Max(button.Width, button.Height) / ButtonLength;
        var size = MathF.Ceiling(themeSize * scale);
        size += (MathF.Min(button.Width, button.Height) - size) % 2;
        var width = MathF.Min(size, button.Width);
        var height = MathF.Min(size, button.Height);
        var distance = MathF.Round(scale, MidpointRounding.AwayFromZero);
        distance = isBack
            ? -distance
            : distance;
        var rect = PaintRect.FromSize(
            MathF.Floor(button.Left + ((button.Width - width) / 2)),
            MathF.Floor(button.Top + ((button.Height - height) / 2)),
            width,
            height);
        rect = isHorizontal
            ? rect.Move(distance, 0)
            : rect.Move(0, distance);
        list.DrawPath(CreateArrow(rect, isHorizontal, isBack), color, null, false);
    }

    private static PaintPath CreateArrow(PaintRect rect, bool isHorizontal, bool isBack)
    {
        // The triangle is a bit higher than a half of the square around it. At first, it points to
        // the right or up.
        var size = isHorizontal
            ? rect.Width
            : rect.Height;
        var length = MathF.Floor(size / 2) + 1;
        var baseDistance = MathF.Floor(length / 2);
        var center = rect.Center;
        if (isHorizontal)
        {
            var side = rect.Left + baseDistance;
            var tip = side + length;
            if (isBack)
            {
                side = (2 * center.X) - side;
                tip = (2 * center.X) - tip;
            }

            return PaintPath.CreateLines([new Vector2(side, rect.Top), new Vector2(side, rect.Bottom), new Vector2(tip, center.Y)], true);
        }

        var lowerSide = rect.Bottom - baseDistance + 1;
        var upperTip = lowerSide - length;
        if (!isBack)
        {
            lowerSide = (2 * center.Y) - lowerSide;
            upperTip = (2 * center.Y) - upperTip;
        }

        return PaintPath.CreateLines([new Vector2(rect.Left, lowerSide), new Vector2(rect.Right, lowerSide), new Vector2(center.X, upperTip)], true);
    }
}
