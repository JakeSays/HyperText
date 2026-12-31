namespace HyperText.Dom.Elements;

public sealed partial class TableRowElement
{
    /// <summary>
    /// The position among the rows of the table, or -1 for a row outside of a table.
    /// </summary>
    public int RowIndex
    {
        get
        {
            var table = Parent as TableElement ?? (Parent as TableSectionElement)?.Parent as TableElement;
            return table is null
                ? -1
                : FindIndex(table.Rows);
        }
    }

    /// <summary>
    /// The position among the rows of the same section, or -1 for a row outside of a table.
    /// </summary>
    public int SectionRowIndex => Parent switch
    {
        TableSectionElement section => FindIndex(section.Rows),
        TableElement table => FindIndex(table.Rows),
        _ => -1,
    };

    /// <summary>A live collection of the cells.</summary>
    public ElementCollection Cells => GetChildCollection(CollectionKind.TableCells, element => element is TableCellElement);

    /// <summary>Adds an empty <c>td</c> cell.</summary>
    /// <param name="index">The position among the <see cref="Cells" />, or -1 for the end.</param>
    /// <returns>The new cell.</returns>
    /// <exception cref="DomException">The position is outside of the row.</exception>
    public TableCellElement InsertCell(int index = -1)
    {
        return InsertItem(Cells, index, Create<TableCellElement>(HtmlTag.Td));
    }

    /// <summary>Removes a cell.</summary>
    /// <param name="index">
    /// The position among the <see cref="Cells" />, or -1 for the last one, if there is any.
    /// </param>
    /// <exception cref="DomException">The position is outside of the row.</exception>
    public void DeleteCell(int index)
    {
        HtmlElement.DeleteItem(Cells, index);
    }
}
