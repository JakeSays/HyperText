using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Positions;

// All texts and images of a page in the order of the document. The order on the screen can be a
// different one, for example for floating boxes. The selection, copying and searching use this.
// After a change of the document, only the last page can use its index.
internal sealed partial class PageText
{
    // The number of the last page of any document
    private static int _lastNumber;

    // Creates the sections, or is null if the tree does not keep its boxes.
    private readonly PageTextSectionBuilder? _sectionBuilder;

    // The boxes and letters that do not belong to a section
    private readonly PageTextCollector _collector;
    private readonly PageTextParts _parts = new();

    // The parts in each node outside the sections, as the number of the first one and of the one
    // after the last. Texts that lack a part are missing.
    private readonly Dictionary<Node, TextRange> _ranges = [];

    private readonly BoxFragment _page;

    // Distinguishes this page from all others.
    private readonly int _number = Interlocked.Increment(ref _lastNumber);

    // The boxes that hide their content completely, because they cut it off and do not have any
    // size. The value is null until somebody needs it.
    private HashSet<LayoutNode>? _closedBoxes;

    public Document Document { get; }

    public PageTextParts Parts => _parts;

    private PageText(LayoutTree tree, BoxFragment page, Func<SvgRootElement, List<LayoutBlock>>? findShapeTexts, int maximumSectionSize)
    {
        Document = tree.Document;
        _page = page;
        _sectionBuilder = tree.KeepsBoxes
            ? new PageTextSectionBuilder(maximumSectionSize)
            : null;
        Predicate<LayoutBox>? hasSection = _sectionBuilder is null
            ? null
            : HasSection;
        _collector = new PageTextCollector(findShapeTexts, hasSection);
    }

    // The fragment is the result of the layout of the whole tree. The function finds a block for
    // each text in the SVG image of a box.
    public static PageText Create(
        LayoutTree tree,
        BoxFragment page,
        Func<SvgRootElement, List<LayoutBlock>>? findShapeTexts = null,
        int maximumSectionSize = PageTextSectionBuilder.DefaultMaximumNodeCount)
    {
        var text = new PageText(tree, page, findShapeTexts, maximumSectionSize);
        text._collector.Collect(tree.Root);
        text.CollectParts(tree.Document);
        text._parts.Finish();
        text._collector.Parts.Clear();
        return text;
    }

    // The box of a node, or null if it is hidden or not in the document.
    public LayoutNode? FindBox(Node node)
    {
        return _collector.Boxes.GetValueOrDefault(node) ?? FindSection(node)?.FindBox(node);
    }

    // The same for a node that can also be a part of a text in an SVG image. The boxes around such
    // a node end with the text.
    public LayoutNode? FindTextNode(Node node)
    {
        return FindBox(node) ?? _collector.ShapeNodes.GetValueOrDefault(node);
    }

    // All nodes for which "FindBox" has a result
    public List<Node> FindBoxedNodes()
    {
        var nodes = new List<Node>(_collector.Boxes.Keys);
        _parts.AddBoxedNodes(nodes);
        return nodes;
    }

    // The box of the SVG image that contains the text of a block, or null for the text of the page
    // itself.
    public LayoutNode? FindDrawing(LayoutNode block)
    {
        return _collector.Drawings.GetValueOrDefault(block);
    }

    public bool IsClosed(LayoutNode box)
    {
        if (_closedBoxes is null)
        {
            _closedBoxes = [];
            CollectClosedBoxes(_page, _closedBoxes);
        }

        return _closedBoxes.Contains(box);
    }

    // The parts in a node, as the number of the first one and of the one after the last
    public TextRange FindParts(Node node)
    {
        return FindRange(node) ?? default;
    }

    // The start of a text in a block of its own, or null for nearly all texts. The usual part
    // contains the characters after it.
    public PageTextPart? FindLetter(Node node)
    {
        return _collector.Letters.TryGetValue(node, out var letter)
            ? letter
            : FindSection(node)?.FindLetter(node);
    }

    // The part with a character of the node. A place after the letter belongs to the usual part.
    public PageTextPart FindPart(PageTextPosition position)
    {
        var part = _parts[position.Part];
        return FindLetter(part.Node) is { } letter && position.Offset < letter.NodeEnd
            ? letter
            : part;
    }

    // The place of a position in the document, or null if its node is not a part of the document. A
    // position in a hidden text counts as the end of the visible text before.
    public PageTextPosition? FindPosition(DomPosition position)
    {
        if (FindRange(position.Node) is not { } range)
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
            if (index >= position.Offset && FindRange(child) is { } childRange)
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

    // A letter can consist of several characters, such as an emoji. A place inside a letter
    // moves to its end.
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
            start += TextElements.FindLength(text.AsSpan(start));
        }

        return start;
    }

    // The parts in a node, or null if it is not displayed
    private TextRange? FindRange(Node node)
    {
        return FindKnownRange(node) ?? FindEmptyRange(node);
    }

    private TextRange? FindKnownRange(Node node)
    {
        return _ranges.TryGetValue(node, out var range)
            ? range
            : FindSection(node)?.FindRange(node);
    }

    // The place of a node that the index does not contain, because nothing in it is visible. It is
    // directly after the nodes before.
    private TextRange? FindEmptyRange(Node node)
    {
        if (node.GetComposedParent() is not { } parent || parent != node.Parent)
        {
            return null;
        }

        for (var previous = node.PreviousSibling; previous is not null; previous = previous.PreviousSibling)
        {
            if (FindKnownRange(previous) is { } range)
            {
                return new TextRange(range.End, range.End);
            }
        }

        return FindRange(parent) is { } parentRange
            ? new TextRange(parentRange.Start, parentRange.Start)
            : null;
    }

    // The section with a node, or null
    private PageTextSection? FindSection(Node node)
    {
        if (_sectionBuilder is null)
        {
            return null;
        }

        for (var current = node; current is not null; current = (current as ShadowRoot)?.Host ?? current.GetComposedParent())
        {
            if (PageTextSectionBuilder.FindBox(current)?.TextSection is { } section && section.PageNumber == _number)
            {
                return section;
            }
        }

        return null;
    }

    // Creates the section of a box unless it still has one. The result is false if its content has
    // to be a part of the page itself.
    private bool HasSection(LayoutBox box)
    {
        if (box.TextSection is null && box is { Source: Element element, PseudoElement: null } && PageTextSectionBuilder.FindBox(element) == box)
        {
            box.TextSection = _sectionBuilder!.Build(box, element);
        }

        if (box.TextSection is not { } section)
        {
            return false;
        }

        section.PageNumber = _number;
        return true;
    }

    private void CollectParts(Node node)
    {
        if (PageTextSectionBuilder.FindBox(node)?.TextSection is { } section && section.PageNumber == _number)
        {
            _parts.Add(section);
            return;
        }

        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var start = _parts.Count;
        if (_collector.Parts.TryGetValue(node, out var part))
        {
            _parts.Add(part);
        }
        else if (node is CharacterData && node.GetComposedParent() == node.Parent)
        {
            return;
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

    private static void CollectClosedBoxes(BoxFragment box, HashSet<LayoutNode> closedBoxes)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box.Style.HasClippedOverflow && box.Size.IsEmpty && box.Node is LayoutBox { IsWindowScroller: false })
        {
            closedBoxes.Add(box.Node);
        }

        foreach (var child in box.Children)
        {
            CollectClosedBoxes(child.Fragment, closedBoxes);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } atomicBox)
            {
                CollectClosedBoxes(atomicBox, closedBoxes);
            }
        }
    }
}
