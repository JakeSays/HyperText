// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Text;

// Computes the places of upright glyphs in a vertical line. The line is drawn like a horizontal one
// and then turned to the right, so such glyphs are turned back.
internal static class UprightGlyphs
{
    // The tangent of 15 degrees. Chrome uses it for every negative angle.
    private const float Slant = 0.2679491924311227f;

    // The place of a glyph relative to the start of the line on its baseline, with the coordinates
    // of the screen. The middle of the glyphs is in the middle of the line.
    public static Vector2 FindPlace(FontMetrics metrics, float distance, GlyphOffset offset)
    {
        var middle = (metrics.Ascent - metrics.Descent).ToSingle() / 2;
        return new Vector2(middle + offset.X, distance + offset.Y);
    }

    // Converts a rectangle from the coordinates of the screen to those of the line.
    public static PaintRect TurnToLine(PaintRect rect)
    {
        return new PaintRect(rect.Top, -rect.Right, rect.Bottom, -rect.Left);
    }

    // The distance of a shadow, with the coordinates of the line. As in Chrome, the shadows of
    // turned glyphs turn together with them.
    public static Vector2 FindShadowOffset(GlyphPose pose, Vector2 offset)
    {
        return pose is GlyphPose.Upright or GlyphPose.UprightSlanted
            ? new Vector2(offset.Y, -offset.X)
            : offset;
    }

    // Slants upright glyphs so that their right side is higher. Everything at the given distance
    // from the left keeps its height.
    public static Matrix3x2 FindSlant(float left)
    {
        return new Matrix3x2(1, -Slant, 0, 1, 0, Slant * left);
    }

    // Moves combined characters to the middle of a square with the size of the font. The number is
    // the left edge of the box around them.
    public static Matrix3x2 FindCombinedTransform(ComputedStyle style, float left, FontProvider fonts)
    {
        var metrics = fonts.GetMetrics(style);
        var distance = ((metrics.Ascent + metrics.Descent).ToSingle() - fonts.GetDecorationMetrics(style).Size) / 2;
        var move = Matrix3x2.CreateTranslation(0, -distance);
        return fonts.HasNegativeSlant(style)
            ? FindSlant(left) * move
            : move;
    }

    // The change of the coordinates for glyphs in this pose, around the start of their line
    public static Matrix3x2 FindTransform(GlyphPose pose, Vector2 origin)
    {
        var turn = new Matrix3x2(0, -1, 1, 0, origin.X - origin.Y, origin.X + origin.Y);
        switch (pose)
        {
            case GlyphPose.Turned:
                return Matrix3x2.Identity;
            case GlyphPose.Upright:
                return turn;
            case GlyphPose.UprightSlanted:
                return FindSlant(origin.X) * turn;
            case GlyphPose.TurnedSlanted:
                return new Matrix3x2(1, 0, Slant, 1, -Slant * origin.Y, 0);
            default:
                throw new ArgumentOutOfRangeException(nameof(pose), pose, "The pose is not defined.");
        }
    }
}
