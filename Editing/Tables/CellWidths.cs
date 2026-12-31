using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Layout.Styles;

namespace HyperText.Editing.Tables;

// The widths of single cells. In CSS, a width does not include the padding and the border, and
// these exist once for each cell.
internal static class CellWidths
{
    // Sets the width of the first cell to that of all of them together. If their units are
    // different, its width depends on the table.
    public static void Merge(ContentTree tree, List<TableCellElement> cells)
    {
        var style = AddUp(tree, cells, TableLength.FindInStyle);
        var attribute = AddUp(tree, cells, TableLength.FindInAttribute);
        TableLength.SetInStyle(cells[0], style);
        TableLength.SetInAttribute(cells[0], attribute);
    }

    // Multiplies the width of a cell, including its padding and border.
    public static void Scale(ContentTree tree, TableCellElement cell, double factor)
    {
        const double Minimum = 1;
        var edges = FindEdges(tree, cell);
        TableLength.Change(cell, width => width.IsPixels
            ? double.Max(Minimum, ((width.Number + edges) * factor) - edges)
            : width.Number * factor);
    }

    // The width of the padding and the border, as far as the property "width" does not include
    // them. This is in pixels.
    public static double FindEdges(ContentTree tree, TableCellElement cell)
    {
        var style = tree.GetStyle(cell);
        if (style.Box.BoxSizing is CssValueKeyword.BorderBox)
        {
            return 0;
        }

        // Two cells share the border between them.
        var borderShare = style.List.BorderCollapse is CssValueKeyword.Collapse
            ? 0.5f
            : 1;
        var border = FindBorder(style.Border.BorderLeftWidth, style.Border.BorderLeftStyle) + FindBorder(style.Border.BorderRightWidth, style.Border.BorderRightStyle);
        var padding = style.Edge.PaddingLeft.ToSingle(0) + style.Edge.PaddingRight.ToSingle(0);
        return (padding + (border * borderShare)) / style.EffectiveZoom;
    }

    private static float FindBorder(float width, CssValueKeyword line)
    {
        return line is CssValueKeyword.None or CssValueKeyword.Hidden
            ? 0
            : width;
    }

    // The sum of the widths, or null if one of them is missing or has another unit
    private static TableLength? AddUp(ContentTree tree, List<TableCellElement> cells, Func<Element, TableLength?> find)
    {
        if (find(cells[0]) is not { } sum)
        {
            return null;
        }

        for (var i = 1; i < cells.Count; i++)
        {
            if (find(cells[i]) is not { } width || width.Unit != sum.Unit)
            {
                return null;
            }

            var edges = width.IsPixels
                ? FindEdges(tree, cells[i])
                : 0;
            sum = sum.Add(width.Number + edges);
        }

        return sum;
    }
}
