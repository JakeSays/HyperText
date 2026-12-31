using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Dom;

namespace HyperText.Editing.Content;

// Finds the paragraphs of a message.
internal sealed class ParagraphFinder
{
    private readonly ContentTree _tree;

    public ParagraphFinder(ContentTree tree)
    {
        _tree = tree;
    }

    // The visible paragraph with the position, or the closest one. The result is null if the
    // message does not have any.
    public Paragraph? FindVisible(DomPosition position)
    {
        var paragraph = Find(position);
        if (paragraph.IsVisible)
        {
            return paragraph;
        }

        if (FindClosedNode(position.Node) is { } closedNode)
        {
            // The search for a neighbor starts outside of hidden content.
            return FindVisible(DomPosition.GetBefore(closedNode));
        }

        if (CreateHolder(paragraph.Block) is { } holder)
        {
            return holder;
        }

        // A place after the last line break of a block belongs to the line before it.
        if (FindPrevious(position, paragraph.Block) is { Break: not null } previous && previous.Block == paragraph.Block)
        {
            return previous;
        }

        return FindNextFrom(FindNodeAfter(position))
            ?? FindPrevious(position, _tree.Root)
            ?? CreateHolder(_tree.Root);
    }

    // The paragraph at the position, which can be an invisible one between two blocks
    public Paragraph Find(DomPosition position)
    {
        var paragraph = FindLine(position, out var before);
        return !paragraph.IsVisible && before is not null && _tree.Classify(before) is ContentKind.BlockSymbol
            ? CreateSymbol(before)
            : paragraph;
    }

    // The same, but spaces after a block symbol are a line of their own.
    private Paragraph FindLine(DomPosition position, out Node? before)
    {
        ContainerNode parent;
        Node? after;
        if (FindClosedNode(position.Node) is { } closedNode)
        {
            parent = closedNode.Parent!;
            before = closedNode.PreviousSibling;
            after = closedNode;
        }
        else if (position.Node is ContainerNode container)
        {
            parent = container;
            after = GetChild(container, position.Offset);
            before = after is null
                ? container.LastChild
                : after.PreviousSibling;
        }
        else
        {
            parent = position.Node.Parent!;
            before = position.Node.PreviousSibling;
            after = position.Node;
        }

        if (after is not null && _tree.Classify(after) is ContentKind.BlockSymbol)
        {
            return CreateSymbol(after);
        }

        var leaves = new List<Node>();
        CollectBackward(parent, before, leaves);
        leaves.Reverse();
        var lineBreak = CollectForward(parent, after, leaves);
        return Create(_tree.FindBlock(parent), leaves, lineBreak);
    }

    // The next visible paragraph, or null after the last one.
    public Paragraph? FindNext(Paragraph paragraph)
    {
        return FindNextFrom(FindNodeAfter(paragraph));
    }

    // The previous visible paragraph, or null before the first one.
    public Paragraph? FindPrevious(Paragraph paragraph)
    {
        if (paragraph.Leaves.Count > 0 || paragraph.Break is not null)
        {
            return FindPrevious(paragraph.Start, _tree.Root);
        }

        return paragraph.Block == _tree.Root
            ? null
            : FindPrevious(DomPosition.GetBefore(paragraph.Block), _tree.Root);
    }

    // All visible paragraphs from the first to the last one
    public List<Paragraph> FindAll(Paragraph first, Paragraph last)
    {
        var paragraphs = new List<Paragraph> { first };
        var current = first;
        while (!current.IsSame(last) && FindNext(current) is { } next)
        {
            paragraphs.Add(next);
            current = next;
        }

        return paragraphs;
    }

    // The texts and symbols between two positions. A text that is only in part between them counts,
    // too.
    public List<Node> FindLeaves(DomPosition start, DomPosition end)
    {
        const string SingleSpace = " ";
        var leaves = new List<Node>();
        if (FindVisible(start) is not { } first || FindVisible(end) is not { } last)
        {
            return leaves;
        }

        foreach (var paragraph in FindAll(first, last))
        {
            foreach (var leaf in paragraph.Leaves)
            {
                var isInvisible = leaf is Text text && IsBlank(text) && text.Data != SingleSpace;
                if (!isInvisible && IsBetween(leaf, start, end))
                {
                    leaves.Add(leaf);
                }
            }
        }

        return leaves;
    }

    // The first text between two positions, or null
    public Text? FindFirstText(DomPosition start, DomPosition end)
    {
        for (var paragraph = FindVisible(start); paragraph is not null && paragraph.Start.CompareTo(end) < 0; paragraph = FindNext(paragraph))
        {
            foreach (var leaf in paragraph.Leaves)
            {
                if (leaf is Text text && !IsBlank(text) && IsBetween(text, start, end))
                {
                    return text;
                }
            }
        }

        return null;
    }

    // The first visible paragraph in an element, or null
    public Paragraph? FindFirstIn(Element element)
    {
        if (CreateHolder(element) is { } holder)
        {
            return holder;
        }

        return FindNextFrom(element.FirstChild) is { } paragraph && element.Contains(paragraph.Block)
            ? paragraph
            : null;
    }

