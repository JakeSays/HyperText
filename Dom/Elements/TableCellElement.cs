namespace HyperText.Dom.Elements;

public sealed partial class TableCellElement
{
    /// <summary>
    /// The position among the cells of the row, or -1 for a cell outside of a row.
    /// </summary>
    public int CellIndex => Parent is TableRowElement row
        ? FindIndex(row.Cells)
        : -1;
}
