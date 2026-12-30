// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Painting.Effects;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// The border of a box with the property "border-shape". It is a line along a single shape, or the area between two of them.
internal sealed class BorderPath
{
    private readonly ComputedStyle _style;
    private readonly CssValue _outerShape;
    private readonly PaintRect _outerBox;
    private readonly PaintPath _outerPath;
    private readonly PaintPath _innerPath;
    private readonly bool _hasTwoShapes;

    // The width of the line, or zero if the border is the area between two shapes
    private readonly float _width;
    private readonly PaintColor _color;

    // Everything inside of the outer edge of the border
    public RoundedRect Outer => _width == 0
        ? CreateShape(_outerPath)
        : CreateShape(SkiaPaths.Widen(_outerPath, CreateStroke(_width), true));

    // Everything inside of the inner edge of the border
    public RoundedRect Inner => _width == 0
        ? CreateShape(_innerPath)
        : CreateShape(SkiaPaths.Widen(_innerPath, CreateStroke(_width), false));

    // The background is also visible below the inner half of a line.
    public RoundedRect Background => CreateShape(_innerPath);

    // The area of the border itself
    private RoundedRect Area
    {
        get
        {
            if (_hasTwoShapes)
            {
                return CreateShape(SkiaPaths.Subtract(_outerPath, [_innerPath]) ?? _outerPath);
            }

            return _width == 0
                ? CreateShape(PaintPath.Empty)
                : CreateShape(SkiaPaths.FindStrokeArea(_outerPath, CreateStroke(_width)));
        }
    }

    private BorderPath(ComputedStyle style, PhysicalRect rect)
    {
        _style = style;
        var outerValue = style.Border.BorderShape;
        var innerValue = outerValue;
        var usualOuterBox = CssValueKeyword.HalfBorderBox;
        var usualInnerBox = CssValueKeyword.HalfBorderBox;
        if (outerValue is CssListValue { Values: [var firstShape, var secondShape] })
        {
            outerValue = firstShape;
            innerValue = secondShape;
            usualOuterBox = CssValueKeyword.BorderBox;
            usualInnerBox = CssValueKeyword.PaddingBox;
        }

        SplitShape(outerValue, usualOuterBox, out _outerShape, out var outerBox);
        SplitShape(innerValue, usualInnerBox, out var innerShape, out var innerBox);
        _outerBox = FindBox(style, rect, outerBox);
        _outerPath = BasicShapes.Create(_outerShape, _outerBox, style.EffectiveZoom);
        _hasTwoShapes = outerBox != innerBox || !CssValue.AreEqual(_outerShape, innerShape);
        _innerPath = _hasTwoShapes
            ? BasicShapes.Create(innerShape, FindBox(style, rect, innerBox), style.EffectiveZoom)
            : _outerPath;
        var edge = FindEdge(style);
        _color = edge.Color;
        _width = _hasTwoShapes
            ? 0
            : edge.UsedWidth;
    }

    public static bool Exists(ComputedStyle style)
    {
        return style.Border.BorderShape is not CssKeywordValue;
    }

    // The rectangle is that of the box with its border. The result is null if the box has a usual border.
    public static BorderPath? Find(ComputedStyle style, PhysicalRect rect)
    {
        return Exists(style)
            ? new BorderPath(style, rect)
            : null;
    }

    public void Draw(DisplayListBuilder list)
    {
        list.Fill(Area, _color);
    }

    // Draws the border in black, even if it is transparent. This is a mask for a background that is only visible in the place of the border.
    public void DrawMask(DisplayListBuilder list)
    {
        list.Fill(Area, PaintColor.Black);
    }

    // The distance is that between the border and the inside of the outline. The result is false if an outline of this kind cannot follow the border.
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
        var total = distance + (_width / 2);
        if (total == 0)
        {
            return CreateShape(_outerPath);
        }

        // Round shapes stay round at every distance.
        var bounds = _outerPath.FindBounds();
        switch (_outerShape)
        {
            case CssEllipseValue:
                return RoundedRect.CreateEllipse(bounds.Expand(total));
            case CssInsetValue inset:
                var rect = BasicShapes.CreateInset(inset, _outerBox);
                return new RoundedRect(rect.Rect.Expand(total), rect.Radii.Expand(new EdgeWidths(total)));
            default:
                return CreateShape(SkiaPaths.Widen(_outerPath, CreateStroke(MathF.Abs(total) * 2), total > 0));
        }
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

