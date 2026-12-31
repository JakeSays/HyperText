using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// What the painter needs to know about a table beyond its boxes.
internal sealed class TableParts
{
    // The table between its captions. Only this area has the borders and the background of the
    // table.
    public LogicalRect GridRect { get; }

    public ImmutableArray<TableColumnLocation> Columns { get; }

    public ImmutableArray<TableColumnBox> ColumnBoxes { get; }

    // The shared borders of the cells, or null if each cell has borders of its own.
    public TableBorders? SharedBorders { get; }

    public TableParts(LayoutTable table, LogicalRect gridRect, ImmutableArray<TableColumnLocation> columns)
    {
        GridRect = gridRect;
        Columns = columns;
        ColumnBoxes = CreateColumnBoxes(table.Grid, columns);
        SharedBorders = table.Borders.IsCollapsed
            ? table.Borders
            : null;
    }

    // The groups come before the columns in them, because their background is behind.
    private static ImmutableArray<TableColumnBox> CreateColumnBoxes(TableGrid grid, ImmutableArray<TableColumnLocation> columns)
    {
        if (grid.Columns.Count == 0 || columns.IsEmpty)
        {
            return [];
        }

        var boxes = new List<TableColumnBox>();
        grid.VisitColumns(columns.Length, Add);
        boxes.Sort(static (left, right) => left.StartColumn == right.StartColumn
            ? right.Column.IsGroup.CompareTo(left.Column.IsGroup)
            : left.StartColumn.CompareTo(right.StartColumn));
        return [.. boxes];

        void Add(LayoutTableColumn column, int start, int span)
        {
            if (span == 0)
            {
                return;
            }

            var end = columns[start + span - 1];
            var size = end.Offset + end.Size - columns[start].Offset;
            boxes.Add(new TableColumnBox(column, start, span, columns[start].Offset - columns[0].Offset, size));
        }
    }
}
