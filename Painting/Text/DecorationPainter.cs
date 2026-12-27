// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Svg;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Text;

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

    // Draws the lines that are behind the letters.
    public void DrawBehindText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        for (var i = 0; i < decorations.Length; i++)
        {
            var decoration = decorations[i];
            var box = boxes[i];
            var thickness = FindThickness(decoration, box);
            if (decoration.Lines.HasFlag(StyleTextLines.Underline))
            {
                var distance = _blockOffset.Top + box.Offset.Top - _origin.Top;
                var top = FindUnderlineOffset(decoration, box, thickness) + distance.ToSingle();
                DrawLine(decoration, top, thickness, thickness + 1, true);
            }

            if (decoration.Lines.HasFlag(StyleTextLines.Overline))
            {
                DrawLine(decoration, -MathF.Floor(thickness), thickness, -thickness - 1, true);
            }
        }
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
            var top = (2 * boxes[i].Font.Ascent / 3) - (thickness / 2);
            DrawLine(decoration, top, thickness, MathF.Floor(thickness + 1), false);
        }
    }

    private float FindThickness(TextDecoration decoration, DecoratingBox box)
    {
        const float UsualPart = 10;
        var usualThickness = box.FontSize / UsualPart;
        var thickness = decoration.Thickness switch
        {
            { IsAuto: true } => usualThickness,
            { IsKeyword: true } => box.Font.UnderlineThickness ?? usualThickness,
            _ => MathF.Round(decoration.Thickness.ToSingle(box.FontSize), MidpointRounding.AwayFromZero),
        };

        // An SVG image can be larger on the screen, so thin lines are possible there.
        var minimum = _paints is null
            ? 1
            : 0;
        return MathF.Max(minimum, thickness);
    }

    // The distance of the underline from the top of the text
    private float FindUnderlineOffset(TextDecoration decoration, DecoratingBox box, float thickness)
    {
        var offset = decoration.UnderlineOffset.IsAuto
            ? 0
            : decoration.UnderlineOffset.ToSingle(box.FontSize);
        if (HasPosition(CssValueKeyword.Under))
        {
            var bottom = box.Font.Metrics.Ascent + box.Font.EmDescent + LayoutUnit.Round(offset);
            return bottom.ToFloor() + 1;
        }

        if (HasPosition(CssValueKeyword.FromFont) && box.Font.UnderlinePosition is { } position && position != 0)
        {
            return MathF.Round(box.Font.Ascent + position + offset, MidpointRounding.AwayFromZero);
        }

        // A line at the usual place needs a gap below the letters.
        var gap = decoration.UnderlineOffset.IsAuto
            ? Math.Max(1, (int)MathF.Ceiling(thickness / 2))
            : 0;
        return box.Font.Metrics.Ascent.ToInteger() + gap + (int)MathF.Round(offset, MidpointRounding.AwayFromZero);
    }

    private bool HasPosition(CssValueKeyword keyword)
    {
        return _style.Text.TextUnderlinePosition switch
        {
            CssKeywordValue single => single.Keyword == keyword,
            CssListValue list => list.Values.Contains(CssKeywordValue.Create(keyword)),
            CssPairValue pair => pair.First == CssKeywordValue.Create(keyword) || pair.Second == CssKeywordValue.Create(keyword),
            _ => false,
        };
    }

    private void DrawLine(TextDecoration decoration, float top, float thickness, float doubleOffset, bool leavesGaps)
    {
        var line = PaintRect.FromSize(_origin.Left.ToSingle(), _origin.Top.ToSingle() + top, _width, thickness);
        if (line.Width <= 0)
        {
            return;
        }

        var hasGaps = leavesGaps && _style.Text.TextDecorationSkipInk is not CssValueKeyword.None;
        if (hasGaps)
        {
            _list.Save();
            ClipLetters(FindBounds(decoration.LineStyle, line, doubleOffset), thickness);
        }

        foreach (var shadow in _shadows)
        {
            DrawLine(decoration.LineStyle, line.Move(shadow.Offset.X, shadow.Offset.Y), doubleOffset, shadow.Color);
        }

        if (_paints is null)
        {
            DrawLine(decoration.LineStyle, line, doubleOffset, PaintColor.Create(decoration.Color));
        }
        else
        {
            foreach (var paint in _paints)
            {
                DrawLine(decoration.LineStyle, line, doubleOffset, paint);
            }
        }

        if (hasGaps)
        {
            _list.Restore();
        }
    }

    // Lines in SVG images do not have to be on whole pixels. Dots, dashes and waves only have a single color here.
    private void DrawLine(CssValueKeyword lineStyle, PaintRect line, float doubleOffset, SvgTextPaint paint)
    {
        switch (lineStyle)
        {
            case CssValueKeyword.Solid:
                DrawRectangle(line, paint);
                break;
            case CssValueKeyword.Double:
                DrawRectangle(line, paint);
                DrawRectangle(line.Move(0, doubleOffset), paint);
                break;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
            case CssValueKeyword.Wavy:
                if (paint is { Stroke: null, Fill.Fill: SolidFill solid })
                {
                    DrawLine(lineStyle, line, doubleOffset, solid.Color);
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The style of the line is not defined.");
        }
    }

    private void DrawRectangle(PaintRect rect, SvgTextPaint paint)
    {
        _list.Add(new PathStep(PaintPath.CreateRectangle(rect), paint.Fill.Fill, paint.Fill.Opacity, paint.Stroke, true));
    }

    private void DrawLine(CssValueKeyword lineStyle, PaintRect line, float doubleOffset, PaintColor color)
    {
        switch (lineStyle)
        {
            case CssValueKeyword.Solid:
                _list.Fill(Snap(line), color);
                break;
            case CssValueKeyword.Double:
                _list.Fill(Snap(line), color);
                _list.Fill(Snap(line.Move(0, doubleOffset)), color);
                break;
            case CssValueKeyword.Dotted:
                DrawDashes(line, true, color);
                break;
            case CssValueKeyword.Dashed:
                DrawDashes(line, false, color);
                break;
            case CssValueKeyword.Wavy:
                if (!color.IsTransparent)
                {
                    _list.Add(CreateWave(line, doubleOffset, color));
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The style of the line is not defined.");
        }
    }

    private void DrawDashes(PaintRect line, bool isDotted, PaintColor color)
    {
        var width = (int)MathF.Round(line.Height, MidpointRounding.AwayFromZero);
        var middle = MathF.Floor(line.Top + MathF.Max(line.Height / 2, 0.5f)) + (width % 2 == 0 ? 0 : 0.5f);
        var left = MathF.Truncate(line.Left);
        var right = MathF.Truncate(line.Right);
        var dashes = DashPattern.Create(width, isDotted, (int)(right - left), false);
        var inset = DashPattern.HasRoundDots(width, isDotted)
            ? width / 2f
            : 0;
        _list.DrawLine(new Vector2(left + inset, middle), new Vector2(right - inset, middle), line.Height, dashes, color);
    }

    // The numbers let the highest and the lowest points of the wave be in the middle of a pixel, where they look best.
    private static WaveStep CreateWave(PaintRect line, float doubleOffset, PaintColor color)
    {
        var thickness = MathF.Max(1, line.Height);
        var waveLength = 1 + (2 * MathF.Round((2 * thickness) + 0.5f, MidpointRounding.AwayFromZero));
        var controlDistance = 0.5f + MathF.Round((3 * thickness) + 0.5f, MidpointRounding.AwayFromZero);

        // The curve reaches a part of the distance of its control points.
        const float CurvePart = 0.2887f;
        var extent = (controlDistance * CurvePart) + thickness;
        var middle = line.Top + doubleOffset + 0.5f;
        var rect = new PaintRect(line.Left, middle + MathF.Floor(-extent), line.Right, middle + MathF.Ceiling(extent));
        return new WaveStep(rect, line.Left - waveLength, middle, waveLength, controlDistance, line.Height, color);
    }

    // The line is on whole pixels, so that it looks sharp.
    private static PaintRect Snap(PaintRect line)
    {
        var top = MathF.Floor(line.Top + 0.5f);
        return new PaintRect(line.Left, top, line.Right, top + MathF.Max(1, MathF.Floor(line.Height)));
    }

    private static PaintRect FindBounds(CssValueKeyword lineStyle, PaintRect line, float doubleOffset)
    {
        switch (lineStyle)
        {
            case CssValueKeyword.Double:
                return line.Unite(line.Move(0, doubleOffset));
            case CssValueKeyword.Wavy:
                return CreateWave(line, doubleOffset, default).Rect;
            case CssValueKeyword.Dotted:
            case CssValueKeyword.Dashed:
                var thickness = MathF.Round(line.Height, MidpointRounding.AwayFromZero);
                var middle = MathF.Floor(line.Top + MathF.Max(line.Height / 2, 0.5f));
                return new PaintRect(line.Left, middle - (thickness / 2), line.Right, middle + (thickness / 2));
            case CssValueKeyword.Solid:
                return line;
            default:
                throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The style of the line is not defined.");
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
