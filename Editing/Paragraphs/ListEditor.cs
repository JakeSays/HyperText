using System.Collections.Generic;
using System.Globalization;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Paragraphs;

// Turns paragraphs into items of lists and back, and changes their level.
internal sealed class ListEditor
{
    private readonly EditSession _session;
    private readonly BlockEditor _blocks;

    public ListEditor(EditSession session)
    {
        _session = session;
        _blocks = new BlockEditor(session);
    }

    // The closest item around a paragraph, or null. An item outside the cell of a table does not
    // count.
    public ListItemElement? FindItem(Paragraph paragraph)
    {
        for (var element = paragraph.Block; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (element is ListItemElement item && IsList(item.Parent))
            {
                return item;
            }

            if (_session.Tree.IsFrame(element))
            {
                return null;
            }
        }

        return null;
    }

    // Whether the bullet is beside this paragraph.
    public bool IsFirstInItem(Paragraph paragraph, ListItemElement item)
    {
        return _session.Paragraphs.FindFirstIn(item)?.IsSame(paragraph) is true;
    }

    // The items of some paragraphs. An item inside another one of them is left out.
    public List<ListItemElement> FindOuterItems(List<Paragraph> paragraphs)
    {
        var items = new List<ListItemElement>();
        foreach (var paragraph in paragraphs)
        {
            if (FindItem(paragraph) is { } item && !items.Exists(outer => outer.Contains(item)))
            {
                // The text of an item can also be after an inner list.
                items.RemoveAll(inner => item.Contains(inner));
                items.Add(item);
            }
        }

        return items;
    }

    // Turns a paragraph into an item, and joins the lists beside it.
    public void Create(Paragraph paragraph, HtmlTag listTag)
    {
        JoinNeighbors(CreateList(paragraph, listTag), null);
    }

    // The same, but only joins lists with the same bullets or numbers. The result is the list with
    // the new item.
    public Element Create(Paragraph paragraph, ListMarkerStyle style)
    {
        var list = CreateList(paragraph, ListMarkers.FindTag(style));
        ListMarkers.Set(_session.Tree, list, style);
        return JoinNeighbors(list, style);
    }

    // Exchanges the list around an item for one of the other kind. The other items keep theirs.
    public void ChangeKind(ListItemElement item, HtmlTag listTag)
    {
        var list = item.ParentElement!;
        _blocks.Isolate(item, item, list.Parent!);
        JoinNeighbors(ChangeKind(list, listTag), null);
    }

    public static Element ChangeKind(Element list, HtmlTag listTag)
    {
        var result = BlockEditor.Rename(list, listTag);
        result.RemoveAttribute(HtmlAttribute.Type);
        result.RemoveAttribute(HtmlAttribute.Start);
        StyleText.Set(result, "list-style-type", null);
        return result;
    }

    // Turns an item into normal paragraphs, from any level.
    public void Remove(ListItemElement item)
    {
        new ListItemRemover(_session, this).Remove(item);
    }

    // Moves an item one level up, together with those inside it. On the first level, it becomes
    // a normal paragraph.
    public void Lift(ListItemElement item)
    {
        var list = item.ParentElement!;
        if (list.Parent is ListItemElement outer && IsList(outer.Parent))
        {
            LiftOutOfItem(item, list, outer);
        }
        else if (IsList(list.Parent))
        {
            // Some mail programs put an inner list directly into the outer one.
            _blocks.Isolate(item, item, list.Parent!);
            StructureEditor.Unwrap(list);
        }
        else
        {
            LiftOutOfList(item, list);
        }
    }

    // Moves an item into the one before it. The result is true if this was possible.
    public bool Nest(ListItemElement item)
    {
        var list = item.ParentElement!;
        if (!CanNest(item))
        {
            return false;
        }

        var previous = item.PreviousElementSibling!;
        Element? target = null;
        if (IsList(previous))
        {
            target = previous;
        }
        else if (FindLastChild(previous) is Element last && IsList(last) && last.Tag == list.Tag)
        {
            target = last;
        }

        if (target is null)
        {
            target = _session.Document.CreateElement(list.Tag);
            previous.AppendChild(target);
        }

        InheritedFormat.KeepAll(_session.Tree, item, target);
        target.AppendChild(item);

        // The items below it stay on their level.
        return true;
    }