    // All visible paragraphs in an element
    public List<Paragraph> FindAllIn(Element element)
    {
        var paragraphs = new List<Paragraph>();
        for (var paragraph = FindVisible(new DomPosition(element, 0)); paragraph is not null && element.Contains(paragraph.Block); paragraph = FindNext(paragraph))
        {
            paragraphs.Add(paragraph);
        }

        return paragraphs;
    }

    // Whether a paragraph only consists of something like a table or a horizontal line, which is
    // always alone on its line.
    public bool IsBlockSymbol(Paragraph paragraph)
    {
        return paragraph.Leaves.Count == 1 && _tree.Classify(paragraph.Leaves[0]) is ContentKind.BlockSymbol;
    }

    public Paragraph? FindFirst()
    {
        return FindNextFrom(_tree.Root.FirstChild) ?? CreateHolder(_tree.Root);
    }

    public Paragraph? FindLast()
    {
        return FindPrevious(new DomPosition(_tree.Root, _tree.Root.GetLength()), _tree.Root) ?? CreateHolder(_tree.Root);
    }

    // Whether nothing follows a line break until the next block. If its line has any content, the
    // user does not see the line break.
    public bool IsUseless(Node lineBreak)
    {
        var leaves = new List<Node>();
        var next = CollectForward(lineBreak.Parent!, lineBreak.NextSibling, leaves);
        return next is null && leaves.TrueForAll(leaf => leaf is Text text && IsBlank(text));
    }

    // Whether the line continues after a node.
    public bool HasContentAfter(Node node)
    {
        var leaves = new List<Node>();
        var next = CollectForward(node.Parent!, node.NextSibling, leaves);
        return next is not null || leaves.Exists(leaf => leaf is not Text text || !IsBlank(text));
    }

