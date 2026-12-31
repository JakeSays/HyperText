// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Tables;

// The borders of a table and its cells. With "border-collapse: collapse", neighbors share one
// border, and the class finds out whose border it is.
//
// The edges are in rows. Each row has two entries for a column: the edge at the start of the cell,
// and the edge above it.
internal sealed class TableBorders
{
    private readonly CssWritingDirection _direction;
    private readonly List<TableSectionPlan> _sections = [];
    private TableEdge[] _edges = [];
    private int _columnCount;
    private int _rowCount;

    public bool IsCollapsed { get; }

    // The border of the table itself. Half of a shared border belongs to the table.
    public BoxStrut TableBorder { get; private set; }

    public int EdgesPerRow { get; private set; }

    public int EdgeCount => _edges.Length;

    private TableBorders(LayoutTable table)
    {
        _direction = table.Style.Direction;
        IsCollapsed = table.HasCollapsedBorders;
        TableBorder = BoxEdges.ComputeBorders(table.Style);
    }

    public static TableBorders Create(LayoutTable table)
    {
        var borders = new TableBorders(table);
        if (borders.IsCollapsed)
        {
            borders.Collapse(table);
        }

        return borders;
    }

    public TableEdge GetEdge(int index)
    {
        return index >= 0 && index < _edges.Length
            ? _edges[index]
            : default;
    }

    // The borders of a cell in the direction of the table. Chromium does not convert the borders of
    // a single cell, so the left and the right one change their places if the cell has another
    // direction.
    public BoxStrut GetCellBorders(LayoutTableCell cell, int row, int column, int section)
    {
        return IsCollapsed
            ? GetSharedBorders(row, column, ClampRowSpan(section, row, cell.RowSpan), ClampColumnSpan(column, cell.ColumnSpan))
            : cell.Style.Direction.ToLogical(cell.Style.Borders);
    }

    // Adds the borders of all boxes, from the innermost to the outermost. The first one wins if two
    // borders are equal.
    private void Collapse(LayoutTable table)
    {
        var grid = table.Grid;
        var isFixed = table.IsFixedLayout;
        _columnCount = TableColumnFinder.CountColumnElements(grid, isFixed);
        foreach (var section in grid.Sections)
        {
            _sections.Add(new TableSectionPlan(_rowCount, section.Children.Count));
            _rowCount += section.Children.Count;
            VisitCells(section, AddColumns);
        }

        var order = 0;
        var sectionIndex = 0;
        foreach (var section in grid.Sections)
        {
            VisitCells(section, AddCell);
            sectionIndex++;
        }

        var tableRow = 0;
        foreach (var section in grid.Sections)
        {
            foreach (var child in section.Children)
            {
                order++;
                Add(child.Style, tableRow, 0, 1, _columnCount, order);
                tableRow++;
            }
        }

        for (var i = 0; i < grid.Sections.Count; i++)
        {
            order++;
            Add(grid.Sections[i].Style, _sections[i].StartRow, 0, _sections[i].RowCount, _columnCount, order);
        }

        order++;
        grid.VisitColumns(_columnCount, AddColumn);
        order++;
        grid.VisitColumns(_columnCount, AddColumnGroup);
        order++;
        Add(table.Style, 0, 0, _rowCount, _columnCount, order);
        TableBorder = GetSharedBorders(0, 0, _rowCount, _columnCount);
        return;

        void AddColumns(LayoutTableCell cell, int cellRow, int column)
        {
            _columnCount = Math.Max(_columnCount, TableColumnFinder.FindColumnEnd(column, cell.ColumnSpan, isFixed));
        }

        void AddCell(LayoutTableCell cell, int cellRow, int column)
        {
            order++;
            var startRow = _sections[sectionIndex].StartRow + cellRow;
            Add(
                cell.Style,
                startRow,
                column,
                ClampRowSpan(sectionIndex, startRow, cell.RowSpan),
                ClampColumnSpan(column, cell.ColumnSpan),
                order,
                true);
        }

        void AddColumn(LayoutTableColumn column, int start, int span)
        {
            if (column.IsGroup)
            {
                return;
            }

            for (var i = start; i < start + span; i++)
            {
                Add(column.Style, 0, i, _rowCount, 1, order);
            }
        }

        void AddColumnGroup(LayoutTableColumn column, int start, int span)
        {
            if (column.IsGroup)
            {
                Add(column.Style, 0, start, _rowCount, span, order);
            }
        }
    }

