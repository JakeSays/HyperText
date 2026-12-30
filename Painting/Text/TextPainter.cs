// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Lists;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Painting.Boxes;
using HyperText.Painting.Display;
using HyperText.Painting.Fonts;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Painting.Svg;
using HyperText.Style;

namespace HyperText.Painting.Text;

// Draws a text with its shadows and lines, or the bullet of a list item.
internal sealed class TextPainter
{
    private readonly DisplayListBuilder _list;
    private readonly SkiaFontProvider _fonts;
    private readonly PaperColors _paper;

    public TextPainter(DisplayListBuilder list, SvgScene scene)
    {
        _list = list;
        _fonts = scene.Fonts;
        _paper = scene.Paper;
    }

    // The parent is the line or the inline element that contains the text. Its position decides about the rounding, so that all
    // texts in it are on the same baseline. The text is that of the whole block. With a color for a mask, everything has this color, and the shadows are
    // left out.
    public void Draw(
        LineItem item,
        CssWritingDirection direction,
        PhysicalOffset blockOffset,
        LayoutUnit parentTop,
        ReadOnlySpan<DecoratingBox> boxes,
        string text,
        PaintColor? maskColor = null)
    {
        var style = item.Style;
        if (style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var lineTop = blockOffset.Top + parentTop;
        var offset = blockOffset + item.Rect.Offset;
        offset.Top += LayoutUnit.FromPixels(lineTop.ToNearestInteger()) - lineTop;
        if (item.Node is LayoutText { IsSymbolMarker: true } symbol)
        {
            DrawSymbol(symbol, offset, item.Rect.Size);
            return;
        }

        if (item.Shape is not { } shape)
        {
            return;
        }

        var isVertical = !direction.IsHorizontal;
        if (isVertical)
        {
            _list.Save();
            _list.Transform(CreateRotation(direction, new PhysicalRect(offset, item.Rect.Size)));
        }

        var marks = CreateMarks(item, shape, text);
        var textLength = isVertical
            ? item.Rect.Size.Height
            : item.Rect.Size.Width;
        DrawHorizontal(style, shape, offset, textLength, blockOffset, boxes, marks, maskColor, isVertical);
        if (isVertical)
        {
            _list.Restore();
        }
    }

    // Combined characters are in the middle of a square with the size of the font. The number is the left edge of the box around them.
    public Matrix3x2 FindCombinedTransform(ComputedStyle style, float left)
    {
        var font = _fonts.GetFont(style.Font);
        var metrics = font.Primary.Metrics;
        var distance = ((metrics.Ascent + metrics.Descent).ToSingle() - font.Primary.Size) / 2;
        var move = Matrix3x2.CreateTranslation(0, -distance);
        return font.HasNegativeSlant
            ? UprightGlyphs.FindSlant(left) * move
            : move;
    }

    // Draws the lines and the emphasis mark beside combined characters. For them, the box counts like a single character of the text around it.
    public void DrawCombinedDecorations(ComputedStyle style, PhysicalRect rect)
    {
        var decorations = style.Text.Decorations;
        if ((decorations.IsEmpty && !style.HasEmphasisMarks) || style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        _list.Save();
        _list.Transform(CreateRotation(style.Direction, rect));
        var font = _fonts.GetFont(style.Font).Primary;
        var shadows = Shadow.Create(style.Text.TextShadow, style);
        var boxes = new DecoratingBox[decorations.Length];
        Array.Fill(boxes, new DecoratingBox(rect.Offset, style, _fonts));
        var origin = new Vector2(rect.Left.ToSingle(), rect.Top.ToSingle() + font.Ascent);
        var painter = new DecorationPainter(_list, style, rect.Offset, rect.Size.Height.ToSingle(), default, shadows, [], origin, font.Ascent);
        painter.DrawBehindText(decorations, boxes);
        if (style.EmphasisSign is { } sign)
        {
            // As in Chrome, the mark is at the place for a Hiragana letter, because nearly every font with ideographs contains this letter.
            const string Letter = "\u3042";
            var mark = _fonts.GetEmphasisMark(style, sign);
            var shape = _fonts.Shape(Letter, 0, Letter.Length, style, false);
            if (EmphasisGlyphs.Create(mark, shape, Letter, LetterSpacing.GetLetterDistance(style)) is { } glyph)
            {
                DrawMarks(new TextMarks(glyph, FindMarkDistance(style, mark, default)), style, origin, shadows, null);
            }
        }

        painter.DrawThroughText(decorations, boxes);
        _list.Restore();
    }

    // The emphasis marks of a text. An ellipsis does not have any.
    private TextMarks? CreateMarks(LineItem item, ShapedText shape, string text)
    {
        var style = item.Style;
        if (style.EmphasisSign is not { } sign || item.Node is LayoutBlock)
        {
            return null;
        }

        var mark = _fonts.GetEmphasisMark(style, sign);
        return EmphasisGlyphs.Create(mark, shape, item.GeneratedText ?? text, LetterSpacing.GetLetterDistance(style)) is { } glyphs
            ? new TextMarks(glyphs, FindMarkDistance(style, mark, item.MarkDistance))
            : null;
    }

    // The distance between the baselines of the text and of its marks. A negative one is upward.
    private float FindMarkDistance(ComputedStyle style, EmphasisMark mark, LineMetrics textDistance)
    {
        var metrics = _fonts.GetFont(style.Font).Primary.Metrics;
        return style.HasEmphasisBelow
            ? (metrics.Descent + textDistance.Descent + mark.Metrics.Ascent).ToCeiling()
            : (-metrics.Ascent - textDistance.Ascent - mark.Metrics.Descent).ToFloor();
    }

    // Marks belong to the text, so they have the same shadows and the same line around them.
    private void DrawMarks(TextMarks marks, ComputedStyle style, Vector2 origin, ImmutableArray<Shadow> shadows, PaintColor? maskColor)
    {
        ImmutableArray<GlyphBlock> glyphs = [marks.Glyphs];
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

    private void DrawHorizontal(
        ComputedStyle style,
        ShapedText shape,
        PhysicalOffset offset,
        LayoutUnit width,
        PhysicalOffset blockOffset,
        ReadOnlySpan<DecoratingBox> boxes,
        TextMarks? marks,
        PaintColor? maskColor,
        bool isVertical)
    {
        var glyphs = GlyphBlock.GetBlocks(shape);
        var font = _fonts.GetFont(style.Font).Primary;
        var origin = new Vector2(offset.Left.ToSingle(), (offset.Top + font.Metrics.Ascent).ToSingle());
        var shadows = maskColor is null
            ? Shadow.Create(style.Text.TextShadow, style)
            : [];
        DrawShadows(glyphs, origin, shadows);
        var decorations = style.Text.Decorations;
        var usedBoxes = boxes;
        if (!decorations.IsEmpty && (isVertical || boxes.Length != decorations.Length))
        {
            // If the elements of the lines are not known, the lines relate to the text itself.
            var ownBoxes = new DecoratingBox[decorations.Length];
            Array.Fill(ownBoxes, new DecoratingBox(offset - blockOffset, style, _fonts));
            for (var i = 0; i < boxes.Length && i < ownBoxes.Length; i++)
            {
                ownBoxes[i] = new DecoratingBox(ownBoxes[i], boxes[i].Part);
            }

            usedBoxes = ownBoxes;
        }

        var painter = decorations.IsEmpty
            ? null
            : new DecorationPainter(_list, style, offset, width.ToSingle(), blockOffset, shadows, glyphs, origin, font.Ascent) { MaskColor = maskColor };
        painter?.DrawBehindText(decorations, usedBoxes);
        DrawFillAndStroke(glyphs, origin, style, maskColor ?? FindFillColor(style), maskColor);
        if (marks is not null)
        {
            DrawMarks(marks, style, origin, shadows, maskColor);
        }

        painter?.DrawThroughText(decorations, usedBoxes);
    }

    private PaintColor FindFillColor(ComputedStyle style)
    {
        return _paper.AdjustText(style, PaintColor.Create(style.Resolve(style.Text.WebkitTextFillColor)));
    }

    private void DrawShadows(ImmutableArray<GlyphBlock> glyphs, Vector2 origin, ImmutableArray<Shadow> shadows)
    {
        foreach (var shadow in shadows)
        {
            if (shadow.Color.IsTransparent)
            {
                continue;
            }

            var fill = new SolidFill(shadow.Color);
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

    // Vertical lines are drawn like horizontal ones, and then turned. As in Chrome, the text starts at the same place before that, because dots and
    // dashes start at a whole number.
    private static Matrix3x2 CreateRotation(CssWritingDirection direction, PhysicalRect rect)
    {
        var left = rect.Left.ToSingle();
        var top = rect.Top.ToSingle();
        return direction.WritingMode is CssValueKeyword.SidewaysLr
            ? new Matrix3x2(0, -1, 1, 0, left - top, rect.Bottom.ToSingle() + left)
            : new Matrix3x2(0, 1, -1, 0, rect.Right.ToSingle() + top, top - left);
    }

    private void DrawSymbol(LayoutText symbol, PhysicalOffset offset, PhysicalSize size)
    {
        var style = symbol.Style;
        var color = FindFillColor(style);
        var place = style.Direction.ToPhysical(ListMarkers.GetSymbolRect(symbol.Tree, symbol), size);
        var exactRect = place.Move(offset);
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
                _list.FillPolygon(FindTriangle(PaintRect.FromExactRect(exactRect), style.Direction.Resolve(CssLogicalSide.BlockEnd)), color);
                break;
            case LayoutTextKind.ClosedTriangle:
                _list.FillPolygon(FindTriangle(PaintRect.FromExactRect(exactRect), style.Direction.Resolve(CssLogicalSide.InlineEnd)), color);
                break;
            default:
                throw new InvalidOperationException($"The symbol '{symbol.Kind}' is not defined.");
        }
    }

    // The triangle beside a summary points to the content if it is visible, and else to the end of the line.
    private static Vector2[] FindTriangle(PaintRect rect, CssLogicalSide side)
    {
        Vector2[] points = side switch
        {
            CssLogicalSide.Left => [new(1, 0), new(0.14f, 0.5f), new(1, 1)],
            CssLogicalSide.Right => [new(0, 0), new(0.86f, 0.5f), new(0, 1)],
            CssLogicalSide.Top => [new(0, 0.93f), new(0.5f, 0.07f), new(1, 0.93f)],
            CssLogicalSide.Bottom => [new(0, 0.07f), new(0.5f, 0.93f), new(1, 0.07f)],
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the screen."),
        };
        var size = new Vector2(rect.Width, rect.Height);
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = rect.TopLeft + (points[i] * size);
        }

        return points;
    }

    // Emphasis marks, and the distance of their baseline from that of the text
    private sealed class TextMarks
    {
        public GlyphBlock Glyphs { get; }

        public float Distance { get; }

        public TextMarks(GlyphBlock glyphs, float distance)
        {
            Glyphs = glyphs;
            Distance = distance;
        }
    }
}
