// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Collects the gaps between columns and between their rows, if the style contains rules for them.
internal sealed class ColumnGapCollector
{
    private readonly ColumnSizes _sizes;

    // The number of columns in the style, or null if only their width decides about it
    private readonly int? _definedCount;
    private readonly List<LayoutUnit> _columnCenters = [];
    private readonly List<ColumnRowGap> _rowGaps = [];
    private readonly List<int> _columnCounts = [];
    private LogicalOffset? _start;
    private int _largestCount;

    private bool IsAfterSpanner => _rowGaps is [.., { Kind: RowGapKind.SpannerStart }];

    public ColumnGapCollector(ColumnSizes sizes, int? definedCount)
    {
        _sizes = sizes;
        _definedCount = definedCount;
    }

    // The offset is that of the start of the gap.
    public void AddRowGap(LayoutUnit offset)
    {
        _rowGaps.Add(new ColumnRowGap(offset + (_sizes.RowGap / 2), RowGapKind.Row));
    }

    // Several elements with "column-span: all" after each other are like a single one.
    public void StartSpanner(LayoutUnit offset)
    {
        if (!IsAfterSpanner)
        {
            _rowGaps.Add(new ColumnRowGap(offset, RowGapKind.SpannerStart));
            _columnCounts.Add(ColumnGaps.SpannerRow);
        }
    }

    public void EndSpanner(LayoutUnit offset)
    {
        if (IsAfterSpanner)
        {
            _rowGaps.Add(new ColumnRowGap(offset, RowGapKind.SpannerEnd));
        }
    }

    public void AddColumns(List<PlacedColumn> columns)
    {
        _start ??= columns[0].Offset;
        for (var i = int.Max(_largestCount, 1); i < columns.Count; i++)
        {
            _columnCenters.Add(columns[i].Offset.Inline - (_sizes.ColumnGap / 2));
        }

        _largestCount = int.Max(_largestCount, columns.Count);
        if (_rowGaps is [.., { Kind: RowGapKind.Row } gap] && FindPreviousCount() is { } previousCount && previousCount != columns.Count)
        {
            _rowGaps[^1] = new ColumnRowGap(gap.Offset, previousCount, columns.Count);
        }

        _columnCounts.Add(columns.Count);
    }

    // The result is null for a single column. The last argument is the end of the last row if its
    // height is fixed, or null.
    public ColumnGaps? Create(BoxFragmentBuilder builder, int firstRowGap, LayoutUnit? rowEnd)
    {
        if (_start is not { } start)
        {
            return null;
        }

        AddMissingColumns(start);
        if (_columnCenters.Count == 0 && _rowGaps.Count == 0)
        {
            return null;
        }

        var inlineEnd = builder.Size.Inline - builder.Edges.InlineEnd;
        var blockEnd = builder.Size.Block - builder.ContentEdges.BlockEnd;
        if (_columnCenters.Count > 0)
        {
            inlineEnd = LayoutUnit.Max(inlineEnd, _columnCenters[^1]);
            blockEnd = rowEnd ?? blockEnd;
        }

        if (_rowGaps.Count > 0)
        {
            blockEnd = LayoutUnit.Max(blockEnd, _rowGaps[^1].Offset);
        }

        var content = new LogicalRect(start, new LogicalSize(inlineEnd - start.Inline, blockEnd - start.Block));
        return new ColumnGaps(
            content,
            [.. _columnCenters],
            [.. _rowGaps],
            [.. _columnCounts],
            _sizes.ColumnGap,
            _sizes.RowGap,
            _definedCount,
            firstRowGap);
    }

    private int? FindPreviousCount()
    {
        for (var i = _columnCounts.Count - 1; i >= 0; i--)
        {
            if (_columnCounts[i] is not ColumnGaps.SpannerRow)
            {
                return _columnCounts[i];
            }
        }

        return null;
    }

    // Rules can also be beside columns that the content does not fill.
    private void AddMissingColumns(LogicalOffset start)
    {
        for (var i = _largestCount; i < (_definedCount ?? 1); i++)
        {
            var offset = _columnCenters.Count == 0
                ? start.Inline
                : _columnCenters[^1] + (_sizes.ColumnGap / 2);
            _columnCenters.Add(offset + _sizes.InlineSize + _sizes.ColumnGap - (_sizes.ColumnGap / 2));
        }
    }
}
