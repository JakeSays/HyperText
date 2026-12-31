// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Svg;
using HyperText.Style.Values;

namespace HyperText.Painting.Text;

// Draws the lines below, above and through a text. The coordinates are those of the line of text,
// from its start at the top left.
internal sealed class DecorationPainter
{
    private readonly DisplayListBuilder _list;
    private readonly DecorationPlacer _placer;
    private readonly FontProvider _fonts;
    private readonly ImmutableArray<Shadow> _shadows;

    // The letters that a line leaves gaps for, or null if it does not have any gaps
    private readonly ShapedText? _letters;

    // The start of the letters on the baseline
    private readonly Vector2 _textStart;
    private readonly float _ascent;

    // The colors of a text in an SVG image, or null for the color of the style
    private readonly List<SvgTextPaint>? _paints;

    // The color of all lines in a mask, or null for the colors of the style
    public PaintColor? MaskColor { get; set; }

    public DecorationPainter(
        DisplayListBuilder list,
        DecorationPlacer placer,
        FontProvider fonts,
        ImmutableArray<Shadow> shadows,
        ShapedText? letters,
        Vector2 textStart,
        float ascent,
        List<SvgTextPaint>? paints = null)
    {
        _paints = paints;
        _list = list;
        _placer = placer;
        _fonts = fonts;
        _shadows = shadows;
        _letters = letters;
        _textStart = textStart;
        _ascent = ascent;
    }

    // Draws the lines that are behind the letters.
    public void DrawBehindText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        foreach (var line in _placer.FindLinesBehindText(decorations, boxes))
        {
            var gaps = _letters is null
                ? []
                : _placer.FindGaps(line, _letters, _textStart, _ascent, _fonts);
            if (gaps.Count == 0)
            {
                DrawLine(line);
                continue;
            }

            _list.Save();
            foreach (var gap in gaps)
            {
                _list.ClipOut(new RoundedRect(gap));
            }

            DrawLine(line);
            _list.Restore();
        }
    }

    // Draws the lines that go through the letters.
    public void DrawThroughText(ImmutableArray<TextDecoration> decorations, ReadOnlySpan<DecoratingBox> boxes)
    {
        foreach (var line in _placer.FindLinesThroughText(decorations, boxes))
        {
            DrawLine(line);
        }
    }

    private static WaveStep CreateWave(DecorationLine line, PaintRect rect, PaintColor color)
    {
        var wave = WaveShape.Create(line, rect);
        return new WaveStep(wave.Rect, wave.Start, wave.Middle, wave.WaveLength, wave.ControlDistance, rect.Height, color);
    }

    private void DrawLine(PlacedDecoration line)
    {
        foreach (var shadow in _shadows)
        {
            DrawLine(line.Line, line.Rect.Move(shadow.Offset.X, shadow.Offset.Y), shadow.PaintColor);
        }

        if (_paints is null)
        {
            DrawLine(line.Line, line.Rect, MaskColor ?? PaintColor.Create(line.Decoration.Color));
            return;
        }

        foreach (var paint in _paints)
        {
            DrawLine(line.Line, line.Rect, paint);
        }
    }

    // Lines in SVG images do not have to be on whole pixels. Dots, dashes and waves only have a
    // single color here.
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
                _list.Fill(PlacedDecoration.Snap(rect), color);
                break;
            case CssValueKeyword.Double:
                _list.Fill(PlacedDecoration.Snap(rect), color);
                _list.Fill(PlacedDecoration.Snap(rect.Move(0, line.DoubleOffset)), color);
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
}
