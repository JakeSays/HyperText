// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Tables;

// Finds the smallest height of each row, by a layout of all cells.
internal sealed class TableMeasurement
{
    private const float FullPercentage = 100;

    private readonly LayoutTable _table;
    private readonly ImmutableArray<TableColumnLocation> _columns;
    private readonly LayoutUnit _percentageInlineSize;
    private readonly bool _hasBlockSize;

    public List<TableSectionSize> Sections { get; } = [];

    public List<TableRowSize> Rows { get; } = [];

    public List<TableCellMeasurement> Cells { get; } = [];

    // The sum over all sections
    public LayoutUnit MinimumBlockSize { get; private set; }

    public TableMeasurement(LayoutTable table, ImmutableArray<TableColumnLocation> columns, LayoutUnit percentageInlineSize)
    {
        _table = table;
        _columns = columns;
        _percentageInlineSize = percentageInlineSize;
        _hasBlockSize = !table.Style.LogicalHeight.IsAuto;
        var grid = table.Grid;
        for (var i = 0; i < grid.Sections.Count; i++)
        {
            Measure(grid.Sections[i], i, grid.IsBody(grid.Sections[i]));
            MinimumBlockSize += Sections[^1].BlockSize;
        }
    }

    private void Measure(LayoutTableSection section, int sectionIndex, bool isBody)
    {
        var startRow = Rows.Count;
        var spacing = _table.BorderSpacing.Block;
        var spans = new List<TableRowSpan>();
        var tracker = new TableColumnTracker();
        var isCollapsed = section.Style.Text.Visibility is CssValueKeyword.Collapse;
        var totalPercentage = 0f;
        var blockSize = LayoutUnit.Zero;
        for (var i = 0; i < section.Children.Count; i++)
        {
            tracker.StartRow();
            var row = MeasureRow((LayoutTableRow)section.Children[i], sectionIndex, section.Children.Count - i, isCollapsed, tracker, spans);
            tracker.EndRow();
            if (row.Percentage is { } percentage)
            {
                row.Percentage = Math.Min(FullPercentage - totalPercentage, percentage);
                totalPercentage += row.Percentage.Value;
            }

            Rows.Add(row);
            blockSize += row.BlockSize;
        }

        TableRowSizes.DistributeSpans(spans, spacing, Rows);
        blockSize += spacing * Math.Max(section.Children.Count - 1, 0);
        if (section.Style.LogicalHeight is { IsPixels: true } height)
        {
            var styledSize = LayoutUnit.FromPixels(height.Number);
            if (styledSize > blockSize)
            {
                TableRowSizes.Distribute(CollectionsMarshal.AsSpan(Rows)[startRow..], styledSize, false, spacing, styledSize);
                blockSize = styledSize;
            }
        }

        Sections.Add(new TableSectionSize(section, startRow, blockSize, isBody));
    }

    private TableRowSize MeasureRow(
        LayoutTableRow row,
        int section,
        int remainingRowCount,
        bool isSectionCollapsed,
        TableColumnTracker tracker,
        List<TableRowSpan> spans)
    {
        var rowIndex = Rows.Count;
        var startCell = Cells.Count;
        var baseline = default(TableRowBaseline);
        var blockSize = LayoutUnit.Zero;
        float? percentage = null;
        var isConstrained = false;
        var hasSpanStart = false;
        foreach (var child in row.Children)
        {
            var cell = (LayoutTableCell)child;
            tracker.SkipReservedColumns();
            var rowSpan = Math.Min(cell.RowSpan, remainingRowCount);
            var measurement = MeasureCell(cell, rowIndex, tracker.Column, section, rowSpan, ref baseline);
            tracker.AddCell(cell);
            Cells.Add(measurement);
            var height = _table.Style.Direction.IsParallelTo(cell.Style.Direction)
                ? cell.Style.LogicalHeight
                : cell.Style.LogicalWidth;
            var cellSize = measurement.MinimumBlockSize;
            if (height.IsPixels)
            {
                cellSize = LayoutUnit.Max(cellSize, GetStyledBlockSize(cell.Style, height, measurement.Borders));
            }

            if (rowSpan > 1)
            {
                hasSpanStart = true;
                spans.Add(new TableRowSpan(rowIndex, rowSpan, cellSize));
                continue;
            }

            if (height.Kind is StyleLengthKind.Percentage)
            {
                percentage = Math.Max(percentage ?? 0, height.Percentage);
                isConstrained = true;
            }

            isConstrained |= height.IsPixels;
            blockSize = LayoutUnit.Max(blockSize, cellSize);
        }

        var rowHeight = row.Style.LogicalHeight;
        if (rowHeight.Kind is StyleLengthKind.Percentage)
        {
            isConstrained = true;
            percentage = Math.Max(percentage ?? 0, rowHeight.Percentage);
        }
        else if (rowHeight.IsPixels)
        {
            isConstrained = true;
            blockSize = LayoutUnit.Max(blockSize, LayoutUnit.FromPixels(rowHeight.Number));
        }

        blockSize = baseline.ExtendRow(blockSize);
        LayoutUnit? rowBaseline = baseline.DependsOnPercentages
            ? null
            : baseline.GetBaseline(blockSize);
        return new TableRowSize(
            blockSize,
            startCell,
            Cells.Count - startCell,
            rowBaseline,
            percentage,
            isConstrained,
            hasSpanStart,
            isSectionCollapsed || row.Style.Text.Visibility is CssValueKeyword.Collapse);
    }

    private TableCellMeasurement MeasureCell(LayoutTableCell cell, int row, int column, int section, int rowSpan, ref TableRowBaseline baseline)
    {
        var tableStyle = _table.Style;
        var borders = _table.Borders.GetCellBorders(cell, row, column, section);
        var space = TableCellSpaces.Create(
            cell,
            tableStyle,
            borders,
            _columns,
            column,
            LayoutUnit.Indefinite,
            _percentageInlineSize,
            null,
            true,
            _hasBlockSize,
            true);
        var result = cell.Layout(space);
        baseline.Add(result.Box, tableStyle.Direction, rowSpan > 1, result.HasPercentageDescendant);
        var height = tableStyle.Direction.IsParallelTo(cell.Style.Direction)
            ? cell.Style.LogicalHeight
            : cell.Style.LogicalWidth;
        return new TableCellMeasurement(
            result.Fragment.GetSize(tableStyle.Direction).Block,
            borders,
            column,
            rowSpan,
            height.IsPixels,
            result.HasPercentageDescendant);
    }

    // In old documents, the height of a cell always contains its borders and paddings.
    private LayoutUnit GetStyledBlockSize(ComputedStyle style, StyleLength height, BoxStrut borders)
    {
        var padding = _table.Style.Direction.ToLogical(style.Direction.ToPhysical(BoxEdges.ComputePadding(style, _percentageInlineSize)));
        var edges = (borders + padding).BlockSum;
        var size = LayoutUnit.FromPixels(height.Number);
        return style.IsBorderBox || _table.Tree.IsQuirksMode
            ? LayoutUnit.Max(size, edges)
            : size + edges;
    }
}
