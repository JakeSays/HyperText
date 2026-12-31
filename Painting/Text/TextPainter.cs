// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Boxes;
using HyperText.Layout.Decorations;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Layers;
using HyperText.Layout.Lists;
using HyperText.Layout.Paths;
using HyperText.Layout.Styles;
using HyperText.Layout.Svg;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Svg;
using HyperText.Style;

namespace HyperText.Painting.Text;

// Draws a text with its shadows and lines, or the bullet of a list item.
internal sealed class TextPainter
{
    private readonly DisplayListBuilder _list;
    private readonly FontProvider _fonts;
    private readonly PaperColors _paper;

    public TextPainter(DisplayListBuilder list, SvgPaintScene scene)
    {
        _list = list;
        _fonts = scene.Fonts;
        _paper = scene.Paper;
    }

    // With a color for a mask, everything has this color, and the shadows are left out.
    public void Draw(LineText text, PaintColor? maskColor = null)
    {
        var position = text.Position;
        if (position.IsVertical)
        {
            _list.Save();
            _list.Transform(position.Rotation);
        }

        DrawHorizontal(text, EmphasisPlacer.FindMarks(text.Item, text.BlockText, _fonts), maskColor);
        if (position.IsVertical)
        {
            _list.Restore();
        }
    }

    // Draws the lines and the emphasis mark beside combined characters.
    public void DrawCombinedDecorations(ComputedStyle style, TextPosition position)
    {
        _list.Save();
        _list.Transform(position.Rotation);
        var metrics = _fonts.GetMetrics(style);
        var shadows = Shadow.Create(style.Text.TextShadow, style);
        var origin = position.FindBaselineStart(metrics);
        var decorations = style.Text.Decorations;
        var boxes = DecorationPlacer.FindBoxes(style, [], position, default, _fonts);
        var placer = new DecorationPlacer(style, position.Offset, position.Length.ToSingle(), default, false);
        var painter = new DecorationPainter(_list, placer, _fonts, shadows, null, origin, metrics.Ascent.ToSingle());
        painter.DrawBehindText(decorations, boxes);
        if (EmphasisPlacer.FindMarkForCombinedText(style, _fonts) is { } mark)
        {
            DrawMarks(mark, style, origin, shadows, null);
        }

        painter.DrawThroughText(decorations, boxes);
        _list.Restore();
    }

    // Marks belong to the text, so they have the same shadows and the same line around them.
    private void DrawMarks(PlacedMarks marks, ComputedStyle style, Vector2 origin, ImmutableArray<Shadow> shadows, PaintColor? maskColor)
    {
        ImmutableArray<GlyphBlock> glyphs = [GlyphBlock.Create(marks)];
        origin.Y += marks.Distance;
        DrawShadows(glyphs, origin, shadows);
        var fillColor = _paper.AdjustText(style, PaintColor.Create(style.Resolve(style.Text.TextEmphasisColor)));
        DrawFillAndStroke(glyphs, origin, style, maskColor ?? fillColor, maskColor);
    }

    private void DrawFillAndStroke(ImmutableArray<GlyphBlock> glyphs, Vector2 origin, ComputedStyle style, PaintColor fillColor, PaintColor? maskColor)
    {
        var strokeWidth = style.Text.WebkitTextStrokeWidth;
        if (strokeWidth <= 0)
        {
            DrawGlyphs(glyphs, origin, fillColor, 0);
            return;
        }

        var strokeColor = maskColor ?? _paper.AdjustText(style, PaintColor.Create(style.Resolve(style.Text.WebkitTextStrokeColor)));
        if (SvgPaints.HasStrokeBelowFill(style))
        {
            DrawGlyphs(glyphs, origin, strokeColor, strokeWidth);
            DrawGlyphs(glyphs, origin, fillColor, 0);
            return;
        }

        DrawGlyphs(glyphs, origin, fillColor, 0);
        DrawGlyphs(glyphs, origin, strokeColor, strokeWidth);
    }

    private void DrawHorizontal(LineText text, PlacedMarks? marks, PaintColor? maskColor)
    {
        var style = text.Style;
        var position = text.Position;
        var glyphs = GlyphBlock.GetBlocks(text.Shape);
        var metrics = _fonts.GetMetrics(style);
        var origin = position.FindBaselineStart(metrics);
        var shadows = maskColor is null
            ? Shadow.Create(style.Text.TextShadow, style)
            : [];
        DrawShadows(glyphs, origin, shadows);
        var decorations = style.Text.Decorations;
        DecorationPainter? painter = null;
        if (!decorations.IsEmpty)
        {
            var placer = new DecorationPlacer(style, position.Offset, position.Length.ToSingle(), text.BlockOffset, false);
            painter = new DecorationPainter(_list, placer, _fonts, shadows, text.Shape, origin, metrics.Ascent.ToSingle()) { MaskColor = maskColor };
        }

        painter?.DrawBehindText(decorations, text.Boxes);
        DrawFillAndStroke(glyphs, origin, style, maskColor ?? FindFillColor(style), maskColor);
        if (marks is not null)
        {
            DrawMarks(marks, style, origin, shadows, maskColor);
        }

        painter?.DrawThroughText(decorations, text.Boxes);
    }

    private PaintColor FindFillColor(ComputedStyle style)
    {
        return _paper.AdjustText(style, PaintColor.Create(style.Resolve(style.Text.WebkitTextFillColor)));
    }

    private void DrawShadows(ImmutableArray<GlyphBlock> glyphs, Vector2 origin, ImmutableArray<Shadow> shadows)
    {
        foreach (var shadow in shadows)
        {
            if (shadow.PaintColor.IsTransparent)
            {
                continue;
            }

            var fill = new SolidFill(shadow.PaintColor);
            foreach (var block in glyphs)
            {
                var place = origin + UprightGlyphs.FindShadowOffset(block.Pose, shadow.Offset);
                _list.Add(new GlyphStep(block, place, fill, 1, null, shadow.Deviation, true));
            }
        }
    }

    private void DrawGlyphs(ImmutableArray<GlyphBlock> glyphs, Vector2 origin, PaintColor color, float strokeWidth)
    {
        if (color.IsTransparent)
        {
            return;
        }

        var fill = new SolidFill(color);
        var stroke = strokeWidth > 0
            ? new StrokeStyle(strokeWidth)
            : null;
        foreach (var block in glyphs)
        {
            _list.Add(new GlyphStep(block, origin, fill, 1, stroke));
        }
    }

    // Draws the bullet of a list item, or the triangle beside a summary.
    public void DrawSymbol(LayoutText symbol, PhysicalRect exactRect)
    {
        var color = FindFillColor(symbol.Style);
        var rect = PaintRect.Snap(exactRect);
        switch (symbol.Kind)
        {
            case LayoutTextKind.Disc:
                _list.Fill(RoundedRect.CreateEllipse(rect), color);
                break;
            case LayoutTextKind.Circle:
                _list.DrawOutline(RoundedRect.CreateEllipse(rect), 1, null, color);
                break;
            case LayoutTextKind.Square:
                _list.Fill(rect, color);
                break;
            case LayoutTextKind.OpenTriangle:
            case LayoutTextKind.ClosedTriangle:
                _list.FillPolygon(ListMarkers.FindTriangle(symbol, PaintRect.FromExactRect(exactRect)), color);
                break;
            default:
                throw new InvalidOperationException($"The symbol '{symbol.Kind}' is not defined.");
        }
    }
}
