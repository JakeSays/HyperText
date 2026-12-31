namespace HyperText.Css.Values;

// A rectangle in a grid that has a name. All numbers count from zero, and the ends are the numbers
// of the next row and column.
internal sealed class CssGridArea
{
    public string Name { get; }

    public int RowStart { get; }

    public int RowEnd { get; }

    public int ColumnStart { get; }

    public int ColumnEnd { get; }

    public CssGridArea(string name, int rowStart, int rowEnd, int columnStart, int columnEnd)
    {
        Name = name;
        RowStart = rowStart;
        RowEnd = rowEnd;
        ColumnStart = columnStart;
        ColumnEnd = columnEnd;
    }

    public bool Contains(int row, int column)
    {
        return row >= RowStart && row < RowEnd && column >= ColumnStart && column < ColumnEnd;
    }
}
