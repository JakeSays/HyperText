namespace HyperText.Dom.Elements;

public sealed partial class TableSectionElement
{
    /// <summary>A live collection of the rows.</summary>
    public ElementCollection Rows => GetChildCollection(CollectionKind.TableRows, element => element is TableRowElement);

    /// <summary>Adds an empty row.</summary>
    /// <param name="index">The position among the <see cref="Rows" />, or -1 for the end.</param>
    /// <returns>The new row.</returns>
    /// <exception cref="DomException">The position is outside of the section.</exception>
    public TableRowElement InsertRow(int index = -1)
    {
        return InsertItem(Rows, index, Create<TableRowElement>(HtmlTag.Tr));
    }

    /// <summary>Removes a row.</summary>
    /// <param name="index">
    /// The position among the <see cref="Rows" />, or -1 for the last one, if there is any.
    /// </param>
    /// <exception cref="DomException">The position is outside of the section.</exception>
    public void DeleteRow(int index)
    {
        HtmlElement.DeleteItem(Rows, index);
    }
}
