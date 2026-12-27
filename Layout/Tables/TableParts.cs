using System.Collections.Immutable;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Tables;

// What the painter needs to know about a table beyond its boxes.
internal sealed class TableParts
{
    // The table without its captions. Only this area has the borders and the background of the table.
    public LogicalRect GridRect { get; }

    public ImmutableArray<TableColumnLocation> Columns { get; }

    public ImmutableArray<TableColumnBox> ColumnBoxes { get; }

    // The height of the backgrounds of columns
    public LayoutUnit ColumnBlockSize { get; }

    public LogicalSize BorderSpacing { get; }

    // The shared borders of the cells, or null if each cell has borders of its own.
    public TableBorders? SharedBorders { get; }

    public TableParts(
        LogicalRect gridRect,
        ImmutableArray<TableColumnLocation> columns,
        ImmutableArray<TableColumnBox> columnBoxes,
        LayoutUnit columnBlockSize,
        LogicalSize borderSpacing,
        TableBorders? sharedBorders)
    {
        GridRect = gridRect;
        Columns = columns;
        ColumnBoxes = columnBoxes;
        ColumnBlockSize = columnBlockSize;
        BorderSpacing = borderSpacing;
        SharedBorders = sharedBorders;
    }
}
