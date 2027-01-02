using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Commands;

// Starts new lines.
internal sealed class LineEditor
{
    private readonly EditSession _session;

    public LineEditor(EditSession session)
    {
        _session = session;
    }

    // Adds a line break within the current block.
    public void InsertBreak()
    {
        var paragraph = _session.PrepareParagraph(out var index);
        var lineBreak = _session.Document.CreateElement(HtmlTag.Br);
        TextInserter.InsertNode(lineBreak, _session.LeaveLink(paragraph, index));

        // The last line break of a block does not start a new line, so this needs a second one.
        if (!_session.Paragraphs.HasContentAfter(lineBreak))
        {
            lineBreak.Parent!.InsertBefore(_session.Document.CreateElement(HtmlTag.Br), lineBreak.NextSibling);
        }

        Balance(DomPosition.GetBefore(lineBreak));
        Balance(DomPosition.GetAfter(lineBreak));
        SetCaret(DomPosition.GetAfter(lineBreak));
    }

    // Starts a new paragraph with the content after the caret. At the start of the first table,
    // this can also be a line before the table.
    public void InsertParagraph(bool canLeaveTable = true)
    {
        var paragraph = _session.PrepareParagraph(out var index);
        if (canLeaveTable && index == 0 && FindTableAtStart(paragraph) is { } table)
        {
            InsertLineBefore(table);
            return;
        }

        var quotes = new QuoteEditor(_session);
        if (quotes.FindQuote(paragraph) is not null && (paragraph.IsEmpty || _session.Options.SplitQuotes))
        {
            quotes.Split(paragraph, index);
            return;
        }

        if (paragraph.Block is PreformattedElement)
        {
            InsertBreak();
            return;
        }

        var lists = new ListEditor(_session);
        if (paragraph.IsEmpty && lists.FindItem(paragraph) is { } item && IsOnlyLine(paragraph, item))
        {
            // The user is done with the list.
            var keeper = new SelectionKeeper(_session);
            lists.Lift(item);
            keeper.Restore();
            return;
        }

        if (paragraph.IsEmpty && paragraph.Block is { Tag: HtmlTag.Dt or HtmlTag.Dd, Parent: Element { Tag: HtmlTag.Dl } definitions } && IsOnlyLine(paragraph, paragraph.Block))
        {
            LeaveDefinitions(paragraph.Block, definitions);
            return;
        }

        Split(paragraph, index);
    }

    // Divides the line at the caret, which is at the start of the second part at the end. This is
    // the same everywhere, in contrast to the Enter key.
    public void SplitLine()
    {
        var paragraph = _session.PrepareParagraph(out var index);
        Split(paragraph, index);
    }

    // Whether the content of the block belongs together, so that another block of the same kind can
    // follow it.
    public bool IsSplittable(Element block)
    {
        if (block == _session.Root || _session.Tree.IsFrame(block))
        {
            return false;
        }

        if (block is ListItemElement or ParagraphElement or HeadingElement or PreformattedElement)
        {
            return true;
        }

        // An element around several blocks is a part of the message, and the new line belongs to
        // the same part.
        return block is DivElement or { Tag: HtmlTag.Address or HtmlTag.Dt or HtmlTag.Dd }
            && !DocumentParts.IsPart(block)
            && !ContainsBlock(block);
    }

    // Turns an empty line of a list of definitions into a normal one.
    private void LeaveDefinitions(Element line, Element definitions)
    {
        new BlockEditor(_session).Isolate(line, line, definitions.Parent!);
        StructureEditor.Unwrap(definitions);
        var block = BlockEditor.Rename(line, _session.Options.LineTag);
        if (block.FirstChild is null)
        {
            block.AppendChild(_session.Document.CreateElement(HtmlTag.Br));
        }

        SetCaret(new DomPosition(block, 0));
    }

    // The outermost table if it is the first thing in the message and starts with the paragraph, or
    // null
    private Element? FindTableAtStart(Paragraph paragraph)
    {
        if (_session.Paragraphs.FindPrevious(paragraph) is not null)
        {
            return null;
        }

        Element? table = null;
        for (var element = paragraph.Block; element is not null && element != _session.Root; element = element.ParentElement)
        {
            if (element is TableElement)
            {
                table = element;
            }
        }

        return table;
    }

