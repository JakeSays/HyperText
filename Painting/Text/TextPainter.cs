// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Lists;
using Std.Html.Layout.Text;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Display;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Geometry;
using Std.Html.Style;

namespace Std.Html.Painting.Text;

// Draws a text with its shadows and lines, or the bullet of a list item.
internal sealed class TextPainter
{
    private readonly DisplayListBuilder _list;
    private readonly SkiaFontProvider _fonts;

    public TextPainter(DisplayListBuilder list, SkiaFontProvider fonts)
    {
        _list = list;
        _fonts = fonts;
    }

    // The parent is the line or the inline element that contains the text. Its position decides about the rounding, so that all
    // texts in it are on the same baseline. With a color, only the shapes of the letters are drawn.
    public void Draw(LineItem item, PhysicalOffset blockOffset, LayoutUnit parentTop, ReadOnlySpan<DecoratingBox> boxes, PaintColor? maskColor = null)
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

        var isVertical = !style.Direction.IsHorizontal;
        if (isVertical)
        {
            _list.Save();
            _list.Transform(CreateRotation(style, new PhysicalRect(offset, item.Rect.Size)));
            offset = default;
        }

        DrawHorizontal(style, shape, offset, isVertical ? item.Rect.Size.Height : item.Rect.Size.Width, blockOffset, boxes, maskColor, isVertical);
        if (isVertical)
        {
            _list.Restore();
        }
    }

    private void DrawHorizontal(
        ComputedStyle style,
        ShapedText shape,
        PhysicalOffset offset,
        LayoutUnit width,
        PhysicalOffset blockOffset,
        ReadOnlySpan<DecoratingBox> boxes,
        PaintColor? maskColor,
        bool isVertical)
    {
        var glyphs = GlyphBlock.GetBlocks(shape);
        var font = _fonts.GetFont(style.Font).Primary;
        var origin = new Vector2(offset.Left.ToSingle(), (offset.Top + font.Metrics.Ascent).ToSingle());
        if (maskColor is { } color)
        {
            DrawGlyphs(glyphs, origin, color, 0, 0);
            return;
        }

        var shadows = Shadow.Create(style.Text.TextShadow, style);
        foreach (var shadow in shadows)
        {
            DrawGlyphs(glyphs, origin + shadow.Offset, shadow.Color, 0, shadow.Deviation);
        }

        var decorations = style.Text.Decorations;
        var usedBoxes = boxes;
        if (!decorations.IsEmpty && (isVertical || boxes.Length != decorations.Length))
        {
            // Without a known element for each line, the lines relate to the text itself.
            var ownBoxes = new DecoratingBox[decorations.Length];
            Array.Fill(ownBoxes, new DecoratingBox(offset - blockOffset, style, _fonts));
            usedBoxes = ownBoxes;
        }

        var painter = decorations.IsEmpty
            ? null
            : new DecorationPainter(_list, style, offset, width.ToSingle(), blockOffset, shadows, glyphs, origin, font.Ascent);
        painter?.DrawBehindText(decorations, usedBoxes);
        DrawGlyphs(glyphs, origin, PaintColor.Create(style.Resolve(style.Text.WebkitTextFillColor)), 0, 0);
        if (style.Text.WebkitTextStrokeWidth > 0)
        {
            var strokeColor = PaintColor.Create(style.Resolve(style.Text.WebkitTextStrokeColor));
            DrawGlyphs(glyphs, origin, strokeColor, style.Text.WebkitTextStrokeWidth, 0);
        }

        painter?.DrawThroughText(decorations, usedBoxes);
    }

    private void DrawGlyphs(ImmutableArray<GlyphBlock> glyphs, Vector2 origin, PaintColor color, float strokeWidth, float blur)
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
            _list.Add(new GlyphStep(block, origin, fill, 1, stroke, blur));
        }
    }

    // Vertical lines are drawn like horizontal ones, and then turned.
    private static Matrix4x4 CreateRotation(ComputedStyle style, PhysicalRect rect)
    {
        const float QuarterTurn = MathF.PI / 2;
        var isUpward = style.Text.WritingMode is CssValueKeyword.SidewaysLr;
        return isUpward
            ? Matrix4x4.CreateRotationZ(-QuarterTurn) * Matrix4x4.CreateTranslation(rect.Left.ToSingle(), rect.Bottom.ToSingle(), 0)
            : Matrix4x4.CreateRotationZ(QuarterTurn) * Matrix4x4.CreateTranslation(rect.Right.ToSingle(), rect.Top.ToSingle(), 0);
    }

    private void DrawSymbol(LayoutText symbol, PhysicalOffset offset, PhysicalSize size)
    {
        var style = symbol.Style;
        var color = PaintColor.Create(style.Resolve(style.Text.WebkitTextFillColor));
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
}
