using System.Linq;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Editing.Commands;
using Std.Html.Editing.Content;

namespace Std.Html.Editing.Tables;

// Adds and deletes rows and columns. Cells that cover several of them become larger or smaller.
internal sealed class TableEditor
{
    private readonly EditSession _session;
    private readonly TableGrid _grid;

    // The selected part of the table
    private readonly int _firstRow;
    private readonly int _lastRow;
    private readonly int _firstColumn;
    private readonly int _lastColumn;

    // The places of the first and the last selected cell among all cells
    private readonly int _firstCell;
    private readonly int _lastCell;

    public TableEditor(EditSession session, TableSelection selection)
    {
        _session = session;
        _grid = new TableGrid(selection.Table);
        var cells = _grid.Cells.FindAll(cell => selection.Cells.Contains(cell.Element));
        _firstRow = cells.Min(static cell => cell.Row);
        _lastRow = cells.Max(static cell => cell.RowEnd) - 1;
        _firstColumn = cells.Min(static cell => cell.Column);
        _lastColumn = cells.Max(static cell => cell.ColumnEnd) - 1;
        _firstCell = _grid.Cells.IndexOf(cells[0]);
        _lastCell = _grid.Cells.IndexOf(cells[^1]);
    }

    // Adds a row before or after the selected ones. The caret is in the same column of it at the end.
    public void InsertRow(bool isAfter)
    {
        var row = isAfter
            ? _lastRow
            : _firstRow;
        SetCaret(InsertRow(row, isAfter), _firstColumn);
    }

    // Adds a column before or after the selected ones. The caret is in the same row of it at the end.
    public void InsertColumn(bool isAfter)
    {
        var model = isAfter
            ? _lastColumn
            : _firstColumn;
        var index = isAfter
            ? model + 1
            : model;
        var widths = ColumnWidths.Find(_grid);
        for (var row = 0; row < _grid.Rows.Count; row++)
        {
            if (_grid.FindCell(row, model) is not { } cell || cell.Row != row)
            {
                continue;
            }

            if (cell.Column < index && cell.ColumnEnd > index)
            {
                cell.Element.ColumnSpan = cell.ColumnCount + 1;
                continue;
            }

            var newCell = CreateCell(cell);
            newCell.RemoveAttribute(HtmlAttribute.Colspan);
            InsertBeside(newCell, cell.Element, isAfter);
        }

        InsertColumnElement(model, isAfter);
        var grid = new TableGrid(_grid.Table);
        if (widths is not null)
        {
            var total = widths.Sum();
            widths.Insert(index, widths[model]);
            ColumnWidths.Set(grid, widths, total);
        }

        SetCaret(grid, _firstRow, index);
    }

    public void DeleteRows()
    {
        var end = _lastRow + 1;
        if (_firstRow == 0 && end == _grid.Rows.Count)
        {
            DeleteTable();
            return;
        }

        foreach (var cell in _grid.Cells)
        {
            if (cell.Row < _firstRow && cell.RowEnd > _firstRow)
            {
                SetRowCount(cell, cell.RowCount - (int.Min(cell.RowEnd, end) - _firstRow));
            }
        }

        // The rest of a deleted cell starts in the next row. Several of them can move to the same place there, so their order matters.
        foreach (var cell in _grid.Cells.Where(cell => cell.Row >= _firstRow && cell.Row < end && cell.RowEnd > end).OrderBy(static cell => cell.Column))
        {
            SetRowCount(cell, cell.RowEnd - end);
            var next = _grid.Cells.Find(other => other.Row == end && other.Column > cell.Column);
            _grid.Rows[end].InsertBefore(cell.Element, next?.Element);
        }

        for (var row = _firstRow; row < end; row++)
        {
            var element = _grid.Rows[row];
            var section = element.Parent as TableSectionElement;
            element.Remove();
            if (section?.Rows.Count == 0)
            {
                section.Remove();
            }
        }

        var grid = new TableGrid(_grid.Table);
        SetCaret(grid, int.Min(_firstRow, grid.Rows.Count - 1), _firstColumn);
    }

