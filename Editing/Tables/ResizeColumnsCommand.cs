using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Tables;

// Sets the widths of all columns of a table. They are in percent if the width of the table depends
// on that of the message, and otherwise in pixels.
internal sealed class ResizeColumnsCommand : ContentCommand
{
    private const double WholeWidth = 100;

    private readonly TableElement _table;

    // The new widths of the columns, and both widths of the table, in CSS pixels
    private readonly List<double> _widths;
    private readonly double _oldTableWidth;
    private readonly double _newTableWidth;

    public ResizeColumnsCommand(TableElement table, List<double> widths, double oldTableWidth, double newTableWidth)
    {
        _table = table;
        _widths = widths;
        _oldTableWidth = oldTableWidth;
        _newTableWidth = newTableWidth;
    }

    protected override bool CanChange(EditSession session)
    {
        return session.Root.Contains(_table);
    }

    protected override void Change(EditSession session)
    {
        var grid = new TableGrid(_table);
        var isInPercent = TableLength.Find(_table) is { IsPercentage: true } || ColumnWidths.Find(grid) is not null;
        if (_newTableWidth != _oldTableWidth)
        {
            SetTableWidth(isInPercent);
        }

        ChangeColumnElements(session.Tree, grid, isInPercent);
        var requiredCells = FindRequiredCells(grid);
        foreach (var cell in grid.Cells)
        {
            var hasWidth = HasWidth(cell.Element);
            if (hasWidth || requiredCells.Contains(cell))
            {
                var width = _widths.GetRange(cell.Column, cell.ColumnEnd - cell.Column).Sum();
                SetWidth(cell.Element, CreateLength(width, isInPercent, CellWidths.FindEdges(session.Tree, cell.Element)));
            }
        }
    }

    private static bool HasWidth(Element element)
    {
        return TableLength.Find(element) is not null;
    }

    // Not all mail programs understand styles, so an attribute stays an attribute.
    private static void SetWidth(Element element, TableLength width)
    {
        var hasAttribute = element.HasAttribute(HtmlAttribute.Width);
        if (hasAttribute)
        {
            TableLength.SetInAttribute(element, width);
        }

        if (!hasAttribute || StyleText.Find(element, TableLength.WidthProperty) is not null)
        {
            TableLength.SetInStyle(element, width);
        }
    }

    // Each column needs at least one cell with its width. If all of its cells also cover others,
    // the smallest one has to be enough.
    private static HashSet<GridCell> FindRequiredCells(TableGrid grid)
    {
        var cells = new HashSet<GridCell>();
        for (var column = 0; column < grid.ColumnCount; column++)
        {
            var candidates = grid.Cells.FindAll(cell => cell.Column <= column && cell.ColumnEnd > column);
            if (candidates.MinBy(static cell => cell.ColumnCount) is { } smallest)
            {
                cells.Add(smallest);
            }
        }

        return cells;
    }

    private TableLength CreateLength(double width, bool isInPercent, double edges = 0)
    {
        const double Minimum = 1;
        return isInPercent
            ? TableLength.CreatePercentage(width * WholeWidth / _widths.Sum())
            : TableLength.CreatePixels(double.Max(Minimum, width - edges));
    }

    private void SetTableWidth(bool isInPercent)
    {
        if (HasWidth(_table))
        {
            TableLength.Change(_table, width => width.IsPixels
                ? _newTableWidth
                : width.Number * _newTableWidth / _oldTableWidth);
        }
        else if (isInPercent)
        {
            // Otherwise, the widths of the columns would only define their relation.
            TableLength.SetInStyle(_table, TableLength.CreatePixels(_newTableWidth));
        }
    }

    private void ChangeColumnElements(ContentTree tree, TableGrid grid, bool isInPercent)
    {
        var columns = GridColumn.FindAll(_table);
        var isFixed = tree.GetStyle(_table).Box.TableLayout is CssValueKeyword.Fixed;
        if (columns.Count == 0 && isFixed && grid.Cells.Exists(static cell => cell is { Row: 0, ColumnCount: > 1 }))
        {
            // Only the first row decides about the widths, and it does not have a cell for each
            // column.
            ColumnElements.Create(_table, _widths.Count);
        }
        else if (!columns.Exists(static column => HasWidth(column.Element)))
        {
            return;
        }

        for (var i = 0; i < _widths.Count; i++)
        {
            if (ColumnElements.Isolate(_table, i) is { } element)
            {
                SetWidth(element, CreateLength(_widths[i], isInPercent));
            }
        }
    }
}
