// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Text;

// Draws the lines below, above and through a text. The coordinates are those of the line of text, from its start at the top left.
internal sealed class DecorationPainter
{
    // The largest distance between a letter and the gap in the line
    private const float MaximumGapDistance = 13;

    private readonly DisplayListBuilder _list;
    private readonly ComputedStyle _style;
    private readonly PhysicalOffset _origin;
    private readonly float _width;
    private readonly ImmutableArray<Shadow> _shadows;
    private readonly ImmutableArray<GlyphBlock> _glyphs;

    // The place of the baseline, which the glyphs relate to
    private readonly Vector2 _textOrigin;
    private readonly float _baseline;

    // The distance of the block from the start of the page
    private readonly PhysicalOffset _blockOffset;

    // The colors of a text in an SVG image, or null for the color of the style
    private readonly List<SvgTextPaint>? _paints;

    // The color of all lines in a mask, or null for the colors of the style
    public PaintColor? MaskColor { get; set; }

    public DecorationPainter(
        DisplayListBuilder list,
        ComputedStyle style,
        PhysicalOffset origin,
        float width,
        PhysicalOffset blockOffset,
        ImmutableArray<Shadow> shadows,
        ImmutableArray<GlyphBlock> glyphs,
        Vector2 textOrigin,
        float ascent,
        List<SvgTextPaint>? paints = null)
    {
        _paints = paints;
        _list = list;
        _style = style;
        _origin = origin;
        _width = width;
        _blockOffset = blockOffset;
        _shadows = shadows;
        _glyphs = glyphs;
        _textOrigin = textOrigin;
        _baseline = origin.Top.ToSingle() + ascent;
    }

    // Finds the area of the lines below and above a text, from the top of the text. The width does not have a meaning.
    public static PaintRect? MeasureLines(ImmutableArray<TextDecoration> decorations, DecoratingBox box)
    {
        PaintRect? bounds = null;
        foreach (var decoration in decorations)
        {
            var thickness = FindThickness(decoration, box, 1);
            if (HasLowerLine(decoration, box))
            {
                var line = CreateLowerLine(decoration, thickness, 0);
                AddBounds(ref bounds, line, FindLowerOffset(decoration, box, thickness), thickness);
            }

            if (HasUpperLine(decoration, box))
            {
                var line = CreateUpperLine(decoration, thickness, 0);
                AddBounds(ref bounds, line, FindUpperOffset(decoration, box, thickness), thickness);
            }
        }

        return bounds;
    }

    private static void AddBounds(ref PaintRect? bounds, DecorationLine line, float top, float thickness)
    {
        var rect = FindBounds(line, PaintRect.FromSize(0, top, 1, thickness));
        bounds = bounds?.Unite(rect) ?? rect;
    }