    public void DeleteColumns()
    {
        var end = _lastColumn + 1;
        if (_firstColumn == 0 && end == _grid.ColumnCount)
        {
            DeleteTable();
            return;
        }

        var widths = ColumnWidths.Find(_grid);
        foreach (var cell in _grid.Cells)
        {
            var count = int.Min(cell.ColumnEnd, end) - int.Max(cell.Column, _firstColumn);
            if (count == cell.ColumnCount)
            {
                cell.Element.Remove();
            }
            else if (count > 0)
            {
                SetColumnCount(cell.Element, cell.ColumnCount - count);
            }
        }

        DeleteColumnElements(end);
        RemoveEmptyRows();
        var grid = new TableGrid(_grid.Table);
        if (widths is not null)
        {
            var total = widths.Sum();
            widths.RemoveRange(_firstColumn, end - _firstColumn);
            ColumnWidths.Set(grid, widths, total);
        }

        SetCaret(grid, _firstRow, int.Min(_firstColumn, grid.ColumnCount - 1));
    }

    public void DeleteTable()
    {
        new ContentRemover(_session).RemoveBlock(_grid.Table);
    }

    // Selects the content of the next or the previous cell. After the last one, the table gets another row.
    public void SelectNeighbor(bool isForward)
    {
        var place = isForward
            ? _lastCell + 1
            : _firstCell - 1;
        if (place == _grid.Cells.Count)
        {
            SetCaret(InsertRow(_grid.Rows.Count - 1, true), 0);
        }
        else if (place >= 0)
        {
            Select(_grid.Cells[place].Element);
        }
    }

    // Adds an empty row that looks like the given one.
    private TableRowElement InsertRow(int model, bool isAfter)
    {
        // The next row after a head is a normal one, if the table has any.
        if (isAfter && model + 1 < _grid.Rows.Count && IsHead(model) && !IsHead(model + 1))
        {
            return InsertRow(model + 1, false);
        }

        var index = isAfter
            ? model + 1
            : model;
        var row = (TableRowElement)StructureEditor.CloneEmpty(_grid.Rows[model]);
        var column = 0;
        while (column < _grid.ColumnCount)
        {
            if (_grid.FindCell(model, column) is not { } cell)
            {
                column++;
                continue;
            }

            if (cell.Row < index && cell.RowEnd > index)
            {
                SetRowCount(cell, cell.RowCount + 1);
            }
            else
            {
                var newCell = CreateCell(cell);
                newCell.RemoveAttribute(HtmlAttribute.Rowspan);
                row.AppendChild(newCell);
            }

            column = int.Max(column + 1, cell.ColumnEnd);
        }

        InsertBeside(row, _grid.Rows[model], isAfter);
        return row;
    }

    private static void InsertBeside(Element element, Element neighbor, bool isAfter)
    {
        var reference = isAfter
            ? neighbor.NextSibling
            : neighbor;
        neighbor.Parent!.InsertBefore(element, reference);
    }

    // Whether a row only contains headings.
    private bool IsHead(int row)
    {
        return _grid.Rows[row].Parent is TableSectionElement { Tag: HtmlTag.Thead }
            || _grid.Cells.Where(cell => cell.Row == row).All(static cell => cell.Element.Tag is HtmlTag.Th);
    }

    // An empty cell with the look of another one
    private Element CreateCell(GridCell model)
    {
        var cell = StructureEditor.CloneEmpty(model.Element);
        Node line = _session.Document.CreateElement(HtmlTag.Br);
        if (_session.Paragraphs.FindFirstIn(model.Element) is { } paragraph && _session.Tree.FindFrame(paragraph.Block) == model.Element)
        {
            var leaf = paragraph.Leaves.Count > 0
                ? paragraph.Leaves[0]
                : paragraph.Break;
            for (var element = leaf?.ParentElement; element is not null && element != model.Element; element = element.ParentElement)
            {
                if (IsLook(element))
                {
                    var wrapper = StructureEditor.CloneEmpty(element);
                    wrapper.AppendChild(line);
                    line = wrapper;
                }
            }
        }

        cell.AppendChild(line);
        return cell;
    }

