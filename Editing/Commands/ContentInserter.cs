using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using Text = HyperText.Dom.Text;

namespace HyperText.Editing.Commands;

// Adds formatted content at the caret, for example from the clipboard. The first and the last
// paragraph become parts of the line with the caret, and all others go between them. The caret is
// after the new content at the end.
internal sealed class ContentInserter
{
    private readonly EditSession _session;
    private readonly ContentRemover _remover;
    private readonly LineEditor _lines;

    // The elements of the content, and those that keep the formats of moved text
    private readonly List<Element> _newElements = [];

    private ParagraphFinder Paragraphs => _session.Paragraphs;

    public ContentInserter(EditSession session)
    {
        _session = session;
        _remover = new ContentRemover(session);
        _lines = new LineEditor(session);
    }

    // The content has to be clean. It is empty at the end.
    public void Insert(DocumentFragment content)
    {
        foreach (var node in content.Descendants)
        {
            if (node is Element element)
            {
                _newElements.Add(element);
            }
        }

        if (ContainsLink(content))
        {
            MoveLinkIntoLines();
        }

        if (BlockTags.ContainsBlock(content))
        {
            InsertBlocks(content);
        }
        else
        {
            InsertInline(content);
        }

        RemoveUselessFormats();
    }

    // The content often has the same font as the text around it. The outer elements come first.
    private void RemoveUselessFormats()
    {
        var keeper = new SelectionKeeper(_session);
        foreach (var element in _newElements)
        {
            if (!_session.Root.Contains(element) || !element.HasAttributes)
            {
                continue;
            }

            InheritedFormat.RemoveUseless(_session.Tree, element);
            if (element is SpanElement && !element.HasAttributes)
            {
                StructureEditor.Unwrap(element);
            }
        }

        keeper.Restore();
    }

    private void InsertInline(DocumentFragment content)
    {
        if (content.LastChild is not { } last)
        {
            return;
        }

        var paragraph = _session.PrepareParagraph(out var index);
        var position = _session.LeaveLink(paragraph, index);
        if (ContainsLink(content) && FindAnchor(position.Node) is { } link)
        {
            position = SplitLink(link, position);
        }

        var reference = StructureEditor.SplitText(position);
        var parent = position.Node as ContainerNode ?? position.Node.Parent!;
        var first = content.FirstChild!;
        parent.InsertBefore(content, reference);
        using var start = CreateRange(DomPosition.GetBefore(first));
        using var end = CreateRange(DomPosition.GetAfter(last));
        if (Paragraphs.FindVisible(end.Start) is { } line)
        {
            _session.RemoveUselessBreak(line);
        }

        Balance(start.Start);
        Balance(end.Start);
        _session.SetCaret(end.Start);
        MoveCaretIntoLine();
    }

    private static bool ContainsLink(DocumentFragment content)
    {
        foreach (var node in content.Descendants)
        {
            if (node is AnchorElement)
            {
                return true;
            }
        }

        return false;
    }

    // The link around a node, or the target of a link, which is the same kind of element
    private AnchorElement? FindAnchor(Node node)
    {
        for (var current = node; current is not null && current != _session.Root; current = current.Parent)
        {
            if (current is AnchorElement anchor)
            {
                return anchor;
            }
        }

        return null;
    }

    // A link around whole paragraphs has to end where another link starts, and this would divide
    // the line with the caret. So the content of each line gets a link of its own before.
    private void MoveLinkIntoLines()
    {
        if (FindAnchor(_session.Start.Node) is not { } link || !ContainsBlock(link))
        {
            return;
        }

        var keeper = new SelectionKeeper(_session);
        var newLinks = new List<Element>();
        AddLinks(link, link, newLinks);
        StructureEditor.Unwrap(link);
        if (newLinks.Count > 0 && link.GetAttribute(HtmlAttribute.Id) is { } identifier)
        {
            newLinks[0].SetAttribute(HtmlAttribute.Id, identifier);
        }

        keeper.Restore();
    }

    private void AddLinks(Element container, AnchorElement link, List<Element> newLinks)
    {
        var nodes = new List<Node>();
        var child = container.FirstChild;
        while (child is not null)
        {
            var next = child.NextSibling;
            var kind = _session.Tree.Classify(child);
            if (child is Element element && (kind is ContentKind.Block || ContainsBlock(element)))
            {
                AddLink(nodes, link, newLinks);
                AddLinks(element, link, newLinks);
            }
            else if (kind is not ContentKind.Hidden || nodes.Count > 0)
            {
                nodes.Add(child);
            }

            child = next;
        }

        AddLink(nodes, link, newLinks);
    }

    // Puts a copy of the link around a part of a line. The spaces between two paragraphs do not
    // need one. The list is empty after this.
    private void AddLink(List<Node> nodes, AnchorElement link, List<Element> newLinks)
    {
        if (nodes.Exists(HasContent))
        {
            var newLink = StructureEditor.CloneEmpty(link);
            StructureEditor.Wrap(newLink, nodes);
            newLinks.Add(newLink);
        }

        nodes.Clear();
    }

