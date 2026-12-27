// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Gaps;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;
using Std.Html.Layout.Styles;
using Std.Html.Painting.Display;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Boxes;

// The properties of the rules between columns or between rows
internal sealed class GapRuleStyle
{
    private readonly ComputedStyle _style;
    private readonly GapValues _widths;
    private readonly GapValues _lineStyles;
    private readonly GapValues _colors;

    // Where a rule ends: at every crossing, only beside items that cover the gap, or never
    public CssValueKeyword Break { get; }

    // Which parts of the gaps have a rule: those between two items, those beside an item, or all of them
    public CssValueKeyword Visibility { get; }

    // The distances from the edge of the content
    public StyleLength CapStart { get; }

    public StyleLength CapEnd { get; }

    // The distances from the gaps that cross
    public StyleLength JunctionStart { get; }

    public StyleLength JunctionEnd { get; }

    public GapRuleStyle(ComputedStyle style, GridAxis axis, GapGeometry gaps)
    {
        _style = style;
        var column = style.Column;
        var count = gaps.GetCount(axis);
        CssValueKeyword visibility;
        if (axis is GridAxis.Columns)
        {
            _widths = new GapValues(column.ColumnRuleWidth, count);
            _lineStyles = new GapValues(column.ColumnRuleStyle, count);
            _colors = new GapValues(column.ColumnRuleColor, count);
            Break = column.ColumnRuleBreak;
            visibility = column.ColumnRuleVisibilityItems;
            CapStart = StyleLength.Create(column.ColumnRuleInsetCapStart);
            CapEnd = StyleLength.Create(column.ColumnRuleInsetCapEnd);
            JunctionStart = StyleLength.Create(column.ColumnRuleInsetJunctionStart);
            JunctionEnd = StyleLength.Create(column.ColumnRuleInsetJunctionEnd);
        }
        else
        {
            _widths = new GapValues(column.RowRuleWidth, count);
            _lineStyles = new GapValues(column.RowRuleStyle, count);
            _colors = new GapValues(column.RowRuleColor, count);
            Break = column.RowRuleBreak;
            visibility = column.RowRuleVisibilityItems;
            CapStart = StyleLength.Create(column.RowRuleInsetCapStart);
            CapEnd = StyleLength.Create(column.RowRuleInsetCapEnd);
            JunctionStart = StyleLength.Create(column.RowRuleInsetJunctionStart);
            JunctionEnd = StyleLength.Create(column.RowRuleInsetJunctionEnd);
        }

        Visibility = visibility is CssValueKeyword.Normal
            ? gaps.NormalVisibility
            : visibility;
    }

    // The argument is the place in the lists of the style.
    public LayoutUnit GetWidth(int index)
    {
        return ToWidth(_widths.GetValue(index));
    }

    // As with the shared borders of a table, the line belongs to both sides.
    public CssValueKeyword GetLineStyle(int index)
    {
        return ((CssKeywordValue)_lineStyles.GetValue(index)).Keyword switch
        {
            CssValueKeyword.Inset => CssValueKeyword.Ridge,
            CssValueKeyword.Outset => CssValueKeyword.Groove,
            var lineStyle => lineStyle,
        };
    }

    public PaintColor GetColor(int index)
    {
        return PaintColor.Create(_style.Resolve(new StyleColor(_colors.GetValue(index))));
    }

    public LayoutUnit FindLargestWidth()
    {
        var largest = LayoutUnit.Zero;
        foreach (var value in _widths.FindDistinctValues())
        {
            largest = LayoutUnit.Max(largest, ToWidth(value));
        }

        return largest;
    }

    // How far the rules can extend beyond the places where they end. The argument is the size of the gaps that cross.
    public LayoutUnit FindLargestOutset(LayoutUnit crossingSize)
    {
        var smallestInset = LayoutUnit.Zero;
        ReadOnlySpan<StyleLength> insets = [CapStart, CapEnd, JunctionStart, JunctionEnd];
        foreach (var inset in insets)
        {
            if (!inset.IsKeyword)
            {
                smallestInset = LayoutUnit.Min(smallestInset, inset.ToLayoutUnit(crossingSize));
            }
        }

        return -smallestInset;
    }

    private static LayoutUnit ToWidth(CssValue value)
    {
        return StyleLength.Create(value).ToLayoutUnit(LayoutUnit.Zero);
    }
}
