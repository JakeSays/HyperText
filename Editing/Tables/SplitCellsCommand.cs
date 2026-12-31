using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Tables;

// Divides each selected cell into several ones. The content stays in the first of them. If the
// table does not have enough rows or columns at this place, it gets more of them, and all other
// cells there become larger.
internal sealed class SplitCellsCommand : ContentCommand
{
    // The numbers of rows and columns of the parts, or null for one part in each row and column
    // that a merged cell covers
    private readonly int? _rowCount;
    private readonly int? _columnCount;

    public SplitCellsCommand(int? rowCount, int? columnCount)
    {
        _rowCount = rowCount;
        _columnCount = columnCount;
    }

    protected override bool CanChange(EditSession session)
    {
        if (TableSelection.Find(session) is not { } selection)
        {
            return false;
        }

        var grid = new TableGrid(selection.Table);
        return selection.Cells.Exists(element => grid.FindCell(element) is { } cell && CountRows(cell) * CountColumns(cell) > 1);
    }

    protected override void Change(EditSession session)
    {
        if (TableSelection.Find(session) is not { } selection)
        {
            return;
        }

        foreach (var element in selection.Cells)
        {
            // The place of the cell can be another one after the last step.
            var grid = new TableGrid(selection.Table);
            if (grid.FindCell(element) is { } cell && CountRows(cell) * CountColumns(cell) > 1)
            {
                Split(session, grid, cell);
            }
        }
    }

    private static void AddRows(TableGrid grid, GridCell cell, int count)
    {
        const string HeightProperty = "height";
        if (count == 0)
        {
            return;
        }

        var last = cell.RowEnd - 1;
        foreach (var other in grid.Cells)
        {
            if (other.Row <= last && other.RowEnd > last)
            {
                other.SetRowCount(other.RowCount + count);
            }
        }

        var model = grid.Rows[last];
        for (var i = 0; i < count; i++)
        {
            // The old row already has the height that the user expects.
            var row = StructureEditor.CloneEmpty(model);
            row.RemoveAttribute(HtmlAttribute.Height);
            StyleText.Set(row, HeightProperty, null);
            model.Parent!.InsertBefore(row, model.NextSibling);
        }
    }

    // Divides the last column of the cell into several ones.
    private static void AddColumns(TableGrid grid, GridCell cell, int count)
    {
        if (count == 0)
        {
            return;
        }

        var last = cell.ColumnEnd - 1;
        var widths = ColumnWidths.Find(grid);
        foreach (var other in grid.Cells)
        {
            if (other.Column <= last && other.ColumnEnd > last)
            {
                other.SetColumnCount(other.ColumnCount + count);
            }
        }

        ColumnElements.Split(grid.Table, last, count + 1);
        if (widths is not null)
        {
            var total = widths.Sum();
            var width = widths[last] / (count + 1);
            widths[last] = width;
            widths.InsertRange(last, Enumerable.Repeat(width, count));
            ColumnWidths.Set(new TableGrid(grid.Table), widths, total);
        }
    }

    // Distributes the rows or columns of a cell to its parts. The first parts get the rest.
    private static List<int> Distribute(int count, int partCount)
    {
        var parts = new List<int>();
        for (var i = 0; i < partCount; i++)
        {
            var rest = i < count % partCount
                ? 1
                : 0;
            parts.Add((count / partCount) + rest);
        }

        return parts;
    }

    private int CountRows(GridCell cell)
    {
        return _rowCount ?? cell.RowCount;
    }

    private int CountColumns(GridCell cell)
    {
        return _columnCount ?? cell.ColumnCount;
    }

    private void Split(EditSession session, TableGrid grid, GridCell cell)
    {
        var rowCounts = Distribute(int.Max(cell.RowCount, CountRows(cell)), CountRows(cell));
        var columnCounts = Distribute(int.Max(cell.ColumnCount, CountColumns(cell)), CountColumns(cell));
        AddRows(grid, cell, rowCounts.Sum() - cell.RowCount);
        AddColumns(grid, cell, columnCounts.Sum() - cell.ColumnCount);

        // The cell covers the place of all parts now.
        var newGrid = new TableGrid(grid.Table);
        var whole = newGrid.FindCell(cell.Element)!;
        var factory = new CellFactory(session);
        var parts = new List<TableCellElement>();
        var row = whole.Row;
        foreach (var rowCount in rowCounts)
        {
            var next = newGrid.Cells.Find(other => other.Row == row && other.Column > whole.Column);
            foreach (var columnCount in columnCounts)
            {
                var part = cell.Element;
                if (parts.Count > 0)
                {
                    part = factory.Create(whole);
                    newGrid.Rows[row].InsertBefore(part, next?.Element);
                }

                parts.Add(part);
                GridCell.SetColumnCount(part, columnCount);
                GridCell.SetRowCount(part, rowCount);
            }

            row += rowCount;
        }

        SetWidths(session, parts, columnCounts, cell.ColumnCount);
    }

    // Each part gets its share of the old width. Columns that are new share the place of the last
    // old one.
    private static void SetWidths(EditSession session, List<TableCellElement> parts, List<int> columnCounts, int oldCount)
    {
        var shares = new List<double>();
        var newCount = columnCounts.Sum() - oldCount;
        for (var i = 0; i < columnCounts.Sum(); i++)
        {
            var partCount = i < oldCount - 1
                ? 1
                : newCount + 1;
            shares.Add(1.0 / (oldCount * partCount));
        }

        var index = 0;
        foreach (var part in parts)
        {
            var count = part.ColumnSpan;
            CellWidths.Scale(session.Tree, part, shares.GetRange(index, count).Sum());
            index = (index + count) % shares.Count;
        }
    }
}