    // Whether the item can move one level down.
    public static bool CanNest(ListItemElement item)
    {
        return item.PreviousElementSibling is ListItemElement or OrderedListElement or UnorderedListElement;
    }

    public static bool IsList(Node? node)
    {
        return node is OrderedListElement or UnorderedListElement;
    }

    // The element for a new paragraph in a container. A list only contains items.
    public static HtmlTag GetContentTag(Element container, EditOptions options)
    {
        return IsList(container)
            ? HtmlTag.Li
            : options.LineTag;
    }

    // The last child, apart from spaces
    public static Node? FindLastChild(Element element)
    {
        var node = element.LastChild;
        while (node is Text text && string.IsNullOrWhiteSpace(text.Data))
        {
            node = node.PreviousSibling;
        }

        return node;
    }

    public static void SetStart(OrderedListElement list, int number)
    {
        if (number == 1)
        {
            list.RemoveAttribute(HtmlAttribute.Start);
        }
        else
        {
            list.SetAttribute(HtmlAttribute.Start, number.ToString(CultureInfo.InvariantCulture));
        }
    }

    // The number before an item. For an inner list, it is that of the next item.
    public static int FindNumber(Element item, Element list)
    {
        var number = list is OrderedListElement { Start: var start }
            ? start
            : 1;
        for (var element = list.FirstElementChild; element is not null && element != item; element = element.NextElementSibling)
        {
            if (element is ListItemElement)
            {
                number++;
            }
        }

        return number;
    }

    // Replaces an item by its content. Text gets elements of its own.
    public void ReplaceByBlocks(ListItemElement item)
    {
        item.RemoveAttribute(HtmlAttribute.Value);
        item.RemoveAttribute(HtmlAttribute.Type);
        var hasBlocks = false;
        foreach (var child in item.Children)
        {
            hasBlocks |= _session.Tree.Classify(child) is ContentKind.Block or ContentKind.BlockSymbol;
        }

        if (!hasBlocks)
        {
            var block = BlockEditor.Rename(item, _session.Options.LineTag);
            if (!_session.HasVisibleContent([block]))
            {
                block.AppendChild(_session.Document.CreateElement(HtmlTag.Br));
            }

            return;
        }

        if (item.HasAttributes)
        {
            BlockEditor.Rename(item, HtmlTag.Div);
            return;
        }

        var line = new List<Node>();
        var node = item.FirstChild;
        while (node is not null)
        {
            var next = node.NextSibling;
            var isBlock = _session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol;
            if (!isBlock)
            {
                line.Add(node);
            }

            if ((isBlock || next is null) && _session.HasVisibleContent(line))
            {
                StructureEditor.Wrap(_session.Document.CreateElement(_session.Options.LineTag), line);
            }

            if (isBlock)
            {
                line = [];
            }

            node = next;
        }

        StructureEditor.Unwrap(item);
    }

    // A list that only contains one paragraph
    private Element CreateList(Paragraph paragraph, HtmlTag listTag)
    {
        var block = _blocks.Separate(paragraph);
        Element item;
        if (block is ListItemElement)
        {
            // Some messages contain items that are not in a list.
            item = block;
        }
        else if (block is DivElement or ParagraphElement)
        {
            item = BlockEditor.Rename(block, HtmlTag.Li);
        }
        else
        {
            item = _session.Document.CreateElement(HtmlTag.Li);
            StructureEditor.Wrap(item, [block]);
        }

        var list = _session.Document.CreateElement(listTag);
        StructureEditor.Wrap(list, [item]);
        _blocks.MakeRoom(list);
        return list;
    }