    // The visitor gets the row in the section and the column of each cell.
    private static void VisitCells(LayoutTableSection section, Action<LayoutTableCell, int, int> visit)
    {
        var tracker = new TableColumnTracker();
        for (var i = 0; i < section.Children.Count; i++)
        {
            tracker.StartRow();
            foreach (var child in ((LayoutTableRow)section.Children[i]).Children)
            {
                var cell = (LayoutTableCell)child;
                tracker.SkipReservedColumns();
                visit(cell, i, tracker.Column);
                tracker.AddCell(cell);
            }

            tracker.EndRow();
        }
    }

    private int ClampColumnSpan(int column, int span)
    {
        return Math.Min(span, _columnCount - column);
    }

    private int ClampRowSpan(int section, int row, int span)
    {
        return span <= 1
            ? span
            : Math.Min(span, _sections[section].RowCount - (row - _sections[section].StartRow));
    }

    // Half of each shared border belongs to the box.
    private BoxStrut GetSharedBorders(int row, int column, int rowSpan, int columnSpan)
    {
        var borders = default(BoxStrut);
        if (column * 2 >= EdgesPerRow || row >= _edges.Length / EdgesPerRow)
        {
            return borders;
        }

        for (var i = 0; i < rowSpan; i++)
        {
            var start = ((row + i) * EdgesPerRow) + (column * 2);
            borders.InlineStart = LayoutUnit.Max(borders.InlineStart, GetVisibleWidth(start));
            borders.InlineEnd = LayoutUnit.Max(borders.InlineEnd, GetVisibleWidth(start + (columnSpan * 2)));
        }

        for (var i = 0; i < columnSpan; i++)
        {
            var offset = ((column + i) * 2) + 1;
            if (offset >= EdgesPerRow)
            {
                break;
            }

            var start = (row * EdgesPerRow) + offset;
            borders.BlockStart = LayoutUnit.Max(borders.BlockStart, GetVisibleWidth(start));
            borders.BlockEnd = LayoutUnit.Max(borders.BlockEnd, GetVisibleWidth(start + (rowSpan * EdgesPerRow)));
        }

        return new BoxStrut(borders.InlineStart / 2, borders.InlineEnd / 2, borders.BlockStart / 2, borders.BlockEnd / 2);
    }

    private LayoutUnit GetVisibleWidth(int index)
    {
        var edge = GetEdge(index);
        return edge.IsVisible
            ? edge.Width
            : LayoutUnit.Zero;
    }

