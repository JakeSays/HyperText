// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The plan of a table for its sections, rows and cells. The table measures all cells first, and
// then lays them out with it.
internal sealed class TableConstraints
{
    public CssWritingDirection Direction { get; }

    public LogicalSize BorderSpacing { get; }

    public ImmutableArray<TableColumnLocation> Columns { get; }

    public ImmutableArray<TableSectionPlan> Sections { get; }

    public ImmutableArray<TableRowPlan> Rows { get; }

    public ImmutableArray<TableCellPlan> Cells { get; }

    // Whether the style defines a height for the table.
    public bool HasBlockSize { get; }

    public bool HasCollapsedBorders { get; }

    public TableConstraints(
        CssWritingDirection direction,
        LogicalSize borderSpacing,
        ImmutableArray<TableColumnLocation> columns,
        ImmutableArray<TableSectionPlan> sections,
        ImmutableArray<TableRowPlan> rows,
        ImmutableArray<TableCellPlan> cells,
        bool hasBlockSize,
        bool hasCollapsedBorders)
    {
        Direction = direction;
        BorderSpacing = borderSpacing;
        Columns = columns;
        Sections = sections;
        Rows = rows;
        Cells = cells;
        HasBlockSize = hasBlockSize;
        HasCollapsedBorders = hasCollapsedBorders;
    }

    // Whether a row of this plan and a row of another one have the same place and size for each
    // cell.
    public bool HasSameRow(TableConstraints other, int index, int otherIndex)
    {
        return (this == other && index == otherIndex) || (HasSameTable(other) && AreRowsEqual(other, index, otherIndex));
    }

    public bool HasSameSection(TableConstraints other, int index, int otherIndex)
    {
        if (this == other && index == otherIndex)
        {
            return true;
        }

        var section = Sections[index];
        var otherSection = other.Sections[otherIndex];
        if (!HasSameTable(other)
            || section.RowCount != otherSection.RowCount
            || (HasCollapsedBorders && section.StartRow != otherSection.StartRow))
        {
            return false;
        }

        for (var i = 0; i < section.RowCount; i++)
        {
            if (!AreRowsEqual(other, section.StartRow + i, otherSection.StartRow + i))
            {
                return false;
            }
        }

        return true;
    }

    private bool HasSameTable(TableConstraints other)
    {
        return Direction == other.Direction
            && BorderSpacing == other.BorderSpacing
            && HasBlockSize == other.HasBlockSize
            && HasCollapsedBorders == other.HasCollapsedBorders
            && Columns.AsSpan().SequenceEqual(other.Columns.AsSpan());
    }

    private bool AreRowsEqual(TableConstraints other, int index, int otherIndex)
    {
        var row = Rows[index];
        var otherRow = other.Rows[otherIndex];
        if (!row.HasSameSize(otherRow))
        {
            return false;
        }

        var cells = Cells.AsSpan(row.StartCell, row.CellCount);
        var otherCells = other.Cells.AsSpan(otherRow.StartCell, otherRow.CellCount);
        return cells.SequenceEqual(otherCells);
    }
}