    // The user cannot place the caret before a table, so this is the only way to write something
    // there.
    private void InsertLineBefore(Element table)
    {
        var line = _session.CreateLine();
        table.Parent!.InsertBefore(line, table);
        _session.ApplyDefaultFormat(line);
        SetCaret(new DomPosition(line, 0));
    }

    private void Split(Paragraph paragraph, int index)
    {
        // An empty cell of a table has a height, but does not have a line yet.
        var block = paragraph.Block;
        if (paragraph.Leaves.Count == 0 && paragraph.Break is null)
        {
            _session.EnsureLine(new DomPosition(block, 0));
            paragraph = _session.Paragraphs.FindFirstIn(block)!;
        }

        if (paragraph.IsEmpty && block is HeadingElement && IsOnlyLine(paragraph, block))
        {
            AddLineAfter(block);
        }
        else if (IsSplittable(block))
        {
            _session.RemoveUselessBreak(paragraph);
            SplitBlock(_session.Paragraphs.Find(paragraph.FindPosition(index)), index);
        }
        else
        {
            AddBlock(paragraph, index);
        }
    }

    // Normal text follows a heading, also an empty one.
    private void AddLineAfter(Element heading)
    {
        var line = _session.CreateLine();
        heading.Parent!.InsertBefore(line, heading.NextSibling);
        _session.ApplyDefaultFormat(line);
        SetCaret(new DomPosition(line, 0));
    }

    // Whether an element does not contain any other paragraph.
    private bool IsOnlyLine(Paragraph paragraph, Element element)
    {
        return _session.Paragraphs.FindFirstIn(element)?.IsSame(paragraph) is true
            && (_session.Paragraphs.FindNext(paragraph) is not { } next || !element.Contains(next.Block));
    }

    private bool ContainsBlock(Element block)
    {
        foreach (var node in block.Descendants)
        {
            if (_session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol)
            {
                return true;
            }
        }

        return false;
    }

    // Puts a line break at a position, alone in copies of the inline elements around it. The result
    // is the outermost of these copies. It is the right content for an empty line, because what the
    // user types there has the same look.
    private Node Separate(Paragraph paragraph, int index)
    {
        var marker = _session.Document.CreateElement(HtmlTag.Br);
        TextInserter.InsertNode(marker, _session.LeaveLink(paragraph, index));
        StructureEditor.SplitBefore(marker, paragraph.Block);
        return StructureEditor.SplitAfter(marker, paragraph.Block);
    }

    private void SplitBlock(Paragraph paragraph, int index)
    {
        var block = paragraph.Block;
        var line = Separate(paragraph, index);
        var nodesBefore = CollectSiblings(line.PreviousSibling, false);
        var nodesAfter = CollectSiblings(line.NextSibling, true);
        line.Remove();
        if (!_session.HasVisibleContent(nodesBefore) && _session.HasVisibleContent(nodesAfter))
        {
            // The content keeps its block, and an empty one goes before it.
            foreach (var node in nodesBefore)
            {
                node.Remove();
            }

            var empty = CloneBlock(block);
            empty.AppendChild(line);
            block.Parent!.InsertBefore(empty, block);
            SetCaret(new DomPosition(block, 0));
            return;
        }

        var hasContentAfter = _session.HasVisibleContent(CollectLine(nodesAfter));
        var following = block is HeadingElement && !hasContentAfter
            ? _session.Document.CreateElement(_session.Options.LineTag)
            : CloneBlock(block);
        block.Parent!.InsertBefore(following, block.NextSibling);
        new BlockEditor(_session).CompleteItem(following);
        if (following.Tag != block.Tag)
        {
            _session.ApplyDefaultFormat(following);
        }

        foreach (var node in nodesAfter)
        {
            following.AppendChild(node);
        }

        if (!hasContentAfter)
        {
            var newLine = block is HeadingElement
                ? _session.Document.CreateElement(HtmlTag.Br)
                : line.Clone(true);
            following.InsertBefore(newLine, following.FirstChild);
            RemoveInvisibleSiblings(newLine);
        }

        // If nothing is before the caret, the first block ends with an empty line.
        if (index == 0)
        {
            block.AppendChild(line);
        }

        _session.ProtectLater(following);
        Complete(DomPosition.GetAfter(block.LastChild!), new DomPosition(following, 0));
    }

    // The nodes before the first block
    private List<Node> CollectLine(List<Node> nodes)
    {
        var end = nodes.FindIndex(node => _session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol);
        return end < 0
            ? nodes
            : nodes.GetRange(0, end);
    }