    // Whether a part of a line contains anything that can be a link.
    private bool HasContent(Node node)
    {
        if (IsVisible(node))
        {
            return true;
        }

        if (node is ContainerNode container)
        {
            foreach (var descendant in container.Descendants)
            {
                if (IsVisible(descendant))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsVisible(Node node)
    {
        return _session.Tree.Classify(node) switch
        {
            ContentKind.Text => !Paragraphs.IsBlank((Text)node),
            ContentKind.Symbol or ContentKind.BlockSymbol => true,
            ContentKind.Hidden or ContentKind.Inline or ContentKind.LineBreak or ContentKind.Block => false,
            _ => throw new InvalidOperationException("The kind of the content is not defined."),
        };
    }

    // Whether an element contains blocks, judged by the styles.
    private bool ContainsBlock(Element element)
    {
        foreach (var node in element.Descendants)
        {
            if (_session.Tree.Classify(node) is ContentKind.Block)
            {
                return true;
            }
        }

        return false;
    }

    // A link cannot contain another one. The result is the place between both parts of the old
    // link.
    private DomPosition SplitLink(AnchorElement link, DomPosition position)
    {
        var marker = _session.Document.CreateElement(HtmlTag.Br);
        TextInserter.InsertNode(marker, position);
        StructureEditor.SplitBefore(marker, link.Parent!);
        var part = StructureEditor.SplitAfter(marker, link.Parent!);
        var place = DomPosition.GetBefore(part);
        part.Remove();
        return place;
    }

    private void InsertBlocks(DocumentFragment content)
    {
        var isInLine = Paragraphs.FindVisible(_session.Start) is { IsEmpty: false };
        _lines.SplitLine();

        // The place between both parts of the line
        var next = Paragraphs.FindVisible(_session.Start)!;
        ContainerNode container = next.Block;
        Node? reference;
        if (_lines.IsSplittable(next.Block) && Paragraphs.FindFirstIn(next.Block)?.IsSame(next) is true)
        {
            container = next.Block.Parent!;
            reference = next.Block;
        }
        else
        {
            reference = StructureEditor.IsolateParagraph(next)[0];
        }

        if (ContainsLink(content) && FindAnchor(container) is { } link)
        {
            var place = SplitLink(link, DomPosition.GetBefore(reference));
            container = (ContainerNode)place.Node;
            reference = StructureEditor.FindChild(container, place.Offset);

            // The line with the caret is in another element now.
            _session.SetCaret(next.FindPosition(0));
        }

        var nodes = new List<Node>();
        while (content.FirstChild is { } child)
        {
            nodes.Add(child);
            container.InsertBefore(child, reference);
        }

        var blocks = CreateBlocks(nodes, next.Block);
        if (ListEditor.IsList(container))
        {
            blocks = CreateItems(blocks);
        }

        foreach (var block in blocks)
        {
            new BlockEditor(_session).MakeRoom(block);
        }

        // The rest of the line can be in another element now, but the caret is still before it.
        next = Paragraphs.FindVisible(_session.Start)!;
        if (isInLine && blocks is [var line] && IsLine(line) && IsLine(next.Block))
        {
            // The new text only becomes a part of the line, so the line stays what it is, for
            // example a heading.
            blocks = [ExchangeBlock(line, next.Block)];
        }

        JoinEnd(next, blocks.Count > 0);
        JoinStart(blocks);
    }

    private bool IsLine(Element block)
    {
        return _lines.IsSplittable(block) && block is not PreformattedElement && !BlockTags.ContainsBlock(block);
    }

    // Moves the content of a block to a new one that is like the model.
    private Element ExchangeBlock(Element block, Element model)
    {
        var newBlock = StructureEditor.CloneEmpty(model);
        var target = newBlock;
        var formats = CreateFormats(block, model, false);
        if (formats.HasAttributes)
        {
            newBlock.AppendChild(formats);
            target = formats;
        }

        while (block.FirstChild is { } child)
        {
            target.AppendChild(child);
        }

        block.Parent!.InsertBefore(newBlock, block);
        block.Remove();
        return newBlock;
    }

    // An inline element with the formats that text loses if it moves from one block to another
    private Element CreateFormats(Element block, Element newBlock, bool includesNewBlock)
    {
        var formats = _session.Document.CreateElement(HtmlTag.Span);
        InheritedFormat.KeepDefined(_session.Tree, block, newBlock, formats, includesNewBlock);
        _newElements.Add(formats);
        return formats;
    }

    // Prepares a paragraph for a move into another block. The line break at its end does not need
    // any formats.
    private void KeepFormats(Paragraph paragraph, Element newBlock, bool includesNewBlock)
    {
        var formats = CreateFormats(paragraph.Block, newBlock, includesNewBlock);
        if (!formats.HasAttributes)
        {
            return;
        }

        var nodes = StructureEditor.IsolateParagraph(paragraph);
        nodes.RemoveAll(node => node == paragraph.Break);
        if (nodes.Count > 0)
        {
            StructureEditor.Wrap(formats, nodes);
        }
    }

    // Creates an element for each line that lacks one, and removes the spaces between blocks.
    private List<Element> CreateBlocks(List<Node> nodes, Element model)
    {
        var blocks = new List<Element>();
        var line = new List<Node>();
        foreach (var node in nodes)
        {
            if (node is Element element && _session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol)
            {
                AddLine();
                blocks.Add(element);
            }
            else
            {
                line.Add(node);
            }
        }

        AddLine();
        return blocks;

        void AddLine()
        {
            if (_session.HasVisibleContent(line))
            {
                var wrapper = model is DivElement or ParagraphElement && !DocumentParts.IsPart(model) && !_session.Tree.IsFrame(model)
                    ? StructureEditor.CloneEmpty(model)
                    : _session.Document.CreateElement(_session.Options.LineTag);
                StructureEditor.Wrap(wrapper, line);
                blocks.Add(wrapper);
            }
            else
            {
                foreach (var node in line)
                {
                    node.Remove();
                }
            }

            line = [];
        }
    }

    // In a list, everything has to be an item. The items of other lists go directly into this one.
    private List<Element> CreateItems(List<Element> blocks)
    {
        var items = new List<Element>();
        foreach (var block in blocks)
        {
            if (ListEditor.IsList(block))
            {
                foreach (var child in block.Children)
                {
                    if (child is Element item)
                    {
                        items.Add(item);
                    }
                }

                StructureEditor.Unwrap(block);
            }
            else if (block is DivElement or ParagraphElement && !BlockTags.ContainsBlock(block))
            {
                items.Add(BlockEditor.Rename(block, HtmlTag.Li));
            }
            else if (block is ListItemElement)
            {
                items.Add(block);
            }
            else
            {
                var item = _session.Document.CreateElement(HtmlTag.Li);
                StructureEditor.Wrap(item, [block]);
                items.Add(item);
            }
        }

        return items;
    }

    // Joins the last new line with the rest of the old one. The caret is between them at the end.
    private void JoinEnd(Paragraph next, bool hasContent)
    {
        if (!hasContent || Paragraphs.FindPrevious(next) is not { } last || !CanJoin(last, next))
        {
            // After a table, the user can go on in the empty line.
            return;
        }

        if (next.IsEmpty)
        {
            _remover.RemoveParagraph(next, last.Block);
            _session.SetCaret(Paragraphs.Find(last.End).End);
            return;
        }

        KeepFormats(next, last.Block, true);
        _remover.Remove(last.End, next.Start);
    }

    // Joins the start of the old line with the first new one.
    private void JoinStart(List<Element> blocks)
    {
        if (blocks.Count == 0)
        {
            // Nothing is between the parts of the line.
            if (Paragraphs.FindVisible(_session.Start) is { } rest && Paragraphs.FindPrevious(rest) is { } start && CanJoin(start, rest))
            {
                _remover.Remove(start.End, rest.Start);
            }

            return;
        }

        if (FindFirstLine(blocks) is not { } first || Paragraphs.FindPrevious(first) is not { } previous)
        {
            return;
        }

        var keeper = new SelectionKeeper(_session);
        if (previous.IsEmpty)
        {
            _remover.RemoveParagraph(previous, first.Block);
        }
        else if (CanJoin(previous, first))
        {
            KeepFormats(first, previous.Block, false);
            _remover.Remove(previous.End, first.Start);
        }

        keeper.Restore();
    }

    // The first line in some blocks. Empty blocks do not have any.
    private Paragraph? FindFirstLine(List<Element> blocks)
    {
        foreach (var block in blocks)
        {
            var line = _session.Tree.Classify(block) is ContentKind.BlockSymbol
                ? Paragraphs.Find(DomPosition.GetBefore(block))
                : Paragraphs.FindFirstIn(block);
            if (line is not null)
            {
                return line;
            }
        }

        return null;
    }

    // Nothing can be in a line with a table or a horizontal line.
    private bool CanJoin(Paragraph first, Paragraph second)
    {
        var paragraphs = _session.Paragraphs;
        return _session.Tree.FindFrame(first.Block) == _session.Tree.FindFrame(second.Block)
            && !paragraphs.IsBlockSymbol(first)
            && !paragraphs.IsBlockSymbol(second);
    }

    private DomRange CreateRange(DomPosition position)
    {
        var range = _session.Document.CreateRange();
        range.SetStart(position.Node, position.Offset);
        range.Collapse(true);
        return range;
    }

    // Spaces at the edges of the content must neither disappear nor become visible twice.
    private void Balance(DomPosition position)
    {
        if (Paragraphs.FindVisible(position) is { } paragraph)
        {
            var index = paragraph.FindIndex(position);
            _session.Spaces.Balance(paragraph, index, index);
        }
    }

    private void MoveCaretIntoLine()
    {
        if (Paragraphs.FindVisible(_session.Start) is { } paragraph)
        {
            _session.SetCaret(paragraph.FindPosition(paragraph.FindIndex(_session.Start)));
        }
    }
}
