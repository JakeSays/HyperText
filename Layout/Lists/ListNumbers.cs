// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Style;

namespace HyperText.Layout.Lists;

// The numbers of list items, while the tree builder goes through the document.
internal sealed class ListNumbers
{
    // The number of the last item of each list. The key can also be another element, if its items
    // are not in a list.
    private readonly Dictionary<Node, int> _lastNumbers = [];

    // The elements between a list and its items
    private readonly HashSet<Node> _itemContainers = [];

    // The number that the first item of a list adds its step to
    public static int GetNumberBefore(OrderedListElement list)
    {
        var step = GetStep(list);
        if (NumberRules.ParseInteger(list.GetAttribute(HtmlAttribute.Start)) is { } number and >= int.MinValue and <= int.MaxValue)
        {
            return CounterChange.Add((int)number, -step);
        }

        var start = list.IsReversed
            ? CountItems(list)
            : 1;
        return CounterChange.Add(start, -step);
    }

    // The usual difference between an item and the one before it
    public static int GetItemStep(Element item)
    {
        return GetStep(FindList(item));
    }

    // The number of the next item. The caller has to do this for every item in the order of the
    // document.
    public int AddItem(Element item, ComputedStyle style)
    {
        return AddItem(item.GetComposedParent(), FindList(item), item, style);
    }

    // The same for an item that is generated content of an element. The element can be the list.
    public int AddPart(Element element, ComputedStyle style)
    {
        var list = IsList(element)
            ? element
            : FindOuterList(element) ?? element;
        return AddItem(element, list, null, style);
    }

    // Whether an element contains items of a list outside it. Their numbers depend on the items
    // before the element.
    public bool ContainsOuterItems(Element element)
    {
        return _itemContainers.Contains(element);
    }

    private static int GetStep(Node list)
    {
        return list is OrderedListElement { IsReversed: true }
            ? -1
            : 1;
    }

    // The list around the item. If the item is not in a list, the numbers relate to the parent.
    private static Node FindList(Element item)
    {
        return FindOuterList(item) ?? item.GetComposedParent() ?? item;
    }

    private static Node? FindOuterList(Element element)
    {
        for (var node = element.GetComposedParent(); node is not null; node = node.GetComposedParent())
        {
            if (IsList(node))
            {
                return node;
            }
        }

        return null;
    }

    private static bool IsList(Node node)
    {
        if (node.RenderingData is not ElementStyle { Style: var style } || style.Box.Display.IsContents || style.Box.Display.IsNone)
        {
            return false;
        }

        return node is OrderedListElement or UnorderedListElement or MenuElement || CounterScopes.HasStyleContainment(style);
    }

    // The items of a list, but not those of the lists inside it
    private static int CountItems(OrderedListElement list)
    {
        var count = CountParts(list);
        var nodes = new Stack<Node>();
        nodes.Push(list);
        while (nodes.TryPop(out var parent))
        {
            foreach (var child in parent.ComposedChildren)
            {
                if (child.RenderingData is not ElementStyle { Style.Box.Display: { IsNone: false } display } || IsList(child))
                {
                    continue;
                }

                if (display.IsListItem)
                {
                    count++;
                }

                count += CountParts(child);
                nodes.Push(child);
            }
        }

        return count;
    }

    // The items that are generated content of an element
    private static int CountParts(Node node)
    {
        if (node.RenderingData is not ElementStyle style)
        {
            return 0;
        }

        var count = 0;
        foreach (var part in style.PseudoElements)
        {
            var isItem = part.PseudoElement is CssPseudoElement.Before or CssPseudoElement.After
                && part.Style.Box.Display.IsListItem
                && part.Style.Rare.Content is not CssKeywordValue;
            if (isItem)
            {
                count++;
            }
        }

        return count;
    }

    // The item is null for generated content.
    private int AddItem(Node? parent, Node list, Element? item, ComputedStyle style)
    {
        var number = FindNumber(item, style, list);
        _lastNumbers[list] = number;
        for (var node = parent; node is not null && node != list; node = node.GetComposedParent())
        {
            _itemContainers.Add(node);
        }

        return number;
    }

    private int FindNumber(Element? item, ComputedStyle style, Node list)
    {
        var step = GetStep(list);
        var change = CounterChange.Find(CounterChange.FindAll(style), CounterChange.ListItemName);
        if (change?.Number is not null)
        {
            return change.CombinedNumber;
        }

        if (change?.Increment is not null)
        {
            step = change.CombinedNumber;
        }

        if (item is ListItemElement
            && NumberRules.ParseInteger(item.GetAttribute(HtmlAttribute.Value)) is { } number and >= int.MinValue and <= int.MaxValue)
        {
            return (int)number;
        }

        if (!_lastNumbers.TryGetValue(list, out var previous))
        {
            previous = list is OrderedListElement orderedList
                ? GetNumberBefore(orderedList)
                : 0;
        }

        return CounterChange.Add(previous, step);
    }
}