    private void Add(ComputedStyle style, int row, int column, int rowSpan, int columnSpan, int order, bool isCell = false)
    {
        if (rowSpan == 0 || columnSpan == 0)
        {
            return;
        }

        var hidesInnerEdges = isCell && (rowSpan > 1 || columnSpan > 1);
        var hasInlineStart = HasLine(style, CssLogicalSide.InlineStart);
        var hasInlineEnd = HasLine(style, CssLogicalSide.InlineEnd);
        var hasBlockStart = HasLine(style, CssLogicalSide.BlockStart);
        var hasBlockEnd = HasLine(style, CssLogicalSide.BlockEnd);
        if (!hidesInnerEdges && !hasInlineStart && !hasInlineEnd && !hasBlockStart && !hasBlockEnd)
        {
            return;
        }

        var lastColumn = hidesInnerEdges || hasInlineEnd || hasBlockStart || hasBlockEnd
            ? column + columnSpan - 1
            : column;
        var lastRow = hidesInnerEdges || hasInlineStart || hasInlineEnd || hasBlockEnd
            ? row + rowSpan - 1
            : row;
        EnsureEdges(lastRow, lastColumn);
        var start = (row * EdgesPerRow) + (column * 2);
        var end = start + (columnSpan * 2);
        AddLine(style, FindSide(CssLogicalSide.BlockStart), start + 1, 2, columnSpan, order);
        AddLine(style, FindSide(CssLogicalSide.BlockEnd), start + 1 + (rowSpan * EdgesPerRow), 2, columnSpan, order);
        AddLine(style, FindSide(CssLogicalSide.InlineStart), start, EdgesPerRow, rowSpan, order);
        AddLine(style, FindSide(CssLogicalSide.InlineEnd), end, EdgesPerRow, rowSpan, order);
        if (hidesInnerEdges)
        {
            HideInnerEdges(row, column, rowSpan, columnSpan);
        }
    }

    private TableEdgeSide FindSide(CssLogicalSide side)
    {
        return _direction.Resolve(side) switch
        {
            CssLogicalSide.Top => TableEdgeSide.Top,
            CssLogicalSide.Right => TableEdgeSide.Right,
            CssLogicalSide.Bottom => TableEdgeSide.Bottom,
            CssLogicalSide.Left => TableEdgeSide.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    private void AddLine(ComputedStyle style, TableEdgeSide side, int start, int step, int count, int order)
    {
        if (TableEdge.FindLineStyle(style, side) is CssValueKeyword.None)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            var index = start + (i * step);
            if (_edges[index].IsWeakerThan(style, side))
            {
                _edges[index] = new TableEdge(style, side, order);
            }
        }
    }

    // Borders of rows and columns do not go through a cell.
    private void HideInnerEdges(int row, int column, int rowSpan, int columnSpan)
    {
        for (var i = row; i < row + rowSpan; i++)
        {
            for (var k = column + 1; k < column + columnSpan; k++)
            {
                HideEdge((i * EdgesPerRow) + (k * 2));
            }
        }

        for (var i = row + 1; i < row + rowSpan; i++)
        {
            for (var k = column; k < column + columnSpan; k++)
            {
                HideEdge((i * EdgesPerRow) + (k * 2) + 1);
            }
        }
    }

    private void HideEdge(int index)
    {
        if (_edges[index].Style is null)
        {
            _edges[index] = new TableEdge(null, TableEdgeSide.Hidden, 0);
        }
    }

    // One more row and column are necessary for the edges at the end. The size matters for the
    // result: if a table only has a border at its start, Chromium does not add a column for the
    // end, and finds the border of the next row there.
    private void EnsureEdges(int lastRow, int lastColumn)
    {
        var edgesPerRow = Math.Max((lastColumn + 2) * 2, EdgesPerRow);
        var rowCount = EdgesPerRow == 0
            ? 1
            : _edges.Length / EdgesPerRow;
        var newRowCount = Math.Max(rowCount, lastRow + 2);
        if (edgesPerRow == EdgesPerRow)
        {
            if (newRowCount > rowCount)
            {
                Array.Resize(ref _edges, newRowCount * edgesPerRow);
            }

            return;
        }

        var edges = new TableEdge[newRowCount * edgesPerRow];
        for (var i = 0; i < _edges.Length; i += EdgesPerRow)
        {
            Array.Copy(_edges, i, edges, i / EdgesPerRow * edgesPerRow, EdgesPerRow);
        }

        _edges = edges;
        EdgesPerRow = edgesPerRow;
    }

    private bool HasLine(ComputedStyle style, CssLogicalSide side)
    {
        return TableEdge.FindLineStyle(style, FindSide(side)) is not CssValueKeyword.None;
    }
}
