using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;

namespace HyperText.Ui.Common.Accessibility;

// Finds the headers for the cells of a table, while the builder of the tree goes through its rows.
internal sealed class DataTable
{
    // Nobody can follow a table with more columns, and "colspan" could otherwise need a lot of
    // memory.
    private const int MaximumColumnCount = 1000;

    // The last header above each column
    private readonly List<AccessibleElement?> _columnHeaders = [];

    // How many more rows a cell from above covers in each column
    private readonly List<int> _coveredRows = [];

    // The headers in the current row
    private readonly List<AccessibleElement> _rowHeaders = [];

    private int _column;

    public void StartRow()
    {
        for (var i = 0; i < _coveredRows.Count; i++)
        {
            // The cells of the last row count themselves, too.
            _coveredRows[i] = Math.Max(0, _coveredRows[i] - 1);
        }

        _column = 0;
        _rowHeaders.Clear();
    }

    public void AddCell(AccessibleElement cell)
    {
        while (_column < _coveredRows.Count && _coveredRows[_column] > 0)
        {
            _column++;
        }

        var element = cell.Element as TableCellElement;
        var columnSpan = Math.Min(element?.ColumnSpan ?? 1, MaximumColumnCount - _column);
        for (var i = 0; i < columnSpan; i++)
        {
            Resize(_column + 1);
            AddHeader(cell, _columnHeaders[_column]);
            if (cell.Role is ElementRole.HeaderCell && !IsRowHeader(cell.Element!))
            {
                _columnHeaders[_column] = cell;
            }

            // Zero stands for all rows until the end.
            _coveredRows[_column] = element?.RowSpan switch
            {
                null => 1,
                0 => int.MaxValue,
                { } span => span,
            };
            _column++;
        }

        foreach (var header in _rowHeaders)
        {
            AddHeader(cell, header);
        }

        if (cell.Role is ElementRole.HeaderCell && IsRowHeader(cell.Element!))
        {
            _rowHeaders.Add(cell);
        }
    }

    // The attribute "scope" decides, or else the neighbors of the cell.
    public static bool IsRowHeader(Element cell)
    {
        if (cell.Role is { } role && role.Contains("header", StringComparison.OrdinalIgnoreCase))
        {
            return role.Contains("rowheader", StringComparison.OrdinalIgnoreCase);
        }

        var scope = cell.GetAttribute(HtmlAttribute.Scope) ?? "";
        if (scope.StartsWith("row", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return !scope.StartsWith("col", StringComparison.OrdinalIgnoreCase) && HasDataBesideIt(cell);
    }

    private static void AddHeader(AccessibleElement cell, AccessibleElement? header)
    {
        // A header does not need another one, and a wide cell can be below the same header several
        // times.
        if (header is not null && cell.Role is ElementRole.Cell && !cell.Headers.Contains(header))
        {
            cell.Headers.Add(header);
        }
    }

    private void Resize(int count)
    {
        while (_columnHeaders.Count < count)
        {
            _columnHeaders.Add(null);
            _coveredRows.Add(0);
        }
    }

    // Tables often have an empty cell in the corner, so the second cell from each end also counts.
    private static bool HasDataBesideIt(Element cell)
    {
        var previous = cell.PreviousSibling;
        var next = cell.NextSibling;
        if ((previous is null && next is null) || (IsHeader(previous) && IsHeader(next)))
        {
            return false;
        }

        if (IsData(previous) || IsData(next))
        {
            return true;
        }

        return cell.Parent is TableRowElement { FirstElementChild: { } first, LastElementChild: { } last }
            && (IsData(first) || IsData(last) || IsData(first.NextElementSibling) || IsData(last.PreviousElementSibling));
    }

    private static bool IsHeader(Node? node)
    {
        return node is HtmlElement { Tag: HtmlTag.Th };
    }

    private static bool IsData(Node? node)
    {
        return node is HtmlElement { Tag: HtmlTag.Td, HasChildren: true };
    }
}
