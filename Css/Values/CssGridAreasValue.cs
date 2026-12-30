using System.Collections.Immutable;
using System.Text;

namespace HyperText.Css.Values;

// The areas of a grid, such as "'head head' 'menu main'". Each string is a row.
internal sealed class CssGridAreasValue : CssValue
{
    // The text for a cell that does not belong to an area
    public const string EmptyCell = ".";

    public ImmutableArray<CssGridArea> Areas { get; }

    public int RowCount { get; }

    public int ColumnCount { get; }

    public CssGridAreasValue(ImmutableArray<CssGridArea> areas, int rowCount, int columnCount)
    {
        Areas = areas;
        RowCount = rowCount;
        ColumnCount = columnCount;
    }

    public override void AppendTo(StringBuilder output)
    {
        for (var row = 0; row < RowCount; row++)
        {
            if (row > 0)
            {
                output.Append(' ');
            }

            output.Append('"').Append(GetRowText(row)).Append('"');
        }
    }

    // The names of all cells of a row, with spaces between them
    public string GetRowText(int row)
    {
        var output = new StringBuilder();
        for (var column = 0; column < ColumnCount; column++)
        {
            if (column > 0)
            {
                output.Append(' ');
            }

            output.Append(FindName(row, column));
        }

        return output.ToString();
    }

    private string FindName(int row, int column)
    {
        foreach (var area in Areas.AsSpan())
        {
            if (area.Contains(row, column))
            {
                return area.Name;
            }
        }

        return EmptyCell;
    }
}
