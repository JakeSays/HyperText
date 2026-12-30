// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Styles;
using HyperText.Painting.Display;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// The properties of the rules between columns or between rows
internal sealed class GapRuleStyle
{
    private readonly ComputedStyle _style;
    private readonly GapValues _widths;

    // As in Chromium, only the gaps on this page count for a rule in the other direction that extends to this one.
    private readonly GapValues _crossingWidths;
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

    public GapRuleStyle(BoxFragment box, GridAxis axis, GapGeometry gaps)
    {
        _style = box.Style;
        var column = _style.Column;
        var lastGaps = axis is GridAxis.Rows
            ? FindLastGaps(box, gaps)
            : gaps;
        var count = lastGaps.GetValueCount(axis);
        var countHere = gaps.GetCount(axis);
        CssValueKeyword visibility;
        if (axis is GridAxis.Columns)
        {
            _crossingWidths = new GapValues(column.ColumnRuleWidth, countHere);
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
            _crossingWidths = new GapValues(column.RowRuleWidth, countHere);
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
        if (Break is CssValueKeyword.Normal)
        {
            Break = gaps.GetNormalBreak(axis);
        }
    }

    // The argument is the place in the lists of the style.
    public LayoutUnit GetWidth(int index)
    {
        return ToWidth(_widths.GetValue(index));
    }

    // The width for a rule in the other direction. The argument is the number of the gap on this page.
    public LayoutUnit GetCrossingWidth(int gap)
    {
        return ToWidth(_crossingWidths.GetValue(gap));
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

    // The gaps on the last page of the box that has any
    private static GapGeometry FindLastGaps(BoxFragment box, GapGeometry gaps)
    {
        var parts = ((LayoutBox)box.Node).GetParts();
        for (var i = parts.Length; i >= 1; i--)
        {
            if (parts[i - 1].Box.Gaps is { } lastGaps)
            {
                return lastGaps;
            }
        }

        return gaps;
    }

    private static LayoutUnit ToWidth(CssValue value)
    {
        return StyleLength.Create(value).ToLayoutUnit(LayoutUnit.Zero);
    }
}
