using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// Turns an item into normal paragraphs, from any level. All other items keep their level, also
// those inside of it, and the numbers go on after the paragraphs.
internal sealed class ListItemRemover
{
    private readonly EditSession _session;
    private readonly ListEditor _lists;

    // The lists around the item, starting with the outermost one
    private readonly List<ListLevel> _levels = [];

    public ListItemRemover(EditSession session, ListEditor lists)
    {
        _session = session;
        _lists = lists;
    }

    public void Remove(ListItemElement item)
    {
        FindLevels(item);
        var outerList = _levels[0].List;
        var innerList = _levels[^1].List;
        InheritedFormat.KeepAll(_session.Tree, item, outerList.ParentElement!);
        var following = FindFollowing(item, outerList);
        var oldNext = outerList.NextSibling;
        new BlockEditor(_session).Isolate(item, item, outerList.Parent!);
        Element? rest = null;
        if (following is not null && outerList.NextSibling is Element next && next != oldNext)
        {
            rest = next;
            CompleteRest(following, rest);
        }

        var lastList = KeepLevels(item);
        _lists.ReplaceByBlocks(item);
        Unwrap(innerList, outerList);
        if (rest is not null && lastList is not null)
        {
            Join(lastList, rest);
        }
    }

    private void FindLevels(ListItemElement item)
    {
        Element child = item;
        while (true)
        {
            var list = child.ParentElement!;
            var number = ListEditor.FindNumber(child, list);
            if (child is ListItemElement && child != item)
            {
                // The text of an outer item stays before the new paragraphs.
                number++;
            }

            _levels.Insert(0, new ListLevel(list, number));
            if (list.Parent is ListItemElement outerItem && ListEditor.IsList(outerItem.Parent))
            {
                child = outerItem;
            }
            else if (ListEditor.IsList(list.Parent))
            {
                child = list;
            }
            else
            {
                return;
            }
        }
    }

    // The first node after the item that remains in the lists, or null. Spaces beside the lists
    // disappear, because they would become items of their own.
    private Node? FindFollowing(ListItemElement item, Element outerList)
    {
        Node? following = null;
        for (Node node = item; node != outerList; node = node.Parent!)
        {
            while (node.PreviousSibling is Text before && _session.Paragraphs.IsBlank(before))
            {
                before.Remove();
            }

            while (node.NextSibling is Text after && _session.Paragraphs.IsBlank(after))
            {
                after.Remove();
            }

            following ??= node.NextSibling;
        }

        return following;
    }

    // The lists after the item start with copies of the elements around it. An outer item has its
    // text before the item, so its copy would only consist of a bullet.
    private void CompleteRest(Node following, Element rest)
    {
        var lists = new List<Element>();
        var node = following;
        while (node != rest)
        {
            var parent = node.ParentElement!;
            if (ListEditor.IsList(parent))
            {
                lists.Insert(0, parent);
            }

            if (parent is ListItemElement && node is Element list && ListEditor.IsList(list) && ListEditor.IsList(parent.Parent))
            {
                InheritedFormat.KeepAll(_session.Tree, list, parent.ParentElement!);
                parent.Parent!.InsertBefore(list, parent);
                if (_session.Structure.IsWithoutContent(parent))
                {
                    parent.Remove();
                }

                continue;
            }

            node = parent;
        }

        for (var i = 0; i < lists.Count; i++)
        {
            SetNumber(lists[i], _levels[i].NextNumber);
        }
    }

    // Puts new lists around those in the item. The result is the outermost of them at the end of
    // the item, or null if the item ends with something else.
    private Element? KeepLevels(ListItemElement item)
    {
        var innerLists = new List<Element>();
        foreach (var child in item.Children)
        {
            if (child is Element element && ListEditor.IsList(element))
            {
                innerLists.Add(element);
            }
        }

        var last = ListEditor.FindLastChild(item);
        Element? result = null;
        foreach (var innerList in innerLists)
        {
            var list = innerList;
            for (var i = _levels.Count; i >= 1; i--)
            {
                var wrapper = StructureEditor.CloneEmpty(_levels[i - 1].List);
                SetNumber(wrapper, _levels[i - 1].NextNumber);
                StructureEditor.Wrap(wrapper, [list]);
                list = wrapper;
            }

            if (innerList == last)
            {
                result = list;
            }
        }

        return result;
    }

    private static void SetNumber(Element list, int number)
    {
        if (list is OrderedListElement orderedList)
        {
            ListEditor.SetStart(orderedList, number);
        }
    }

    // Removes the elements from an inner to an outer one, but not their content.
    private static void Unwrap(Element inner, Element outer)
    {
        var element = inner;
        while (true)
        {
            var parent = element.ParentElement!;
            StructureEditor.Unwrap(element);
            if (element == outer)
            {
                return;
            }

            element = parent;
        }
    }

    // Joins lists on all levels, so that the second one continues the first.
    private static void Join(Element first, Element second)
    {
        if (first.Tag != second.Tag)
        {
            return;
        }

        var last = first.LastElementChild;
        var next = second.FirstElementChild;
        var reference = second.FirstChild;
        while (first.FirstChild is { } child)
        {
            second.InsertBefore(child, reference);
        }

        first.Remove();
        if (last is not null && next is not null && ListEditor.IsList(last) && ListEditor.IsList(next))
        {
            Join(last, next);
        }
    }

    private readonly struct ListLevel
    {
        public Element List { get; }

        // The number of the next item in the list
        public int NextNumber { get; }

        public ListLevel(Element list, int nextNumber)
        {
            List = list;
            NextNumber = nextNumber;
        }
    }
}
