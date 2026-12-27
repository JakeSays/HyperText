// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using Std.Html.Css;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Text;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Text;

namespace Std.Html.Painting.Svg;

// Some letters of an SVG text that stay together. All sizes are those of the font on the screen.
internal sealed class SvgTextFragment
{
    public SvgTextSpan Span { get; }

    public ShapedText Shape { get; }

    // Two code units of a pair count as a single character.
    public int CharacterCount { get; }

    // The width of the letters, or the height in vertical text
    public LayoutUnit InlineSize { get; }

    // The distance from the start of the line, before the attributes move the letters
    public LayoutUnit LineOffset { get; set; }

    // The number of the fragment in the order from the left to the right
    public int VisualIndex { get; set; }

    // The upper edge of the text above or below the main baseline
    public LayoutUnit BlockOffset { get; }

    public SvgBaseline Baseline { get; }

    // The final place of the letters, before the rotation
    public PaintRect Rect { get; set; }

    // The factor of the attribute "textLength" for the width of the letters
    public float LengthScale { get; set; } = 1;

    // The rotation in degrees
    public float Angle { get; set; }

    // The distance from the path that the text follows
    public float PathDistance { get; set; }

    public bool IsOnPath { get; set; }

    // Whether the letters are beyond the end of the path.
    public bool IsHidden { get; set; }

    public float Height => (Span.Metrics.Ascent + Span.Metrics.Descent).ToSingle();

    public bool IsHorizontal => Span.ScaledStyle.Direction.IsHorizontal;

    public SvgTextFragment(SvgTextSpan span, ShapedText shape, int characterCount, SvgBaseline lineBaseline)
    {
        Span = span;
        Shape = shape;
        CharacterCount = characterCount;
        InlineSize = shape.SnappedWidth;
        Baseline = SvgBaselines.FindUsed(span);
        var ownBaseline = SvgBaselines.FindDominant(span) is null
            ? lineBaseline
            : Baseline;
        BlockOffset = SvgBaselines.FindShift(span) - SvgBaselines.GetAscent(span.Metrics, ownBaseline);
    }

    // The rectangle around the letters in the coordinates of the image. It contains at least the box of the font.
    public PaintRect FindBounds()
    {
        var transform = FindRotation() * Matrix3x2.CreateScale(1 / Span.Scale);
        var glyphs = GlyphInk.FindBounds(Shape);
        if (glyphs.IsEmpty)
        {
            return Rect.Transform(transform);
        }

        var ink = glyphs.Move(0, Span.Metrics.Ascent.ToSingle());
        ink = new PaintRect(ink.Left * LengthScale, ink.Top, ink.Right * LengthScale, ink.Bottom);
        if (!IsHorizontal)
        {
            ink = IsUpward
                ? new PaintRect(ink.Top, Rect.Height - ink.Right, ink.Bottom, Rect.Height - ink.Left)
                : new PaintRect(Rect.Width - ink.Bottom, ink.Left, Rect.Width - ink.Top, ink.Right);
        }

        return ink.Move(Rect.Left, Rect.Top).Unite(Rect).Transform(transform);
    }

    // From the place of the letters without rotation to that on the screen, before the change of the size
    public Matrix3x2 FindPaintTransform()
    {
        if (LengthScale == 1)
        {
            return FindRotation();
        }

        // Only the size along the line changes, and the start stays where it is.
        var isTurnedOnPath = IsOnPath && Angle != 0;
        var center = isTurnedOnPath
            ? Vector2.Zero
            : Rect.TopLeft;
        var scale = IsHorizontal
            ? Matrix3x2.CreateScale(LengthScale, 1, center)
            : Matrix3x2.CreateScale(1, LengthScale, center);
        return isTurnedOnPath
            ? FindPathRotation(scale)
            : FindRotation() * scale;
    }

    private bool IsUpward => Span.ScaledStyle.Text.WritingMode is CssValueKeyword.SidewaysLr;

    // The part of this transformation that does not stretch the letters
    public Matrix3x2 FindRotation()
    {
        if (Angle == 0)
        {
            return Matrix3x2.Identity;
        }

        if (IsOnPath)
        {
            return FindPathRotation(Matrix3x2.Identity);
        }

        // The center is the start of the letters on the baseline.
        var center = new Vector2(Rect.Left, Rect.Top + Span.Metrics.Ascent.ToSingle());
        return Matrix3x2.CreateRotation(float.DegreesToRadians(Angle), center);
    }

    // On a path, the center is in the middle of the letters.
    private Matrix3x2 FindPathRotation(Matrix3x2 lengthScale)
    {
        var center = Rect.TopLeft;
        Vector2 distance;
        if (IsHorizontal)
        {
            center.Y += SvgBaselines.GetAscent(Span.Metrics, Baseline).ToSingle();
            distance = new Vector2(-Rect.Width / 2, PathDistance);
        }
        else if (IsUpward)
        {
            center.X += SvgBaselines.GetAscent(Span.Metrics, Baseline).ToSingle();
            center.Y = Rect.Bottom;
            distance = new Vector2(-PathDistance, Rect.Height / 2);
        }
        else
        {
            center.X += SvgBaselines.GetDescent(Span.Metrics, Baseline).ToSingle();
            distance = new Vector2(PathDistance, -Rect.Height / 2);
        }

        return Matrix3x2.CreateTranslation(-center)
            * lengthScale
            * Matrix3x2.CreateTranslation(distance)
            * Matrix3x2.CreateRotation(float.DegreesToRadians(Angle))
            * Matrix3x2.CreateTranslation(center);
    }
}
