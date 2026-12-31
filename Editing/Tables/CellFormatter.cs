using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Tables;

// Changes the look of the selected cells.
internal sealed class CellFormatter
{
    public const string NoBorder = "none";

    private const string BorderProperty = "border";
    private const string TopProperty = "border-top";
    private const string RightProperty = "border-right";
    private const string BottomProperty = "border-bottom";
    private const string LeftProperty = "border-left";

    private readonly EditSession _session;
    private readonly TableSelection _selection;

    public CellFormatter(EditSession session, TableSelection selection)
    {
        _session = session;
        _selection = selection;
    }

    // Sets the color behind the content, or removes it if the value is null.
    public void SetBackground(string? color)
    {
        const string PropertyName = "background-color";
        const string NoColor = "transparent";
        foreach (var cell in _selection.Cells)
        {
            cell.RemoveAttribute(HtmlAttribute.Bgcolor);
            StyleText.Set(cell, PropertyName, color);
            var style = _session.Tree.GetStyle(cell);
            if (color is null && style.Resolve(style.Background.BackgroundColor).Alpha > 0)
            {
                // A style sheet sets the color.
                StyleText.Set(cell, PropertyName, NoColor);
            }
        }
    }

    // Sets the lines around each selected cell.
    public void SetCellBorder(string border)
    {
        foreach (var cell in _selection.Cells)
        {
            StyleText.SetShorthand(cell, BorderProperty, border);
        }

        if (HasSharedBorders())
        {
            SetSharedBorders(border);
        }
    }

    // Sets the lines around all cells and around the table.
    public void SetTableBorder(string border)
    {
        const string ModelProperty = "border-collapse";
        const string SharedModel = "collapse";
        var table = _selection.Table;
        foreach (var cell in new TableGrid(table).Cells)
        {
            StyleText.SetShorthand(cell.Element, BorderProperty, border);
        }

        table.RemoveAttribute(HtmlAttribute.Border);
        StyleText.SetShorthand(table, BorderProperty, border);
        if (border != NoBorder && !HasSharedBorders())
        {
            // Otherwise, there would be two lines between the cells.
            StyleText.Set(table, ModelProperty, SharedModel);
        }
    }

    // Whether there is only one line between two cells.
    private bool HasSharedBorders()
    {
        return _session.Tree.GetStyle(_selection.Table).List.BorderCollapse is CssValueKeyword.Collapse;
    }

    // The stronger of two borders wins, so the cells beside the selected ones need the same one on
    // this side.
    private void SetSharedBorders(string border)
    {
        var grid = new TableGrid(_selection.Table);
        var isRightToLeft = _session.Tree.GetStyle(_selection.Table).Direction.IsRightToLeft;
        var startProperty = isRightToLeft
            ? RightProperty
            : LeftProperty;
        var endProperty = isRightToLeft
            ? LeftProperty
            : RightProperty;
        var selected = new HashSet<Element>(_selection.Cells);
        foreach (var cell in grid.Cells)
        {
            if (!selected.Contains(cell.Element))
            {
                continue;
            }

            for (var column = cell.Column; column < cell.ColumnEnd; column++)
            {
                SetSide(grid.FindCell(cell.Row - 1, column), BottomProperty);
                SetSide(grid.FindCell(cell.RowEnd, column), TopProperty);
            }

            for (var row = cell.Row; row < cell.RowEnd; row++)
            {
                SetSide(grid.FindCell(row, cell.Column - 1), endProperty);
                SetSide(grid.FindCell(row, cell.ColumnEnd), startProperty);
            }
        }

        void SetSide(GridCell? neighbor, string property)
        {
            if (neighbor is not null && !selected.Contains(neighbor.Element))
            {
                StyleText.SetShorthand(neighbor.Element, property, border);
            }
        }
    }
}