    // Whether an element only decides about the look of the text in it.
    private bool IsLook(Element element)
    {
        return _session.Tree.Classify(element) is ContentKind.Inline
            ? element is not AnchorElement
            : element is DivElement or ParagraphElement or HeadingElement && !MessageParts.IsPart(element);
    }

    private static void SetRowCount(GridCell cell, int count)
    {
        // Zero means the rest of the section, however many rows it has.
        if (cell.Element.RowSpan == 0)
        {
            return;
        }

        if (count == 1)
        {
            cell.Element.RemoveAttribute(HtmlAttribute.Rowspan);
        }
        else
        {
            cell.Element.RowSpan = count;
        }
    }

    private static void SetColumnCount(TableCellElement cell, int count)
    {
        if (count == 1)
        {
            cell.RemoveAttribute(HtmlAttribute.Colspan);
        }
        else
        {
            cell.ColumnSpan = count;
        }
    }

    private void InsertColumnElement(int model, bool isAfter)
    {
        if (GridColumn.FindAll(_grid.Table).Find(column => column.Start <= model && column.End > model) is not { } column)
        {
            return;
        }

        if (column.Count > 1)
        {
            column.Element.Span = column.Count + 1;
            return;
        }

        InsertBeside(StructureEditor.CloneEmpty(column.Element), column.Element, isAfter);
    }

    private void DeleteColumnElements(int end)
    {
        foreach (var column in GridColumn.FindAll(_grid.Table))
        {
            var count = int.Min(column.End, end) - int.Max(column.Start, _firstColumn);
            if (count <= 0)
            {
                continue;
            }

            if (count < column.Count)
            {
                column.Element.Span = column.Count - count;
                continue;
            }

            var group = column.Element.Parent as TableColumnElement;
            column.Element.Remove();
            if (group is not null && group.FirstElementChild is null)
            {
                group.Remove();
            }
        }
    }

    // Removes rows that do not have a cell anymore. A row that a cell of another row covers has to stay.
    private void RemoveEmptyRows()
    {
        var grid = new TableGrid(_grid.Table);
        for (var row = 0; row < grid.Rows.Count; row++)
        {
            var isCovered = false;
            for (var column = 0; column < grid.ColumnCount; column++)
            {
                isCovered |= grid.FindCell(row, column) is not null;
            }

            if (!isCovered)
            {
                grid.Rows[row].Remove();
            }
        }
    }

    private void SetCaret(TableRowElement row, int column)
    {
        var grid = new TableGrid(_grid.Table);
        SetCaret(grid, grid.Rows.IndexOf(row), column);
    }

    // Goes to the closest cell if the row is shorter.
    private void SetCaret(TableGrid grid, int row, int column)
    {
        if (grid.Cells.Count == 0)
        {
            // The other rows never had any cells.
            DeleteTable();
            return;
        }

        var place = column;
        while (place > 0 && grid.FindCell(row, place) is null)
        {
            place--;
        }

        var cell = grid.FindCell(row, place) ?? grid.Cells[0];
        if (_session.Paragraphs.FindFirstIn(cell.Element) is { } paragraph)
        {
            _session.SetCaret(paragraph.FindPosition(0));
        }
    }

    private void Select(Element cell)
    {
        if (_session.Paragraphs.FindFirstIn(cell) is not { } first)
        {
            return;
        }

        var last = first;
        while (_session.Paragraphs.FindNext(last) is { } next && cell.Contains(next.Block))
        {
            last = next;
        }

        _session.Select(first.FindPosition(0), last.FindPosition(last.Length));
    }
}
