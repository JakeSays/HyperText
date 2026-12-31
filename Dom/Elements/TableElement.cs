using HyperText.Dom.CustomElements;

namespace HyperText.Dom.Elements;

public sealed partial class TableElement
{
    /// <summary>
    /// The first <c>caption</c>, or null. A new one replaces it and becomes the first child of the
    /// table.
    /// </summary>
    public TableCaptionElement? Caption
    {
        get => FindChild(HtmlTag.Caption) as TableCaptionElement;
        set
        {
            using var operation = ChangeOperation.Begin();
            FindChild(HtmlTag.Caption)?.Remove();
            if (value is not null)
            {
                InsertBefore(value, FirstChild);
            }
        }
    }

    /// <summary>
    /// The first <c>thead</c>, or null. A new one replaces it and becomes the first section.
    /// </summary>
    /// <exception cref="DomException">The new value is another kind of section.</exception>
    public TableSectionElement? Head
    {
        get => FindChild(HtmlTag.Thead) as TableSectionElement;
        set
        {
            RequireTag(value, HtmlTag.Thead);
            using var operation = ChangeOperation.Begin();
            FindChild(HtmlTag.Thead)?.Remove();
            if (value is not null)
            {
                InsertHead(value);
            }
        }
    }

    /// <summary>
    /// The first <c>tfoot</c>, or null. A new one replaces it and becomes the last child of the
    /// table.
    /// </summary>
    /// <exception cref="DomException">The new value is another kind of section.</exception>
    public TableSectionElement? Foot
    {
        get => FindChild(HtmlTag.Tfoot) as TableSectionElement;
        set
        {
            RequireTag(value, HtmlTag.Tfoot);
            using var operation = ChangeOperation.Begin();
            FindChild(HtmlTag.Tfoot)?.Remove();
            if (value is not null)
            {
                AppendChild(value);
            }
        }
    }

    /// <summary>A live collection of the <c>tbody</c> elements.</summary>
    public ElementCollection Bodies => GetChildCollection(CollectionKind.TableBodies, element => element.Tag is HtmlTag.Tbody);

    /// <summary>
    /// A live collection of all rows. Those of the <c>thead</c> elements come first and those of
    /// the <c>tfoot</c> elements last.
    /// </summary>
    public ElementCollection Rows => CollectionCache.GetCollection(
        this,
        new CollectionKey(CollectionKind.TableRows),
        () => new ElementCollection(new TableRowSequence(this)));

    /// <summary>Returns the first <c>caption</c>, and creates it if it is missing.</summary>
    /// <returns>The element.</returns>
    public TableCaptionElement CreateCaption()
    {
        return Caption ?? InsertBefore(Create<TableCaptionElement>(HtmlTag.Caption), FirstChild);
    }

    /// <summary>Removes the first <c>caption</c>, if there is one.</summary>
    public void DeleteCaption()
    {
        Caption?.Remove();
    }

    /// <summary>Returns the first <c>thead</c>, and creates it if it is missing.</summary>
    /// <returns>The element.</returns>
    public TableSectionElement CreateHead()
    {
        return Head ?? InsertHead(Create<TableSectionElement>(HtmlTag.Thead));
    }

    /// <summary>Removes the first <c>thead</c>, if there is one.</summary>
    public void DeleteHead()
    {
        Head?.Remove();
    }

    /// <summary>Returns the first <c>tfoot</c>, and creates it if it is missing.</summary>
    /// <returns>The element.</returns>
    public TableSectionElement CreateFoot()
    {
        return Foot ?? AppendChild(Create<TableSectionElement>(HtmlTag.Tfoot));
    }

    /// <summary>Removes the first <c>tfoot</c>, if there is one.</summary>
    public void DeleteFoot()
    {
        Foot?.Remove();
    }

    /// <summary>Adds a <c>tbody</c> after the last one.</summary>
    /// <returns>The new element.</returns>
    public TableSectionElement CreateBody()
    {
        return InsertBefore(Create<TableSectionElement>(HtmlTag.Tbody), FindLastBody()?.NextSibling);
    }

    /// <summary>
    /// Adds an empty row. If the table lacks rows, the new one gets into a <c>tbody</c>.
    /// </summary>
    /// <param name="index">The position among the <see cref="Rows" />, or -1 for the end.</param>
    /// <returns>The new row.</returns>
    /// <exception cref="DomException">The position is outside of the table.</exception>
    public TableRowElement InsertRow(int index = -1)
    {
        var rows = Rows;
        HtmlElement.RequireIndex(index, rows.Count);
        var row = Create<TableRowElement>(HtmlTag.Tr);
        if (rows.Count == 0)
        {
            var body = FindLastBody() ?? AppendChild(Create<TableSectionElement>(HtmlTag.Tbody));
            return body.AppendChild(row);
        }

        if (index == -1 || index == rows.Count)
        {
            return rows[rows.Count - 1]!.Parent!.AppendChild(row);
        }

        var next = rows[index]!;
        return next.Parent!.InsertBefore(row, next);
    }

    /// <summary>Removes a row.</summary>
    /// <param name="index">
    /// The position among the <see cref="Rows" />, or -1 for the last one, if there is any.
    /// </param>
    /// <exception cref="DomException">The position is outside of the table.</exception>
    public void DeleteRow(int index)
    {
        HtmlElement.DeleteItem(Rows, index);
    }

    private static void RequireTag(TableSectionElement? section, HtmlTag tag)
    {
        if (section is not null && section.Tag != tag)
        {
            throw new DomException(DomErrorKind.HierarchyRequest, $"The element {section} cannot be this part of a table.");
        }
    }

    private Element? FindLastBody()
    {
        var child = LastElementChild;
        while (child is not null && child.Tag is not HtmlTag.Tbody)
        {
            child = child.PreviousElementSibling;
        }

        return child;
    }

    private TableSectionElement InsertHead(TableSectionElement head)
    {
        var next = FirstElementChild;
        while (next?.Tag is HtmlTag.Caption or HtmlTag.Colgroup)
        {
            next = next.NextElementSibling;
        }

        return InsertBefore(head, next);
    }
}
