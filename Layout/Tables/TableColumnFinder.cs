// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Finds the columns of a table and how wide each of them can be.
internal sealed class TableColumnFinder
{
    private const float FullPercentage = 100;

    private readonly LayoutTable _table;
    private readonly bool _isFixedLayout;
    private readonly List<TableColumn> _columns;
    private readonly List<TableCellSize?> _cells = [];
    private readonly List<TableSpanningCell> _spanningCells = [];

    private TableColumnFinder(LayoutTable table)
    {
        _table = table;
        _isFixedLayout = table.IsFixedLayout;
        _columns = FindColumnElements(table.Grid, _isFixedLayout);
    }

    public static List<TableColumn> Find(LayoutTable table)
    {
        var finder = new TableColumnFinder(table);
        finder.MeasureCells();
        finder.AddCells();
        finder.LimitPercentages();
        return finder._columns;
    }

    // The number of columns that the elements for columns define. Empty ones at the end do not
    // count.
    public static int CountColumnElements(TableGrid grid, bool isFixedLayout)
    {
        var columns = FindColumnElements(grid, isFixedLayout);
        var count = columns.Count;
        while (count > 0 && columns[count - 1].IsMergeable)
        {
            count--;
        }

        return count;
    }

    // A cell over several columns does not create all of them, unless the table has "table-layout:
    // fixed".
    public static int FindColumnEnd(int column, int span, bool isFixedLayout)
    {
        return isFixedLayout
            ? column + span
            : column + 1;
    }

    private static List<TableColumn> FindColumnElements(TableGrid grid, bool isFixedLayout)
    {
        var columns = new List<TableColumn>();
        foreach (var element in grid.Columns)
        {
            if (!element.IsGroup || element.Children.Count == 0)
            {
                AddColumns(element, null);
                continue;
            }

            // Columns that lack a width have that of their group.
            var group = new TableColumn(element.Style, null, isFixedLayout);
            var defaultSize = isFixedLayout
                ? null
                : group.Maximum;
            foreach (var child in element.Children)
            {
                AddColumns((LayoutTableColumn)child, defaultSize);
            }
        }

        return columns;

        void AddColumns(LayoutTableColumn element, LayoutUnit? defaultSize)
        {
            var column = new TableColumn(element.Style, defaultSize, isFixedLayout);
            for (var i = 0; i < element.Span; i++)
            {
                columns.Add(column.Clone());
            }
        }
    }

    private void MeasureCells()
    {
        var row = 0;
        var isFirstRow = true;
        var sections = _table.Grid.Sections;
        for (var i = 0; i < sections.Count; i++)
        {
            var tracker = new TableColumnTracker();
            foreach (var child in sections[i].Children)
            {
                tracker.StartRow();
                foreach (var cell in ((LayoutTableRow)child).Children)
                {
                    tracker.SkipReservedColumns();
                    AddCell((LayoutTableCell)cell, row, tracker.Column, i, isFirstRow);
                    tracker.AddCell((LayoutTableCell)cell);
                }

                tracker.EndRow();
                row++;
                isFirstRow = false;
            }
        }
    }

    private void AddCell(LayoutTableCell cell, int row, int column, int section, bool isFirstRow)
    {
        var end = FindColumnEnd(column, cell.ColumnSpan, _isFixedLayout);
        while (_cells.Count < end)
        {
            _cells.Add(null);
        }

        // Only the first row counts for a table with a fixed layout.
        if (_isFixedLayout && !isFirstRow)
        {
            return;
        }

        var borders = _table.Borders.GetCellBorders(cell, row, column, section);
        var size = TableCellSize.Measure(cell, _table.Style, _isFixedLayout, borders);
        if (cell.ColumnSpan > 1)
        {
            _spanningCells.Add(new TableSpanningCell(size, column, cell.ColumnSpan));
            return;
        }

        _cells[column] = _cells[column]?.Encompass(size) ?? size;
    }

    private void AddCells()
    {
        while (_columns.Count < _cells.Count)
        {
            _columns.Add(new TableColumn(_isFixedLayout));
        }

        // Empty columns at the end disappear.
        while (_columns.Count > _cells.Count && _columns[^1].IsMergeable)
        {
            _columns.RemoveAt(_columns.Count - 1);
        }

        foreach (var cell in _spanningCells)
        {
            EnsureUsableColumn(cell);
        }

        for (var i = 0; i < _cells.Count; i++)
        {
            if (_cells[i] is { } size)
            {
                _columns[i].Encompass(size);
            }
        }

        // Cells over fewer columns come first. The order of cells with the same place does not
        // change.
        var order = 0;
        var sortedCells = new List<OrderedCell>(_spanningCells.Count);
        foreach (var cell in _spanningCells)
        {
            sortedCells.Add(new OrderedCell(cell, order));
            order++;
        }

        sortedCells.Sort();
        var spacing = _table.BorderSpacing.Inline;
        foreach (var item in sortedCells)
        {
            if (_isFixedLayout)
            {
                TableColumnSpans.DistributeFixed(item.Cell, spacing, _columns);
            }
            else
            {
                TableColumnSpans.Distribute(item.Cell, spacing, _columns);
            }
        }
    }

    // At least one of the columns that a cell spans has to become wider for it.
    private void EnsureUsableColumn(TableSpanningCell cell)
    {
        var end = Math.Min(cell.StartColumn + cell.Span, _columns.Count);
        for (var i = cell.StartColumn; i < end; i++)
        {
            if (!_columns[i].IsCollapsed)
            {
                _columns[i].IsMergeable = false;
                return;
            }
        }

        _columns[cell.StartColumn].IsMergeable = false;
    }

    // All percentages together are not more than 100.
    private void LimitPercentages()
    {
        var total = 0f;
        foreach (var column in _columns)
        {
            if (column.Percentage is { } percentage)
            {
                if (!_isFixedLayout && percentage + total > FullPercentage)
                {
                    column.Percentage = FullPercentage - total;
                }

                total += column.Percentage.Value;
            }

            column.DefineSizes();
        }

        if (!_isFixedLayout || total <= FullPercentage)
        {
            return;
        }

        foreach (var column in _columns)
        {
            column.Percentage = column.Percentage * FullPercentage / total;
        }
    }

    private readonly struct OrderedCell : IComparable<OrderedCell>
    {
        private readonly int _order;

        public TableSpanningCell Cell { get; }

        public OrderedCell(TableSpanningCell cell, int order)
        {
            Cell = cell;
            _order = order;
        }

        public int CompareTo(OrderedCell other)
        {
            return (Cell.Span, Cell.StartColumn, _order).CompareTo((other.Cell.Span, other.Cell.StartColumn, other._order));
        }
    }
}