    // Whether a text only contains spaces that disappear in the layout.
    public bool IsBlank(Text text)
    {
        if (!_tree.CollapsesSpaces(text))
        {
            return text.Length == 0;
        }

        var keepsBreaks = _tree.GetStyle(text).Text.WhiteSpaceCollapse is CssValueKeyword.PreserveBreaks;
        foreach (var character in text.Data)
        {
            if (!AsciiWhiteSpace.Contains(character) || (keepsBreaks && character == '\n'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsBetween(Node leaf, DomPosition start, DomPosition end)
    {
        var leafStart = leaf is Text
            ? new DomPosition(leaf, 0)
            : DomPosition.GetBefore(leaf);
        var leafEnd = leaf is Text text
            ? new DomPosition(leaf, text.Length)
            : DomPosition.GetAfter(leaf);
        return leafEnd.CompareTo(start) > 0 && leafStart.CompareTo(end) < 0;
    }

    private static Node? GetChild(ContainerNode container, int index)
    {
        var child = container.FirstChild;
        for (var i = 0; i < index && child is not null; i++)
        {
            child = child.NextSibling;
        }

        return child;
    }

    // The outermost element around a node that cannot contain a caret, or null
    private Node? FindClosedNode(Node node)
    {
        Node? result = null;
        for (var current = node; current is not null && current != _tree.Root; current = current.Parent)
        {
            var isClosed = _tree.Classify(current) is
                ContentKind.Hidden or
                ContentKind.LineBreak or
                ContentKind.Symbol or
                ContentKind.BlockSymbol;
            if (isClosed)
            {
                result = current;
            }
        }

        return result;
    }

    private Node? FindNodeAfter(Paragraph paragraph)
    {
        Node last = paragraph.Block;
        if (paragraph.Break is not null)
        {
            last = paragraph.Break;
        }
        else if (paragraph.Leaves.Count > 0)
        {
            last = paragraph.Leaves[^1];
        }

        return last == _tree.Root
            ? null
            : last.GetNextSkippingChildren(_tree.Root);
    }

    private Node? FindNodeAfter(DomPosition position)
    {
        if (position.Node is ContainerNode container && GetChild(container, position.Offset) is { } child)
        {
            return child;
        }

        return position.Node == _tree.Root
            ? null
            : position.Node.GetNextSkippingChildren(_tree.Root);
    }

    // Finds the first visible paragraph that starts with the node or after it.
    private Paragraph? FindNextFrom(Node? start)
    {
        var node = start;
        while (node is not null)
        {
            var kind = _tree.Classify(node);
            if (kind is ContentKind.Inline or ContentKind.Block)
            {
                if (kind is ContentKind.Block && CreateHolder((Element)node) is { } holder)
                {
                    return holder;
                }

                node = node.GetNext(_tree.Root);
                continue;
            }

            if (kind is not ContentKind.Hidden)
            {
                var paragraph = FindLine(DomPosition.GetBefore(node), out _);
                if (paragraph.IsVisible)
                {
                    return paragraph;
                }

                node = paragraph.Leaves[^1];
            }

            node = node.GetNextSkippingChildren(_tree.Root);
        }

        return null;
    }

    // Finds the last visible paragraph that ends before the start of another one. The search stays
    // within an element.
    private Paragraph? FindPrevious(DomPosition start, Element limit)
    {
        ContainerNode parent;
        Node? before;
        if (start.Node is ContainerNode container)
        {
            parent = container;
            before = start.Offset == 0
                ? null
                : GetChild(container, start.Offset - 1);
        }
        else
        {
            parent = start.Node.Parent!;
            before = start.Node.PreviousSibling;
        }

        while (true)
        {
            if (before is null)
            {
                if (parent == limit)
                {
                    return null;
                }

                before = parent.PreviousSibling;
                parent = parent.Parent!;
                continue;
            }

            var kind = _tree.Classify(before);
            if (kind is ContentKind.Inline or ContentKind.Block)
            {
                if (kind is ContentKind.Block && CreateHolder((Element)before) is { } holder)
                {
                    return holder;
                }

                parent = (ContainerNode)before;
                before = parent.LastChild;
                continue;
            }

            if (kind is not ContentKind.Hidden)
            {
                var paragraph = FindLine(DomPosition.GetBefore(before), out _);
                if (paragraph.IsVisible)
                {
                    return paragraph;
                }

                before = paragraph.Leaves[0];
                parent = before.Parent!;
            }

            before = before.PreviousSibling;
        }
    }

    // Some elements have a line of their own even if they are empty. The result is null for all
    // others.
    private Paragraph? CreateHolder(Element element)
    {
        return _tree.HasHeightWithoutContent(element) && !HasVisibleContent(element)
            ? new Paragraph(element, [], null, true, true)
            : null;
    }

    private bool HasVisibleContent(Element element)
    {
        var node = element.FirstChild;
        while (node is not null)
        {
            var kind = _tree.Classify(node);
            switch (kind)
            {
                case ContentKind.Text:
                    if (!IsBlank((Text)node))
                    {
                        return true;
                    }

                    break;
                case ContentKind.LineBreak:
                case ContentKind.Symbol:
                case ContentKind.BlockSymbol:
                    return true;
                case ContentKind.Block:
                    if (_tree.HasHeightWithoutContent((Element)node))
                    {
                        return true;
                    }

                    break;
                case ContentKind.Hidden:
                case ContentKind.Inline:
                    break;
                default:
                    throw new InvalidOperationException("The kind of the content is not defined.");
            }

            node = kind is ContentKind.Inline or ContentKind.Block
                ? node.GetNext(element)
                : node.GetNextSkippingChildren(element);
        }

        return false;
    }

    private Paragraph CreateSymbol(Node symbol)
    {
        return new Paragraph(_tree.FindBlock(symbol.Parent!), [symbol], null, true, false);
    }

    private Paragraph Create(Element block, List<Node> leaves, Node? lineBreak)
    {
        var isEmpty = leaves.TrueForAll(leaf => leaf is Text text && IsBlank(text));
        return new Paragraph(block, leaves, lineBreak, !isEmpty || lineBreak is not null, isEmpty);
    }

    // Collects the content before a place, up to a line break or the edge of a block. The last one
    // comes first.
    private void CollectBackward(ContainerNode start, Node? startBefore, List<Node> leaves)
    {
        var parent = start;
        var before = startBefore;
        while (true)
        {
            if (before is null)
            {
                if (IsBlock(parent))
                {
                    return;
                }

                before = parent.PreviousSibling;
                parent = parent.Parent!;
                continue;
            }

            switch (_tree.Classify(before))
            {
                case ContentKind.Text:
                case ContentKind.Symbol:
                    leaves.Add(before);
                    before = before.PreviousSibling;
                    break;
                case ContentKind.Hidden:
                    before = before.PreviousSibling;
                    break;
                case ContentKind.Inline:
                    parent = (ContainerNode)before;
                    before = parent.LastChild;
                    break;
                case ContentKind.LineBreak:
                case ContentKind.BlockSymbol:
                case ContentKind.Block:
                    return;
                default:
                    throw new InvalidOperationException("The kind of the content is not defined.");
            }
        }
    }

    // The same for the content after the place. The result is the line break at the end, or null.
    private Node? CollectForward(ContainerNode start, Node? startAfter, List<Node> leaves)
    {
        var parent = start;
        var after = startAfter;
        while (true)
        {
            if (after is null)
            {
                if (IsBlock(parent))
                {
                    return null;
                }

                after = parent.NextSibling;
                parent = parent.Parent!;
                continue;
            }

            switch (_tree.Classify(after))
            {
                case ContentKind.Text:
                case ContentKind.Symbol:
                    leaves.Add(after);
                    after = after.NextSibling;
                    break;
                case ContentKind.Hidden:
                    after = after.NextSibling;
                    break;
                case ContentKind.Inline:
                    parent = (ContainerNode)after;
                    after = parent.FirstChild;
                    break;
                case ContentKind.LineBreak:
                    return after;
                case ContentKind.BlockSymbol:
                case ContentKind.Block:
                    return null;
                default:
                    throw new InvalidOperationException("The kind of the content is not defined.");
            }
        }
    }

    private bool IsBlock(ContainerNode node)
    {
        return node == _tree.Root || _tree.Classify(node) is ContentKind.Block;
    }
}
