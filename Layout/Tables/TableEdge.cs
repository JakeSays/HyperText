// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Tables;

// A border between two cells, for "border-collapse: collapse". It comes from one side of a cell,
// row, column, section or table.
internal readonly struct TableEdge
{
    // The style of the box that wins, or null if a border is missing here.
    public ComputedStyle? Style { get; }

    public TableEdgeSide Side { get; }

    // The rank of the box in the order in which boxes were compared. The painter needs it where
    // edges meet.
    public int BoxOrder { get; }

    // The border "inset" looks like "ridge" between cells, and "outset" like "groove".
    public CssValueKeyword LineStyle => Style is null
        ? CssValueKeyword.None
        : FindLineStyle(Style, Side);

    public LayoutUnit Width => Style is null
        ? LayoutUnit.Zero
        : FindWidth(Style, Side);

    public bool IsVisible => LineStyle is not CssValueKeyword.None and not CssValueKeyword.Hidden && !Width.IsZero;

    // The color of a border that exists
    public CssColor Color
    {
        get
        {
            var style = Style!;
            var color = Side switch
            {
                TableEdgeSide.Top => style.Border.BorderTopColor,
                TableEdgeSide.Right => style.Border.BorderRightColor,
                TableEdgeSide.Bottom => style.Border.BorderBottomColor,
                TableEdgeSide.Left => style.Border.BorderLeftColor,
                TableEdgeSide.Hidden => throw new InvalidOperationException("A hidden border does not have a color."),
                _ => throw new InvalidOperationException("The side is not defined."),
            };
            return style.Resolve(color);
        }
    }

    public TableEdge(ComputedStyle? style, TableEdgeSide side, int boxOrder)
    {
        Style = style;
        Side = side;
        BoxOrder = boxOrder;
    }

    public static CssValueKeyword FindLineStyle(ComputedStyle style, TableEdgeSide side)
    {
        var lineStyle = side switch
        {
            TableEdgeSide.Top => style.Border.BorderTopStyle,
            TableEdgeSide.Right => style.Border.BorderRightStyle,
            TableEdgeSide.Bottom => style.Border.BorderBottomStyle,
            TableEdgeSide.Left => style.Border.BorderLeftStyle,
            TableEdgeSide.Hidden => CssValueKeyword.None,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
        return lineStyle switch
        {
            CssValueKeyword.Outset => CssValueKeyword.Groove,
            CssValueKeyword.Inset => CssValueKeyword.Ridge,
            _ => lineStyle,
        };
    }

    // Whether the border of another box wins against this one: the wider one, and then the one with
    // the stronger style.
    public bool IsWeakerThan(ComputedStyle style, TableEdgeSide side)
    {
        if (Side is TableEdgeSide.Hidden)
        {
            return false;
        }

        var lineStyle = FindLineStyle(style, side);
        if (Style is null || lineStyle is CssValueKeyword.Hidden)
        {
            return true;
        }

        if (LineStyle is CssValueKeyword.Hidden)
        {
            return false;
        }

        var width = FindWidth(style, side);
        return width == Width
            ? GetRank(lineStyle) > GetRank(LineStyle)
            : width > Width;
    }

    private static LayoutUnit FindWidth(ComputedStyle style, TableEdgeSide side)
    {
        return side switch
        {
            TableEdgeSide.Top => style.Borders.Top,
            TableEdgeSide.Right => style.Borders.Right,
            TableEdgeSide.Bottom => style.Borders.Bottom,
            TableEdgeSide.Left => style.Borders.Left,
            TableEdgeSide.Hidden => LayoutUnit.Zero,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    private static int GetRank(CssValueKeyword lineStyle)
    {
        return lineStyle switch
        {
            CssValueKeyword.None => 0,
            CssValueKeyword.Hidden => 1,
            CssValueKeyword.Groove => 2,
            CssValueKeyword.Ridge => 3,
            CssValueKeyword.Dotted => 4,
            CssValueKeyword.Dashed => 5,
            CssValueKeyword.Solid => 6,
            CssValueKeyword.Double => 7,
            _ => throw new ArgumentOutOfRangeException(nameof(lineStyle), lineStyle, "The border style is not defined."),
        };
    }
}
