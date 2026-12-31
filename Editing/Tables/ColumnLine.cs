using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Carets;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Tables;

namespace HyperText.Editing.Tables;

// The line after a column of a table. The user can move it with the mouse to change the widths of
// the columns on both sides, or the width of the table if this is the last column.
internal sealed class ColumnLine
{
    // Below this, the user could not find the column anymore. This is in CSS pixels.
    private const double MinimumWidth = 10;

    private readonly TableElement _table;
    private readonly int _column;

    // The widths of the columns and of the whole table in CSS pixels
    private readonly List<double> _widths;
    private readonly double _tableWidth;

    // The number of layout pixels for each CSS pixel. It is negative if the next column is on the
    // left.
    private readonly double _scale;

    private bool IsLast => _column == _widths.Count - 1;

    // The place of the line on the page. Its width is zero.
    public PhysicalRect Area { get; }

    private ColumnLine(TableElement table, int column, BoxFragment box, ImmutableArray<TableColumnLocation> columns, PhysicalRect area)
    {
        var style = box.Style;
        var zoom = style.EffectiveZoom;
        _table = table;
        _column = column;
        _widths = [.. columns.Select(location => location.Size.ToDouble() / zoom)];
        _tableWidth = box.Size.Width.ToDouble() / zoom;
        _scale = style.Direction.IsRightToLeft
            ? -zoom
            : zoom;
        Area = area;
    }

    // Finds the line at a place on the page, or null. The element is the innermost one there.
    public static ColumnLine? Find(ContentTree tree, PageText text, BoxFragment root, Element hit, PhysicalOffset place, LayoutUnit tolerance)
    {
        TableCellElement? cell = null;
        for (var element = hit; element is not null && element != tree.Root; element = element.ParentElement)
        {
            if (element is TableCellElement innerCell)
            {
                cell = innerCell;
            }
            else if (element is TableElement table)
            {
                if (tree.Root.Contains(table) && FindInTable(text, root, table, cell, place, tolerance) is { } line)
                {
                    return line;
                }

                cell = null;
            }
        }

        return null;
    }

    // The closest allowed distance for a movement of the line, in pixels of the layout
    public double LimitDistance(double distance)
    {
        var smallest = double.Min(0, MinimumWidth - _widths[_column]);
        var change = double.Max(smallest, distance / _scale);
        return double.Min(change, FindLargestChange()) * _scale;
    }

    // Changes the widths as if the line were at another place.
    public EditCommand CreateCommand(double distance)
    {
        var change = distance / _scale;
        var widths = new List<double>(_widths);
        widths[_column] += change;
        if (IsLast)
        {
            return new ResizeColumnsCommand(_table, widths, _tableWidth, _tableWidth + change);
        }

        widths[_column + 1] -= change;
        return new ResizeColumnsCommand(_table, widths, _tableWidth, _tableWidth);
    }

    private static ColumnLine? FindInTable(
        PageText text,
        BoxFragment root,
        TableElement table,
        TableCellElement? cell,
        PhysicalOffset place,
        LayoutUnit tolerance)
    {
        if (text.FindBox(table) is not { } node || CaretFinder.FindBox(root, node) is not { Fragment: { Table: { } parts } box } link || !box.Style.Direction.IsHorizontal)
        {
            return null;
        }

        var grid = new TableGrid(table);
        var sections = box.Children.Where(static child => child.Fragment.Node is LayoutTableSection).ToList();
        if (sections.Count == 0 || grid.ColumnCount == 0 || parts.Columns.Length < grid.ColumnCount)
        {
            return null;
        }

        var top = link.Offset.Top + sections.Min(static section => section.Offset.Top);
        var bottom = link.Offset.Top + sections.Max(static section => section.Offset.Top + section.Fragment.Size.Height);
        if (place.Top < top || place.Top > bottom)
        {
            return null;
        }

        var columns = parts.Columns[..grid.ColumnCount];
        var left = link.Offset.Left + sections[0].Offset.Left;
        var isRightToLeft = box.Style.Direction.IsRightToLeft;
        foreach (var column in FindCandidates(grid, cell))
        {
            var distance = FindEnd(columns, column);
            var position = isRightToLeft
                ? left + sections[0].Fragment.Size.Width - distance
                : left + distance;
            if (position >= place.Left - tolerance && position <= place.Left + tolerance)
            {
                var area = new PhysicalRect(new PhysicalOffset(position, top), new PhysicalSize(LayoutUnit.Zero, bottom - top));
                return new ColumnLine(table, column, box, columns, area);
            }
        }

        return null;
    }

    // A merged cell only has lines at its edges. In the space between cells, all lines are
    // possible.
    private static List<int> FindCandidates(TableGrid grid, TableCellElement? cell)
    {
        if (cell is null)
        {
            return [.. Enumerable.Range(0, grid.ColumnCount)];
        }

        if (grid.FindCell(cell) is not { } place)
        {
            return [];
        }

        // The line at the start of the table does not have a column before it.
        return place.Column == 0
            ? [place.ColumnEnd - 1]
            : [place.Column - 1, place.ColumnEnd - 1];
    }

    // The distance of the line after a column from the start of the rows. If there is a space
    // between the columns, the line is in its middle.
    private static LayoutUnit FindEnd(ImmutableArray<TableColumnLocation> columns, int column)
    {
        var end = columns[column].Offset + columns[column].Size;
        return column + 1 < columns.Length
            ? (end + columns[column + 1].Offset) / 2
            : end;
    }

    private double FindLargestChange()
    {
        const double WholeWidth = 100;
        if (!IsLast)
        {
            return double.Max(0, _widths[_column + 1] - MinimumWidth);
        }

        // A table with a width in percent stays within the space that the message has.
        return TableLength.Find(_table) is { IsPercentage: true, Number: > 0 and var percentage }
            ? double.Max(0, ((WholeWidth / percentage) - 1) * _tableWidth)
            : double.PositiveInfinity;
    }
}