    // Puts the rest of the line into a block of its own.
    private void AddBlock(Paragraph paragraph, int index)
    {
        var blocks = new BlockEditor(_session);
        var container = paragraph.Block;
        var block = _session.Document.CreateElement(ListEditor.GetContentTag(container, _session.Options));
        if (paragraph.IsEmpty)
        {
            var lastNode = StructureEditor.IsolateParagraph(paragraph)[^1];
            container.InsertBefore(block, lastNode.NextSibling);
            block.AppendChild(lastNode.Clone(true));
            blocks.CompleteItem(block);
            blocks.MakeRoom(block);
            SetCaret(new DomPosition(block, 0));
            return;
        }

        var line = Separate(paragraph, index);
        if (paragraph.Break is not null)
        {
            StructureEditor.SplitAfter(paragraph.Break, container);
        }

        var rest = new List<Node>();
        for (var node = line.NextSibling; node is not null; node = node.NextSibling)
        {
            if (_session.Tree.Classify(node) is ContentKind.Block or ContentKind.BlockSymbol)
            {
                break;
            }

            rest.Add(node);
            if (paragraph.Break is not null && node.Contains(paragraph.Break))
            {
                break;
            }
        }

        // The content of the line, or a block symbol such as a horizontal line
        var content = line.NextSibling;
        container.InsertBefore(block, line);
        if (index == 0 && content is not null)
        {
            block.AppendChild(line);
            blocks.CompleteItem(block);
            blocks.MakeRoom(block);
            SetCaret(DomPosition.GetBefore(content));
            return;
        }

        foreach (var node in rest)
        {
            block.AppendChild(node);
        }

        if (_session.HasVisibleContent(rest) && !IsOnlyBreak(rest, paragraph.Break))
        {
            line.Remove();
        }
        else
        {
            RemoveChildren(block);
            block.AppendChild(line);
        }

        blocks.CompleteItem(block);
        blocks.MakeRoom(block);
        Complete(DomPosition.GetBefore(block), new DomPosition(block, 0));
    }

    // Whether the rest of a line only consists of the line break at its end.
    private bool IsOnlyBreak(List<Node> nodes, Node? lineBreak)
    {
        if (lineBreak is null)
        {
            return false;
        }

        var paragraph = _session.Paragraphs.Find(DomPosition.GetBefore(lineBreak));
        return paragraph.IsEmpty && nodes.Exists(node => node.Contains(lineBreak));
    }

    private static Element CloneBlock(Element block)
    {
        var clone = StructureEditor.CloneEmpty(block);

        // The number of a list item only belongs to the first one.
        clone.RemoveAttribute(HtmlAttribute.Value);
        return clone;
    }

    private static List<Node> CollectSiblings(Node? start, bool isForward)
    {
        var nodes = new List<Node>();
        var node = start;
        while (node is not null)
        {
            nodes.Add(node);
            node = isForward
                ? node.NextSibling
                : node.PreviousSibling;
        }

        return nodes;
    }

    // Spaces and the like beside an empty line would only confuse later commands.
    private void RemoveInvisibleSiblings(Node node)
    {
        foreach (var sibling in CollectSiblings(node.Parent!.FirstChild, true))
        {
            if (sibling != node && !_session.HasVisibleContent([sibling]))
            {
                sibling.Remove();
            }
        }
    }

    private static void RemoveChildren(Element element)
    {
        while (element.LastChild is { } child)
        {
            child.Remove();
        }
    }

    // Cleans the two lines beside the new edge.
    private void Complete(DomPosition end, DomPosition start)
    {
        using var range = _session.Document.CreateRange();
        range.SetEnd(start.Node, start.Offset);
        range.SetStart(end.Node, end.Offset);
        if (_session.Paragraphs.FindVisible(end) is { } before)
        {
            _session.RemoveUselessBreak(before);
        }

        _session.RemoveUselessBreak(_session.Paragraphs.FindVisible(range.End)!);
        Balance(range.Start);
        Balance(range.End);
        SetCaret(range.End);
    }

    private void Balance(DomPosition position)
    {
        if (_session.Paragraphs.FindVisible(position) is { IsEmpty: false } paragraph)
        {
            _session.Spaces.Balance(paragraph);
        }
    }

    private void SetCaret(DomPosition position)
    {
        var paragraph = _session.Paragraphs.FindVisible(position)!;
        _session.SetCaret(paragraph.FindPosition(paragraph.FindIndex(position)));
    }
}