    private static void SplitShape(CssValue value, CssValueKeyword defaultBox, out CssValue shape, out CssValueKeyword box)
    {
        shape = value;
        box = defaultBox;
        if (value is CssPairValue { First: var first, Second: CssKeywordValue { Keyword: var keyword } })
        {
            shape = first;
            box = keyword;
        }
    }

    // The size of the container is not known here, so percentages of margins and paddings do not count.
    private static PaintRect FindBox(ComputedStyle style, PhysicalRect rect, CssValueKeyword box)
    {
        var borders = style.Borders;
        var edge = style.Edge;
        switch (box)
        {
            case CssValueKeyword.BorderBox:
            case CssValueKeyword.StrokeBox:
            case CssValueKeyword.ViewBox:
                return PaintRect.FromExactRect(rect);
            case CssValueKeyword.PaddingBox:
                return PaintRect.FromExactRect(rect.Shrink(borders));
            case CssValueKeyword.HalfBorderBox:
                var half = new PhysicalStrut(borders.Top / 2, borders.Right / 2, borders.Bottom / 2, borders.Left / 2);
                return PaintRect.FromExactRect(rect.Shrink(half));
            case CssValueKeyword.ContentBox:
            case CssValueKeyword.FillBox:
                return PaintRect.FromExactRect(rect.Shrink(borders + CreateStrut(edge.PaddingTop, edge.PaddingRight, edge.PaddingBottom, edge.PaddingLeft, 1)));
            case CssValueKeyword.MarginBox:
                return PaintRect.FromExactRect(rect.Shrink(CreateStrut(edge.MarginTop, edge.MarginRight, edge.MarginBottom, edge.MarginLeft, -1)));
            default:
                throw new ArgumentOutOfRangeException(nameof(box), box, "The box is not defined.");
        }
    }

    private static PhysicalStrut CreateStrut(StyleLength top, StyleLength right, StyleLength bottom, StyleLength left, int sign)
    {
        return new PhysicalStrut(Resolve(top), Resolve(right), Resolve(bottom), Resolve(left));

        LayoutUnit Resolve(StyleLength length)
        {
            return length.ToLayoutUnit(LayoutUnit.Zero) * sign;
        }
    }

    // The first side with a line decides about the width and the color.
    private static BorderEdge FindEdge(ComputedStyle style)
    {
        CssLogicalSide[] order = [CssLogicalSide.BlockStart, CssLogicalSide.InlineStart, CssLogicalSide.BlockEnd, CssLogicalSide.InlineEnd];
        var edges = BorderEdge.Create(style, BoxSides.All);
        var sides = order.Select(side => edges[(int)FindSide(style, side)]).ToList();
        var index = sides.FindIndex(static edge => edge.LineStyle is not CssValueKeyword.None);
        return sides[int.Max(index, 0)];
    }

    private static BoxSide FindSide(ComputedStyle style, CssLogicalSide side)
    {
        return style.Direction.Resolve(side) switch
        {
            CssLogicalSide.Top => BoxSide.Top,
            CssLogicalSide.Right => BoxSide.Right,
            CssLogicalSide.Bottom => BoxSide.Bottom,
            CssLogicalSide.Left => BoxSide.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    // The corners of a polygon stay sharp, even if they are very long then. Curves can have tiny corners, which must not become long.
    private StrokeStyle CreateStroke(float width)
    {
        const float PolygonMiterLimit = 1e10f;
        var isPolygon = _outerPath.Commands.All(static command => command is PathCommand.Move or PathCommand.Line or PathCommand.Close);
        var join = _outerShape is CssPolygonValue { CornerRadius: not null }
            ? LineJoin.Round
            : LineJoin.Miter;
        var miterLimit = isPolygon
            ? PolygonMiterLimit
            : StrokeStyle.DefaultMiterLimit;
        return new StrokeStyle(width, LineCap.Butt, join, miterLimit, [], 0);
    }
}