    private void LiftOutOfItem(ListItemElement item, Element list, ListItemElement outer)
    {
        var lastLine = _session.Paragraphs.FindAllIn(item)[^1];
        var nextLine = _session.Paragraphs.FindNext(lastLine);
        InheritedFormat.KeepAll(_session.Tree, item, outer.ParentElement!);
        KeepFormatsAfter(item, item);
        KeepFormatsAfter(list, item);

        // What follows the item stays below it.
        if (item.NextElementSibling is not null)
        {
            var rest = StructureEditor.CloneEmpty(list);
            rest.RemoveAttribute(HtmlAttribute.Start);
            while (item.NextSibling is { } sibling)
            {
                rest.AppendChild(sibling);
            }

            item.AppendChild(rest);
        }

        while (list.NextSibling is { } sibling)
        {
            item.AppendChild(sibling);
        }

        if (nextLine is not null)
        {
            // The text after the list is directly after that of the item now.
            _session.KeepApart(lastLine, nextLine);
        }

        outer.Parent!.InsertBefore(item, outer.NextSibling);
        if (list.FirstElementChild is null)
        {
            list.Remove();
        }

        if (_session.Structure.IsWithoutContent(outer))
        {
            outer.Remove();
        }
    }

    // Prepares everything after a node for a move into an element with other formats.
    private void KeepFormatsAfter(Node start, Element newParent)
    {
        for (var node = start.NextSibling; node is not null; node = node.NextSibling)
        {
            if (node is Element element)
            {
                InheritedFormat.KeepAll(_session.Tree, element, newParent);
            }
        }
    }

    private void LiftOutOfList(ListItemElement item, Element list)
    {
        var number = FindNumber(item, list);
        var hasRest = item.NextElementSibling is not null;
        InheritedFormat.KeepAll(_session.Tree, item, list.ParentElement!);
        _blocks.Isolate(item, item, list.Parent!);
        Element? nextList = null;
        if (hasRest && list.NextSibling is Element rest && rest.Tag == list.Tag)
        {
            if (rest.FirstElementChild is not (ListItemElement or OrderedListElement or UnorderedListElement))
            {
                // This is not a list anymore, but text that was between the items.
                StructureEditor.Unwrap(rest);
            }
            else
            {
                nextList = rest;
            }
        }

        if (FindLastChild(item) is Element innerList && innerList.Tag == list.Tag)
        {
            // The items below this one move to its level, so they are in the same list as the ones
            // after it.
            if (nextList is null)
            {
                nextList = innerList;
            }
            else
            {
                Move(innerList, nextList, nextList.FirstChild);
            }
        }

        if (nextList is OrderedListElement orderedList)
        {
            // The numbers go on after the paragraph.
            SetStart(orderedList, number);
        }

        ReplaceByBlocks(item);
        StructureEditor.Unwrap(list);
    }

    // Joins a list with ones of the same kind directly beside it. If there is a style, they also
    // need the same one. The result is the remaining list.
    private Element JoinNeighbors(Element list, ListMarkerStyle? style)
    {
        var current = list;
        if (FindNeighbor(list.PreviousSibling, false) is { } previous && CanJoin(previous))
        {
            Move(list, previous, null);
            current = previous;
        }

        if (FindNeighbor(current.NextSibling, true) is not { } next || !CanJoin(next))
        {
            return current;
        }

        // The items after the new one keep the look of their list.
        if (current == list && !next.HasAttribute(HtmlAttribute.Start))
        {
            Move(list, next, next.FirstChild);
            return next;
        }

        Move(next, current, null);
        return current;

        bool CanJoin(Element neighbor)
        {
            return neighbor.Tag == list.Tag && (style is null || ListMarkers.Find(_session.Tree, neighbor) == style);
        }
    }

    // Moves all items to a place in another list. The lists can have different fonts and colors,
    // but the items keep theirs.
    private void Move(Element source, Element target, Node? reference)
    {
        foreach (var child in source.Children)
        {
            if (child is Element item)
            {
                InheritedFormat.KeepAll(_session.Tree, item, target);
            }
        }

        while (source.FirstChild is { } child)
        {
            target.InsertBefore(child, reference);
        }

        source.Remove();
    }

    // The list beside a place, if only spaces are between
    private static Element? FindNeighbor(Node? start, bool isForward)
    {
        var node = start;
        while (node is not null)
        {
            if (node is Element element)
            {
                return IsList(element)
                    ? element
                    : null;
            }

            if (node is Text text && !string.IsNullOrWhiteSpace(text.Data))
            {
                return null;
            }

            node = isForward
                ? node.NextSibling
                : node.PreviousSibling;
        }

        return null;
    }
}
