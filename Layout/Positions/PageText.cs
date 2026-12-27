using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Styles;

namespace Std.Html.Layout.Positions;

// All texts and images of a page in the order of the document. The order on the screen can be a different one, for example for
// floating boxes. The selection, copying and searching use this.
internal sealed partial class PageText
{
    private readonly List<PageTextPart> _parts = [];

    // The parts in each node, as the number of the first one and of the one after the last
    private readonly Dictionary<Node, TextRange> _ranges = [];

    // The box of each node that has one. Generated content does not count.
    private readonly Dictionary<Node, LayoutNode> _boxes = [];

    // The boxes that hide their content completely, because they cut it off and do not have any size.
    private readonly HashSet<LayoutNode> _closedBoxes = [];

    // Only during the creation: the parts before they are in the right order
    private readonly Dictionary<Node, PageTextPart> _unsortedParts = [];

    public Document Document { get; }

    public List<PageTextPart> Parts => _parts;

    private PageText(Document document)
    {
        Document = document;
    }

    // The fragment is the result of the layout of the whole tree.
    public static PageText Create(LayoutTree tree, BoxFragment page)
    {
        var text = new PageText(tree.Document);
        text.CollectBoxes(tree.Root);
        text.CollectParts(tree.Document);
        text.CollectClosedBoxes(page);
        text._unsortedParts.Clear();
        return text;
    }

    // The box of a node, or null if it is hidden or not in the document.
    public LayoutNode? FindBox(Node node)
    {
        return _boxes.GetValueOrDefault(node);
    }

    public bool IsClosed(LayoutNode box)
    {
        return _closedBoxes.Contains(box);
    }

    // The parts in a node, as the number of the first one and of the one after the last
    public TextRange FindParts(Node node)
    {
        return _ranges.GetValueOrDefault(node);
    }

    // The place of a position in the document, or null if its node is not a part of the document. A position in a hidden text
    // counts as the end of the visible text before.
    public PageTextPosition? FindPosition(DomPosition position)
    {
        if (!_ranges.TryGetValue(position.Node, out var range))
        {
            return null;
        }

        if (position.Node is not ContainerNode container)
        {
            if (!range.IsEmpty)
            {
                var offset = position.Node is CharacterData text
                    ? FindLetterEnd(text.Data, position.Offset)
                    : position.Offset;
                return new PageTextPosition(range.Start, offset);
            }

            return range.Start == 0
                ? default(PageTextPosition)
                : new PageTextPosition(range.Start - 1, _parts[range.Start - 1].Length);
        }

        var index = 0;
        foreach (var child in container.Children)
        {
            if (index >= position.Offset && _ranges.TryGetValue(child, out var childRange))
            {
                return new PageTextPosition(childRange.Start, 0);
            }

            index++;
        }

        // The end of a paragraph is something else than the start of the next one.
        return range.IsEmpty
            ? new PageTextPosition(range.Start, 0)
            : new PageTextPosition(range.End - 1, _parts[range.End - 1].Length);
    }

    // A letter can consist of several characters, such as an emoji. A place inside of a letter moves to its end.
    private static int FindLetterEnd(string text, int offset)
    {
        // Between two plain characters is always the start of a letter.
        var start = offset;
        while (start > 0 && start < text.Length && !(char.IsAscii(text[start - 1]) && char.IsAscii(text[start])))
        {
            start--;
        }

        while (start < offset)
        {
            start += StringInfo.GetNextTextElementLength(text.AsSpan(start));
        }

        return start;
    }

    private void CollectBoxes(LayoutNode node)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (node is { Source: { } source, PseudoElement: null })
        {
            _boxes.TryAdd(source, node);
            if (node is LayoutReplaced && !_unsortedParts.ContainsKey(source))
            {
                _unsortedParts.Add(source, new PageTextPart(source, node));
            }
        }

        if (node is LayoutBlock { HasLines: true } block)
        {
            CollectText(block.InlineContent);
        }

        if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                CollectBoxes(child);
            }
        }
    }

    private void CollectText(InlineContent content)
    {
        var units = content.Map.Units;
        var first = 0;
        while (first < units.Length)
        {
            var node = units[first].Node;
            var end = first + 1;
            while (end < units.Length && units[end].Node == node)
            {
                end++;
            }

            _unsortedParts[node] = new PageTextPart(node, FindNode(content, units[first]), content, first, end - first);
            first = end;
        }
    }

    // The box of a unit is that of the item with the same characters. A completely collapsed text lacks one, and the block serves
    // in its place.
    private static LayoutNode FindNode(InlineContent content, TextMapUnit unit)
    {
        var items = content.Items;
        var low = 0;
        var high = items.Count - 1;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (items[middle].End < unit.TextStart)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        for (var i = low; i < items.Count && items[i].Start <= unit.TextEnd; i++)
        {
            if (items[i].Node.Source == unit.Node)
            {
                return items[i].Node;
            }
        }

        return content.Block;
    }

    private void CollectParts(Node node)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var start = _parts.Count;
        if (_unsortedParts.TryGetValue(node, out var part))
        {
            _parts.Add(part);
        }

        foreach (var child in node.ComposedChildren)
        {
            CollectParts(child);
        }

        var range = new TextRange(start, _parts.Count);
        _ranges[node] = range;
        if (node is Element { ShadowRoot: { } shadowRoot })
        {
            _ranges[shadowRoot] = range;
        }
    }

    private void CollectClosedBoxes(BoxFragment box)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box.Style.HasClippedOverflow && box.Size.IsEmpty && box.Node is LayoutBox { IsWindowScroller: false })
        {
            _closedBoxes.Add(box.Node);
        }

        foreach (var child in box.Children)
        {
            CollectClosedBoxes(child.Fragment);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } atomicBox)
            {
                CollectClosedBoxes(atomicBox);
            }
        }
    }
}
