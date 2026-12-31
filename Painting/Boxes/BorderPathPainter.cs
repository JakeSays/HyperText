// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Borders;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws the border of a box with the property "border-shape", and calculates the areas that such a
// border encloses.
internal sealed class BorderPathPainter
{
    private readonly ComputedStyle _style;
    private readonly BorderPath _border;

    // Everything inside of the outer edge of the border
    public RoundedRect Outer => _border.LineWidth == 0
        ? CreateShape(_border.Outer)
        : CreateShape(SkiaPaths.Widen(_border.Outer, _border.CreateStroke(_border.LineWidth), true));

    // Everything inside of the inner edge of the border
    public RoundedRect Inner => FindInner(_border);

    // The background is also visible below the inner half of a line.
    public RoundedRect Background => CreateShape(_border.Inner);

    // The area of the border itself
    private RoundedRect Area
    {
        get
        {
            if (_border.HasTwoShapes)
            {
                return CreateShape(SkiaPaths.Subtract(_border.Outer, [_border.Inner]) ?? _border.Outer);
            }

            return _border.LineWidth == 0
                ? CreateShape(PaintPath.Empty)
                : CreateShape(SkiaPaths.FindStrokeArea(_border.Outer, _border.CreateStroke(_border.LineWidth)));
        }
    }

    private BorderPathPainter(ComputedStyle style, BorderPath border)
    {
        _style = style;
        _border = border;
    }

    // The rectangle is that of the box with its border. The result is null if the box has a usual
    // border.
    public static BorderPathPainter? Find(ComputedStyle style, PhysicalRect rect)
    {
        return BorderPath.Find(style, rect) is { } border
            ? new BorderPathPainter(style, border)
            : null;
    }

    public static RoundedRect FindInner(BorderPath border)
    {
        return border.LineWidth == 0
            ? CreateShape(border.Inner)
            : CreateShape(SkiaPaths.Widen(border.Inner, border.CreateStroke(border.LineWidth), false));
    }

    public void Draw(DisplayListBuilder list)
    {
        list.Fill(Area, BorderEdge.Create(_style, BoxSides.All)[(int)_border.Side].Color);
    }

    // Draws the border in black, even if it is transparent. This is a mask for a background that is
    // only visible in the place of the border.
    public void DrawMask(DisplayListBuilder list)
    {
        list.Fill(Area, PaintColor.Black);
    }

    // The distance is that between the border and the inside of the outline. The result is false if
    // an outline of this kind cannot follow the border.
    public bool DrawOutline(DisplayListBuilder list, int width, int distance)
    {
        const float LineCount = 3;
        var outline = _style.Border;
        var color = PaintColor.Create(_style.Resolve(outline.OutlineColor));
        var lineWidth = MathF.Round(width / LineCount, MidpointRounding.AwayFromZero);
        switch (outline.OutlineStyle)
        {
            case CssValueKeyword.Double when lineWidth >= 1:
                DrawRing(distance + width, distance + width - lineWidth);
                DrawRing(distance + lineWidth, distance);
                return true;
            case CssValueKeyword.Double:
            case CssValueKeyword.Solid:
                DrawRing(distance + width, distance);
                return true;
            default:
                return false;
        }

        void DrawRing(float outer, float inner)
        {
            list.FillRing(Expand(outer), Expand(inner), color);
        }
    }

    // The outer edge of the border at some distance, which is negative on the inside
    public RoundedRect Expand(float distance)
    {
        var total = distance + (_border.LineWidth / 2);
        return total == 0
            ? CreateShape(_border.Outer)
            : _border.ExpandRoundShape(total) ?? CreateShape(SkiaPaths.Widen(_border.Outer, _border.CreateStroke(MathF.Abs(total) * 2), total > 0));
    }

    // The inner edge of the border at some distance to the inside, for the shadows there
    public RoundedRect ShrinkInside(float distance)
    {
        var inner = Inner;
        return distance == 0
            ? inner
            : CreateShape(SkiaPaths.Widen(inner.CreatePath(), new StrokeStyle(MathF.Abs(distance) * 2), distance < 0));
    }

    private static RoundedRect CreateShape(PaintPath path)
    {
        return new RoundedRect(path.FindTightBounds(), path);
    }
}
