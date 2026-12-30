using System;

namespace HyperText.Dom.Elements;

// What several classes need to manage their children.
public partial class HtmlElement
{
    private protected Element? FindChild(HtmlTag tag)
    {
        var child = FirstElementChild;
        while (child is not null && child.Tag != tag)
        {
            child = child.NextElementSibling;
        }

        return child;
    }

    private protected TElement Create<TElement>(HtmlTag tag)
        where TElement : HtmlElement
    {
        return (TElement)Document.CreateElement(tag);
    }

    private protected ElementCollection GetChildCollection(CollectionKind kind, Func<Element, bool> isIncluded)
    {
        return CollectionCache.GetCollection(
            this,
            new CollectionKey(kind),
            () => new ElementCollection(new ChildSequence(this, node => node is Element element && isIncluded(element))));
    }

    private protected int FindIndex(ElementCollection collection)
    {
        for (var i = 0; collection[i] is { } element; i++)
        {
            if (element == this)
            {
                return i;
            }
        }

        return -1;
    }

    // The rows and cells of tables have an index, where -1 means the end.
    private protected static void RequireIndex(int index, int maximum)
    {
        if (index < -1 || index > maximum)
        {
            throw new DomException(DomErrorKind.IndexSize, $"The position {index} is not in the range from -1 to {maximum}.");
        }
    }

    private protected TElement InsertItem<TElement>(ElementCollection items, int index, TElement item)
        where TElement : HtmlElement
    {
        RequireIndex(index, items.Count);
        return index == -1 || index == items.Count
            ? AppendChild(item)
            : InsertBefore(item, items[index]);
    }

    private protected static void DeleteItem(ElementCollection items, int index)
    {
        RequireIndex(index, items.Count - 1);
        var item = index == -1
            ? items[items.Count - 1]
            : items[index];
        item?.Remove();
    }
}
