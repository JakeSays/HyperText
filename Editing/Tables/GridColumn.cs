using System.Collections.Generic;
using HyperText.Dom.Elements;

namespace HyperText.Editing.Tables;

// A "col" element, or a "colgroup" element that does not contain any of them
internal sealed class GridColumn
{
    public TableColumnElement Element { get; }

    // The first column that the element describes
    public int Start { get; }

    public int Count { get; }

    public int End => Start + Count;

    private GridColumn(TableColumnElement element, int start)
    {
        Element = element;
        Start = start;
        Count = element.Span;
    }

    public static List<GridColumn> FindAll(TableElement table)
    {
        var columns = new List<GridColumn>();
        foreach (var node in table.Children)
        {
            if (node is not TableColumnElement group)
            {
                continue;
            }

            var count = columns.Count;
            foreach (var child in group.Children)
            {
                if (child is TableColumnElement column)
                {
                    columns.Add(new GridColumn(column, FindEnd(columns)));
                }
            }

            if (columns.Count == count)
            {
                columns.Add(new GridColumn(group, FindEnd(columns)));
            }
        }

        return columns;
    }

    private static int FindEnd(List<GridColumn> columns)
    {
        return columns.Count == 0
            ? 0
            : columns[^1].End;
    }
}
