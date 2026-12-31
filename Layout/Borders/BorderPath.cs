// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Shapes;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Layout.Shapes;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Borders;

// The form of a border with the property "border-shape". It is a line along a single shape, or the
// area between two of them.
internal sealed class BorderPath
{
    private static readonly ImmutableArray<CssLogicalSide> SideOrder =
        [CssLogicalSide.BlockStart, CssLogicalSide.InlineStart, CssLogicalSide.BlockEnd, CssLogicalSide.InlineEnd];

    private readonly CssValue _outerShape;
    private readonly PaintRect _outerBox;

    // The outer edge of the area, or the middle of the line
    public PaintPath Outer { get; }

    // The inner edge of the area, or the middle of the line
    public PaintPath Inner { get; }

    public bool HasTwoShapes { get; }

    // The side of the usual border whose width and color apply to the whole line or area
    public BoxSide Side { get; }

    // The width of the line, or zero if the border is the area between two shapes
    public float LineWidth { get; }

    private BorderPath(ComputedStyle style, PhysicalRect rect)
    {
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
        Outer = BasicShapes.Create(_outerShape, _outerBox, style.EffectiveZoom);
        HasTwoShapes = outerBox != innerBox || !CssValue.AreEqual(_outerShape, innerShape);
        Inner = HasTwoShapes
            ? BasicShapes.Create(innerShape, FindBox(style, rect, innerBox), style.EffectiveZoom)
            : Outer;
        Side = FindSide(style);
        LineWidth = HasTwoShapes
            ? 0
            : GetWidth(style, Side);
    }

    public static bool Exists(ComputedStyle style)
    {
        return style.Border.BorderShape is not CssKeywordValue;
    }

    // The rectangle is that of the box with its border. The result is null if the box has a usual
    // border.
    public static BorderPath? Find(ComputedStyle style, PhysicalRect rect)
    {
        return Exists(style)
            ? new BorderPath(style, rect)
            : null;
    }

    // The smallest rectangle around the whole border
    public PaintRect FindBounds()
    {
        var bounds = Outer.FindTightBounds();
        return LineWidth == 0
            ? bounds
            : bounds.Unite(StrokeMeasurer.FindBounds(Outer, CreateStroke(LineWidth)));
    }

    // Everything inside of the inner edge of the border. The painter has a function of its own for
    // this, which keeps the curves.
    public PaintPath FindInside()
    {
        return LineWidth == 0
            ? Inner
            : AreaCutter.SubtractStroke(Inner, CreateStroke(LineWidth));
    }

    // Ellipses and round rectangles stay round at every distance from the outer path. The result is
    // null for all other shapes.
    public RoundedRect? ExpandRoundShape(float distance)
    {
        switch (_outerShape)
        {
            case CssEllipseValue:
                return RoundedRect.CreateEllipse(Outer.FindBounds().Expand(distance));
            case CssInsetValue inset:
                var shape = BasicShapes.CreateInset(inset, _outerBox);
                return new RoundedRect(shape.Rect.Expand(distance), shape.Radii.Expand(new EdgeWidths(distance)));
            default:
                return null;
        }
    }

    // The corners of a polygon stay sharp, even if they are very long then. Curves can have tiny
    // corners, which must not become long.
    public StrokeStyle CreateStroke(float width)
    {
        const float PolygonMiterLimit = 1e10f;
        var isPolygon = Outer.Commands.All(static command => command is PathCommand.Move or PathCommand.Line or PathCommand.Close);
        var join = _outerShape is CssPolygonValue { CornerRadius: not null }
            ? LineJoin.Round
            : LineJoin.Miter;
        var miterLimit = isPolygon
            ? PolygonMiterLimit
            : StrokeStyle.DefaultMiterLimit;
        return new StrokeStyle(width, LineCap.Butt, join, miterLimit, [], 0);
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

    // The size of the container is not known here, so percentages of margins and paddings do not
    // count.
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

    // The first side with a line counts.
    private static BoxSide FindSide(ComputedStyle style)
    {
        foreach (var logicalSide in SideOrder)
        {
            var side = Resolve(style, logicalSide);
            if (GetLineStyle(style, side) is not CssValueKeyword.None)
            {
                return side;
            }
        }

        return Resolve(style, SideOrder[0]);
    }

    private static BoxSide Resolve(ComputedStyle style, CssLogicalSide side)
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

    private static CssValueKeyword GetLineStyle(ComputedStyle style, BoxSide side)
    {
        return side switch
        {
            BoxSide.Top => style.Border.BorderTopStyle,
            BoxSide.Right => style.Border.BorderRightStyle,
            BoxSide.Bottom => style.Border.BorderBottomStyle,
            BoxSide.Left => style.Border.BorderLeftStyle,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    // The width in whole pixels
    private static int GetWidth(ComputedStyle style, BoxSide side)
    {
        if (GetLineStyle(style, side) is CssValueKeyword.None or CssValueKeyword.Hidden)
        {
            return 0;
        }

        var width = side switch
        {
            BoxSide.Top => style.Border.BorderTopWidth,
            BoxSide.Right => style.Border.BorderRightWidth,
            BoxSide.Bottom => style.Border.BorderBottomWidth,
            BoxSide.Left => style.Border.BorderLeftWidth,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
        return (int)width;
    }
}