    // Draws the lines that are behind the letters.
    public void DrawBehindText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        for (var i = 0; i < decorations.Length; i++)
        {
            var decoration = decorations[i];
            var box = boxes[i];
            var thickness = FindThickness(decoration, box);
            var insets = FindInsets(decoration, box, thickness);
            var waveShift = FindWaveShift(box) + insets.Left;
            if (HasLowerLine(decoration, box))
            {
                var distance = _blockOffset.Top + box.Offset.Top - _origin.Top;
                var top = FindLowerOffset(decoration, box, thickness) + distance.ToSingle();
                DrawLine(CreateLowerLine(decoration, thickness, waveShift), decoration, top, thickness, insets, true);
            }

            if (HasUpperLine(decoration, box))
            {
                var line = CreateUpperLine(decoration, thickness, waveShift);
                DrawLine(line, decoration, FindUpperOffset(decoration, box, thickness), thickness, insets, true);
            }
        }
    }

    // In some vertical lines, the line that is usually below the text is on its other side.
    private static bool HasLowerLine(TextDecoration decoration, DecoratingBox box)
    {
        return box.UnderlinePosition is UnderlinePosition.Over
            ? decoration.Lines.HasFlag(StyleTextLines.Overline)
            : decoration.Lines.HasFlag(StyleTextLines.Underline);
    }

    private static bool HasUpperLine(TextDecoration decoration, DecoratingBox box)
    {
        return box.UnderlinePosition is UnderlinePosition.Over
            ? decoration.Lines.HasFlag(StyleTextLines.Underline)
            : decoration.Lines.HasFlag(StyleTextLines.Overline);
    }

    private static DecorationLine CreateLowerLine(TextDecoration decoration, float thickness, float waveShift)
    {
        return new DecorationLine(decoration.LineStyle, thickness + 1, thickness + 1, waveShift);
    }

    private static DecorationLine CreateUpperLine(TextDecoration decoration, float thickness, float waveShift)
    {
        return new DecorationLine(decoration.LineStyle, -thickness - 1, -thickness - 1, waveShift);
    }

    // Draws the lines that go through the letters.
    public void DrawThroughText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        for (var i = 0; i < decorations.Length; i++)
        {
            var decoration = decorations[i];
            if (!decoration.Lines.HasFlag(StyleTextLines.LineThrough))
            {
                continue;
            }

            // A thicker line grows in both directions.
            var thickness = FindThickness(decoration, boxes[i]);
            var insets = FindInsets(decoration, boxes[i], thickness);
            var top = (2 * boxes[i].Font.Ascent / 3) - (thickness / 2);
            var line = new DecorationLine(decoration.LineStyle, MathF.Floor(thickness + 1), 0, FindWaveShift(boxes[i]) + insets.Left);
            DrawLine(line, decoration, top, thickness, insets, false);
        }
    }

    // How much shorter the line is than the current text, from the property "text-decoration-inset". Only the left and the right side matter.
    private EdgeWidths FindInsets(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        float start;
        float end;
        if (decoration.StartInset.IsAuto)
        {
            // Each text has ends of its own.
            start = TextDecoration.FindAutomaticInset(thickness);
            end = start;
        }
        else if (decoration.HasInsetInSeries)
        {
            var totalWidth = decoration.IsCloned
                ? _width
                : box.Part.Before + _width + box.Part.After;
            start = LimitInset(decoration.StartInset.ToSingle(totalWidth), box.Part.Before);
            end = LimitInset(decoration.EndInset.ToSingle(totalWidth), box.Part.After);
        }
        else
        {
            return default;
        }

        return _style.Text.Direction is CssValueKeyword.Rtl
            ? new EdgeWidths(0, start, 0, end)
            : new EdgeWidths(0, end, 0, start);
    }

    // The part of the inset that remains for the current text. Only the first text can have a longer line.
    private static float LimitInset(float inset, float previousWidth)
    {
        if (inset > 0)
        {
            return float.Max(inset - previousWidth, 0);
        }

        return previousWidth == 0
            ? inset
            : 0;
    }

    // A wave continues where the previous text of the same element ends.
    private float FindWaveShift(DecoratingBox box)
    {
        return (_origin.Left - _blockOffset.Left - box.Offset.Left).ToSingle();
    }

    private float FindThickness(TextDecoration decoration, DecoratingBox box)
    {
        // An SVG image can be larger on the screen, so thin lines are possible there.
        var minimum = _paints is null
            ? 1
            : 0;
        return FindThickness(decoration, box, minimum);
    }

    private static float FindThickness(TextDecoration decoration, DecoratingBox box, float minimum)
    {
        const float UsualPart = 10;
        var usualThickness = box.FontSize / UsualPart;
        var thickness = decoration.Thickness switch
        {
            { IsAuto: true } => usualThickness,
            { IsKeyword: true } => box.Font.UnderlineThickness ?? usualThickness,
            _ => MathF.Round(decoration.Thickness.ToSingle(box.FontSize), MidpointRounding.AwayFromZero),
        };
        return MathF.Max(minimum, thickness);
    }

    // The distance of the line below the text from the top of the text
    private static float FindLowerOffset(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        var offset = decoration.UnderlineOffset.IsAuto
            ? 0
            : decoration.UnderlineOffset.ToSingle(box.FontSize);
        switch (box.UnderlinePosition)
        {
            case UnderlinePosition.Under:
                return (FindEmBottom(box) + LayoutUnit.Round(offset)).ToFloor() + 1;
            case UnderlinePosition.Over:
                // This is the line that is usually above the text. It does not have a distance of its own.
                return FindEmBottom(box).ToFloor() + 1;
            case UnderlinePosition.Font when box.Font.UnderlinePosition is { } position && position != 0:
                return MathF.Round(box.Font.Ascent + position + offset, MidpointRounding.AwayFromZero);
            case UnderlinePosition.Font:
            case UnderlinePosition.Baseline:
                // A line at the usual place needs a gap below the letters.
                var gap = decoration.UnderlineOffset.IsAuto
                    ? Math.Max(1, (int)MathF.Ceiling(thickness / 2))
                    : 0;
                return box.Font.Metrics.Ascent.ToInteger() + gap + (int)MathF.Round(offset, MidpointRounding.AwayFromZero);
            default:
                throw new ArgumentOutOfRangeException(nameof(box), box.UnderlinePosition, "The position of the line is not defined.");
        }
    }

    // The distance of the line above the text from the top of the text. It is negative.
    private static float FindUpperOffset(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        var lineTop = -MathF.Floor(thickness);
        if (box.UnderlinePosition is not UnderlinePosition.Over)
        {
            // Chrome rounds the middle of a vertical line here.
            var isOddHeight = int.IsOddInteger(box.Font.Metrics.Ascent.ToInteger() + box.Font.Metrics.Descent.ToInteger());
            return box.HasCentralBaseline && isOddHeight
                ? lineTop - 1
                : lineTop;
        }

        var offset = decoration.UnderlineOffset.IsAuto
            ? 0
            : decoration.UnderlineOffset.ToSingle(box.FontSize);
        var emBottom = FindEmBottom(box);
        var emTop = emBottom - LayoutUnit.Round(box.Font.Size);
        return (emTop - LayoutUnit.Round(offset)).ToFloor() - 1 + lineTop;
    }

    // The lower edge of a box with the size of the font, from the top of the text
    private static LayoutUnit FindEmBottom(DecoratingBox box)
    {
        var metrics = box.Font.Metrics;
        return box.HasCentralBaseline
            ? LayoutUnit.Round((metrics.Ascent + metrics.Descent).ToSingle() / 2) + (LayoutUnit.Round(box.Font.Size) / 2)
            : metrics.Ascent + metrics.GetSquareMetrics(false).Descent;
    }

    private void DrawLine(DecorationLine line, TextDecoration decoration, float top, float thickness, EdgeWidths insets, bool leavesGaps)
    {
        var rect = PaintRect.FromSize(
            _origin.Left.ToSingle() + insets.Left,
            _origin.Top.ToSingle() + top,
            _width - insets.Left - insets.Right,
            thickness);
        if (rect.Width <= 0)
        {
            return;
        }

        var hasGaps = leavesGaps && _style.Text.TextDecorationSkipInk is not CssValueKeyword.None;
        if (hasGaps)
        {
            _list.Save();
            ClipLetters(FindBounds(line, rect), thickness);
        }

        foreach (var shadow in _shadows)
        {
            DrawLine(line, rect.Move(shadow.Offset.X, shadow.Offset.Y), shadow.Color);
        }

        if (_paints is null)
        {
            DrawLine(line, rect, MaskColor ?? PaintColor.Create(decoration.Color));
        }
        else
        {
            foreach (var paint in _paints)
            {
                DrawLine(line, rect, paint);
            }
        }

        if (hasGaps)
        {
            _list.Restore();
        }
    }

    // Lines in SVG images do not have to be on whole pixels. Dots, dashes and waves only have a single color here.
    private void DrawLine(DecorationLine line, PaintRect rect, SvgTextPaint paint)
    {
        switch (line.Style)
        {
            case CssValueKeyword.Solid:
                DrawRectangle(rect, paint);
                break;
            case CssValueKeyword.Double:
                DrawRectangle(rect, paint);
                DrawRectangle(rect.Move(0, line.DoubleOffset), paint);
                break;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
            case CssValueKeyword.Wavy:
                if (paint is { Stroke: null, Fill.Fill: SolidFill solid })
                {
                    DrawLine(line, rect, solid.Color);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(line), line.Style, "The style of the line is not defined.");
        }
    }

    private void DrawRectangle(PaintRect rect, SvgTextPaint paint)
    {
        _list.Add(new PathStep(PaintPath.CreateRectangle(rect), paint.Fill.Fill, paint.Fill.Opacity, paint.Stroke, true));
    }

    private void DrawLine(DecorationLine line, PaintRect rect, PaintColor color)
    {
        switch (line.Style)
        {
            case CssValueKeyword.Solid:
                _list.Fill(Snap(rect), color);
                break;
            case CssValueKeyword.Double:
                _list.Fill(Snap(rect), color);
                _list.Fill(Snap(rect.Move(0, line.DoubleOffset)), color);
                break;
            case CssValueKeyword.Dotted:
                DrawDashes(rect, true, color);
                break;
            case CssValueKeyword.Dashed:
                DrawDashes(rect, false, color);
                break;
            case CssValueKeyword.Wavy:
                if (!color.IsTransparent)
                {
                    _list.Add(CreateWave(line, rect, color));
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(line), line.Style, "The style of the line is not defined.");
        }
    }

    private void DrawDashes(PaintRect line, bool isDotted, PaintColor color)
    {
        var width = (int)MathF.Round(line.Height, MidpointRounding.AwayFromZero);
        var middle = MathF.Floor(line.Top + MathF.Max(line.Height / 2, 0.5f));
        if (width % 2 != 0)
        {
            middle += 0.5f;
        }

        var left = MathF.Truncate(line.Left);
        var right = MathF.Truncate(line.Right);
        var dashes = DashPattern.Create(width, isDotted, (int)(right - left), false);
        var inset = DashPattern.HasRoundDots(width, isDotted)
            ? width / 2f
            : 0;
        _list.DrawLine(new Vector2(left + inset, middle), new Vector2(right - inset, middle), line.Height, dashes, color);
    }

    // The numbers let the highest and the lowest points of the wave be in the middle of a pixel, where they look best.
    private static WaveStep CreateWave(DecorationLine line, PaintRect lineRect, PaintColor color)
    {
        var thickness = MathF.Max(1, lineRect.Height);
        var waveLength = 1 + (2 * MathF.Round((2 * thickness) + 0.5f, MidpointRounding.AwayFromZero));
        var controlDistance = 0.5f + MathF.Round((3 * thickness) + 0.5f, MidpointRounding.AwayFromZero);

        // The curve only covers a part of the distance to its control points. The area around it has a whole number of pixels.
        const float CurvePart = 0.288675f;
        const float HalfPixel = 0.5f;
        var extent = (controlDistance * CurvePart) + (lineRect.Height / 2);
        var baseline = lineRect.Top + line.WaveOffset;
        var middle = baseline + HalfPixel;
        var top = baseline + MathF.Floor(HalfPixel - extent);
        var bottom = baseline + MathF.Ceiling(HalfPixel + extent);
        var rect = new PaintRect(lineRect.Left, top, lineRect.Right, bottom);

        // At least one wave is before the visible part.
        var shift = line.WaveShift % waveLength;
        var start = shift < 0
            ? lineRect.Left - shift - (2 * waveLength)
            : lineRect.Left - shift - waveLength;
        return new WaveStep(rect, start, middle, waveLength, controlDistance, lineRect.Height, color);
    }

    // The line is on whole pixels, so that it looks sharp.
    private static PaintRect Snap(PaintRect line)
    {
        var top = MathF.Floor(line.Top + 0.5f);
        return new PaintRect(line.Left, top, line.Right, top + MathF.Max(1, MathF.Floor(line.Height)));
    }

    private static PaintRect FindBounds(DecorationLine line, PaintRect rect)
    {
        switch (line.Style)
        {
            case CssValueKeyword.Double:
                return rect.Unite(rect.Move(0, line.DoubleOffset));
            case CssValueKeyword.Wavy:
                return CreateWave(line, rect, default).Rect;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
                var thickness = MathF.Round(rect.Height, MidpointRounding.AwayFromZero);
                var middle = MathF.Floor(rect.Top + MathF.Max(rect.Height / 2, 0.5f));
                return new PaintRect(rect.Left, middle - (thickness / 2), rect.Right, middle + (thickness / 2));
            case CssValueKeyword.Solid:
                return rect;
            default:
                throw new ArgumentOutOfRangeException(nameof(line), line.Style, "The style of the line is not defined.");
        }
    }

    // Leaves gaps in the line where letters such as "g" would cross it.
    private void ClipLetters(PaintRect bounds, float thickness)
    {
        const float IgnoredHeight = 0.5f;
        var top = bounds.Top + IgnoredHeight - _baseline;
        var bottom = bounds.Bottom - IgnoredHeight - _baseline;
        var distance = MathF.Min(thickness, MaximumGapDistance);
        if (bottom < top)
        {
            return;
        }

        foreach (var glyphs in _glyphs)
        {
            if (glyphs.IsIdeographic && _style.Text.TextDecorationSkipInk is not CssValueKeyword.All)
            {
                continue;
            }

            // Chrome cannot compute the places of upright glyphs either.
            if (glyphs.Pose is GlyphPose.Upright or GlyphPose.UprightSlanted)
            {
                continue;
            }

            foreach (var place in glyphs.FindIntersections(top, bottom))
            {
                var gap = new PaintRect(
                    _textOrigin.X + place.X - distance,
                    _textOrigin.Y + top - 1,
                    _textOrigin.X + place.Y + distance,
                    _textOrigin.Y + bottom + 1);
                _list.ClipOut(new RoundedRect(gap));
            }
        }
    }
}
