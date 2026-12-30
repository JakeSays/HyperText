// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Text;
using HyperText.Painting.Geometry;
using HyperText.Painting.Text;

namespace HyperText.Painting.Svg;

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

    // The length of the letters in the direction of the line, before "textLength" changes it
    public float DrawnLength => IsHorizontal
        ? Rect.Width / LengthScale
        : Rect.Height / LengthScale;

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

    // From the coordinates of a horizontal line, in which the painter draws all letters, to those of the image. The line starts at the origin.
    public Matrix3x2 FindLineTransform(out Vector2 origin)
    {
        const float QuarterTurn = MathF.PI / 2;
        var transform = FindPaintTransform() * Matrix3x2.CreateScale(1 / Span.Scale);
        if (IsHorizontal)
        {
            origin = Rect.TopLeft;
            return transform;
        }

        origin = Vector2.Zero;
        var rotation = IsUpward
            ? Matrix3x2.CreateRotation(-QuarterTurn) * Matrix3x2.CreateTranslation(Rect.BottomLeft)
            : Matrix3x2.CreateRotation(QuarterTurn) * Matrix3x2.CreateTranslation(Rect.TopRight);
        return rotation * transform;
    }

    // The area of some characters in the coordinates of such a line, or null if the fragment does not contain any of them. The text is that of the block. On request,
    // a range that only touches the fragment has an empty area.
    public PaintRect? FindArea(TextRange range, string text, bool allowsEmptyArea = false)
    {
        var start = Math.Max(range.Start, Shape.Start);
        var end = Math.Min(range.End, Shape.End);
        if (start > end || (start == end && !allowsEmptyArea) || IsHidden)
        {
            return null;
        }

        FindLineTransform(out var origin);
        var first = Shape.GetCaretPosition(start, text).ToSingle();
        var last = Shape.GetCaretPosition(end, text).ToSingle();
        return new PaintRect(origin.X + MathF.Min(first, last), origin.Y, origin.X + MathF.Max(first, last), origin.Y + Height);
    }

    // The character whose start is closest to a point in the image
    public int FindNearestCaret(Vector2 point, string text)
    {
        return Matrix3x2.Invert(FindLineTransform(out var origin), out var inverse)
            ? Shape.FindNearestCaret(Vector2.Transform(point, inverse).X - origin.X, text)
            : Shape.Start;
    }

    // From the place of the letters before the rotation to that on the screen. The size stays that of the font.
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
