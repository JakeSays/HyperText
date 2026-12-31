// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;

namespace HyperText.Layout.Gaps;

// The gaps of an element with columns. Every gap between two columns goes through all rows, and the
// elements with "column-span: all" interrupt it.
internal sealed class ColumnGaps : GapGeometry
{
    // Stands for the number of columns where such an element is.
    public const int SpannerRow = -1;

    private readonly ImmutableArray<LayoutUnit> _columnCenters;
    private readonly ImmutableArray<ColumnRowGap> _rowGaps;

    // The number of columns in each row
    private readonly ImmutableArray<int> _columnCounts;
    private readonly LayoutUnit _columnGap;
    private readonly LayoutUnit _rowGap;

    // The number of columns in the style, or null if only their width decides about it
    private readonly int? _definedCount;

    // The number of the first gap between two rows on this page
    private readonly int _firstRowGap;

    // The number of gaps between two rows
    public int RowGapCount { get; }

    public override LogicalRect Content { get; }

    public override CssValueKeyword NormalVisibility => CssValueKeyword.Between;

    public override long CellCount => (long)(_columnCenters.Length + 1) * (_rowGaps.Length + 1);

    public ColumnGaps(
        LogicalRect content,
        ImmutableArray<LayoutUnit> columnCenters,
        ImmutableArray<ColumnRowGap> rowGaps,
        ImmutableArray<int> columnCounts,
        LayoutUnit columnGap,
        LayoutUnit rowGap,
        int? definedCount,
        int firstRowGap)
    {
        Content = content;
        _columnCenters = columnCenters;
        _rowGaps = rowGaps;
        _columnCounts = columnCounts;
        _columnGap = columnGap;
        _rowGap = rowGap;
        _definedCount = definedCount;
        _firstRowGap = firstRowGap;
        foreach (var gap in rowGaps)
        {
            RowGapCount += gap.Kind is RowGapKind.Row
                ? 1
                : 0;
        }
    }

    public override CssValueKeyword GetNormalBreak(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? CssValueKeyword.Intersection
            : CssValueKeyword.None;
    }

    public override int GetCount(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnCenters.Length
            : _rowGaps.Length;
    }

    public override bool CanHaveRule(GridAxis axis, int gap)
    {
        return axis is GridAxis.Columns || _rowGaps[gap].Kind is RowGapKind.Row;
    }

    public override LayoutUnit GetCenter(GridAxis axis, int gap)
    {
        return axis is GridAxis.Columns
            ? _columnCenters[gap]
            : _rowGaps[gap].Offset;
    }

    public override LayoutUnit GetCrossingSize(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _rowGap
            : _columnGap;
    }

    // The edges of the elements between the rows do not use up a value of the style.
    public override int GetValueIndex(GridAxis axis, int gap)
    {
        if (axis is GridAxis.Columns)
        {
            return gap;
        }

        var index = _firstRowGap;
        for (var i = 0; i < gap; i++)
        {
            if (_rowGaps[i].Kind is RowGapKind.Row)
            {
                index++;
            }
        }

        return index;
    }

    // Only the last page knows all of the rows.
    public override int GetValueCount(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnCenters.Length
            : _firstRowGap + RowGapCount;
    }

    public override GapState GetState(GridAxis axis, int gap, int part)
    {
        if (axis is GridAxis.Rows)
        {
            return _rowGaps[gap].GetState(part);
        }

        if (part >= _columnCounts.Length)
        {
            return GapState.None;
        }

        var count = _columnCounts[part];
        var columnAfter = gap + 1;
        if (count is not SpannerRow && columnAfter < count)
        {
            return GapState.None;
        }

        if (count is SpannerRow && (_definedCount is null || columnAfter < _definedCount))
        {
            return GapState.Blocked;
        }

        return columnAfter == count
            ? GapState.EmptyAfter
            : GapState.Empty;
    }

    public override void FindCrossings(GridAxis axis, int gap, List<GapCrossing> crossings)
    {
        if (axis is GridAxis.Rows)
        {
            crossings.Add(GapCrossing.CreateEdge(Content.Offset.Inline, GetState(axis, gap, 0)));
            for (var i = 0; i < _columnCenters.Length; i++)
            {
                // As in Chromium, "overlap-join" does not consider the width of the rules between
                // the columns.
                crossings.Add(GapCrossing.Create(_columnCenters[i], _columnGap, null, GetState(axis, gap, i + 1)));
            }

            crossings.Add(GapCrossing.CreateEdge(Content.InlineEnd));
            return;
        }

        crossings.Add(GapCrossing.CreateEdge(Content.Offset.Block, GetState(axis, gap, 0)));
        for (var i = 0; i < _rowGaps.Length; i++)
        {
            var state = GetState(axis, gap, i + 1);
            var crossing = _rowGaps[i].Kind is RowGapKind.Row
                ? GapCrossing.Create(_rowGaps[i].Offset, _rowGap, i, state)
                : GapCrossing.CreateEdge(_rowGaps[i].Offset, state);
            crossings.Add(crossing);
        }

        crossings.Add(GapCrossing.CreateEdge(Content.BlockEnd));
    }
}
