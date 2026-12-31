using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.Tables;
using HyperText.Layout.Positions;

namespace HyperText.Editing.Commands;

// Deletes parts of a message, and joins what remains.
internal sealed class ContentRemover
{
    private readonly EditSession _session;

    private ParagraphFinder Paragraphs => _session.Paragraphs;

    public ContentRemover(EditSession session)
    {
        _session = session;
    }

    // Deletes everything that is selected. The caret is at this place at the end. Selected cells
    // only lose their content.
    public void RemoveSelection()
    {
        if (_session.FindCells() is { } range)
        {
            ClearCells(range);
        }
        else if (!_session.IsCollapsed)
        {
            Remove(_session.Start, _session.End);
        }
    }

    // Removes everything from the paragraph with the caret. An empty line stays.
    public void RemoveParagraphContent()
    {
        if (Paragraphs.FindVisible(_session.Start) is { IsEmpty: false } paragraph)
        {
            Remove(paragraph.Start, paragraph.End);
        }
    }

    // Deletes everything between two positions.
    public void Remove(DomPosition start, DomPosition end)
    {
        var formats = FindFormats(start, end);
        var isWithinTable = start.Node is TableElement or TableSectionElement or TableRowElement;
        if (start.Node == end.Node && start.Node is ContainerNode container && !isWithinTable && IsBetweenBlocks(start) && IsBetweenBlocks(end))
        {
            RemoveBlocks(container, start.Offset, end.Offset);
        }
        else
        {
            RemoveContent(start, end);
        }

        KeepFormats(formats);
    }

    // Deletes a whole block, for example a table. The lines before and after it stay apart.
    public void RemoveBlock(Element block)
    {
        var container = block.Parent!;
        var before = Paragraphs.Find(DomPosition.GetBefore(block));
        var after = Paragraphs.Find(DomPosition.GetAfter(block));
        if (before is { IsVisible: true, Break: null } && after.IsVisible && before.Block == after.Block)
        {
            container.InsertBefore(_session.Document.CreateElement(HtmlTag.Br), block);
        }

        var index = block.GetIndex();
        RemoveBlocks(container, index, index + 1);
    }

    // Deletes the character before the caret, or the edge between two paragraphs.
    public void RemoveBackward(TextUnit unit)
    {
        var paragraph = _session.PrepareParagraph(out var index);
        if (index > 0)
        {
            var text = paragraph.GetText();
            var start = unit is TextUnit.Word
                ? TextWords.FindStart(text, index)
                : Graphemes.FindBackspaceStart(text, index);
            Remove(paragraph.FindPosition(start), paragraph.FindPosition(index));
            return;
        }

        if (LeaveContainer(paragraph))
        {
            return;
        }

        if (Paragraphs.FindPrevious(paragraph) is { } previous)
        {
            JoinWithPrevious(previous, paragraph);
        }
    }

    public void RemoveForward(TextUnit unit)
    {
        var paragraph = _session.PrepareParagraph(out var index);
        var text = paragraph.GetText();
        if (index < text.Length)
        {
            var end = unit is TextUnit.Word
                ? TextWords.FindEnd(text, index)
                : Graphemes.FindNext(text, index);
            Remove(paragraph.FindPosition(index), paragraph.FindPosition(end));
            return;
        }

        if (Paragraphs.FindNext(paragraph) is { } next)
        {
            JoinWithNext(paragraph, next);
        }
    }

    // Removes a paragraph together with its block, if the block does not contain anything else.
    public void RemoveParagraph(Paragraph paragraph, Node caretPlace)
    {
        foreach (var node in StructureEditor.IsolateParagraph(paragraph))
        {
            node.Remove();
        }

        _session.Structure.RemoveEmptyBlocks(paragraph.Block, caretPlace);
    }

    private void ClearCells(CellRange range)
    {
        var first = range.Cells[0].Element;
        var formats = FindFormats(new DomPosition(first, 0), new DomPosition(first, first.GetLength()));
        foreach (var cell in range.Cells)
        {
            Clear(cell.Element);
        }

        _session.SetCaret(_session.EnsureParagraph(new DomPosition(first, 0)).FindPosition(0));
        KeepFormats(formats);
    }

    // At the start of a line, the user sees the bullet or the border of the quote before the caret.
    // The result is true if the line had one.
    private bool LeaveContainer(Paragraph paragraph)
    {
        var lists = new ListEditor(_session);
        var quotes = new QuoteEditor(_session);
        var item = lists.FindItem(paragraph);
        var isBesideBullet = item is not null && lists.IsFirstInItem(paragraph, item);
        if (!isBesideBullet && (item is not null || quotes.FindQuote(paragraph) is null))
        {
            return false;
        }

        if (paragraph.Leaves.Count == 0 && paragraph.Break is null)
        {
            // The new element for the line only has a height with a line break.
            _session.EnsureLine(new DomPosition(paragraph.Block, 0));
        }

        var keeper = new SelectionKeeper(_session);
        if (item is not null)
        {
            lists.Lift(item);
        }
        else
        {
            quotes.Lift(paragraph);
        }

        keeper.Restore();
        return true;
    }

    // The formats of the first text between two positions
    private List<RemovedFormat> FindFormats(DomPosition start, DomPosition end)
    {
        var formats = new List<RemovedFormat>();
        if (Paragraphs.FindFirstText(start, end) is not { } text)
        {
            return formats;
        }

        var tree = _session.Tree;
        var link = _session.FindLink(text);
        foreach (var format in CharacterFormats.All)
        {
            var value = format.FindValue(tree, text);
            var isFromLink = link is not null && value == format.FindValueIn(tree, link);
            var valueOutside = isFromLink
                ? format.FindValueIn(tree, link!.ParentElement!)
                : value;
            formats.Add(new RemovedFormat(format, value, valueOutside));
        }

        return formats;
    }

    // Text that the user types instead of the deleted one gets the same look. If a whole link is
    // gone, its color and line do not belong to that.
    private void KeepFormats(List<RemovedFormat> formats)
    {
        if (!_session.IsCollapsed)
        {
            return;
        }

        var container = _session.FindContainer();
        var isInLink = _session.FindLink(container) is not null;
        if (formats.TrueForAll(format => format.Format.FindValueIn(_session.Tree, container) == format.FindValue(isInLink)))
        {
            return;
        }

        // Some formats also change others: small raised letters can have a size of their own. So
        // the new text needs all of them.
        foreach (var format in formats)
        {
            _session.Pending.Set(_session.Start, format.Format, format.FindValue(isInLink));
        }
    }

    private void RemoveContent(DomPosition start, DomPosition end)
    {
        using var range = _session.Document.CreateRange();
        range.SetEnd(end.Node, end.Offset);
        range.SetStart(start.Node, start.Offset);
        _session.NormalizeRange(range);
        if (Paragraphs.FindVisible(range.Start) is not { } first || Paragraphs.FindVisible(range.End) is not { } last)
        {
            return;
        }

        if (first.IsSame(last))
        {
            RemoveCharacters(first, first.FindIndex(range.Start), first.FindIndex(range.End));
            Complete(range);
            return;
        }

        RemoveAcross(first, last, range);
    }

    private bool IsBetweenBlocks(DomPosition position)
    {
        return !Paragraphs.Find(position).IsVisible;
    }

    // Deletes whole blocks, for example a table or everything. The caret goes to the next line.
    private void RemoveBlocks(ContainerNode container, int start, int end)
    {
        for (var i = end; i > start; i--)
        {
            StructureEditor.FindChild(container, i - 1)!.Remove();
        }

        using var range = _session.Document.CreateRange();
        range.SetEnd(container, start);
        range.Collapse();
        _session.Structure.RemoveEmptyBlocks(container);
        var position = range.Start;
        var paragraph = _session.EnsureParagraph(position);
        var isBefore = paragraph.End.CompareTo(position) <= 0;
        var caret = isBefore
            ? paragraph.End
            : paragraph.FindPosition(0);
        _session.SetCaret(caret);
    }

    private void JoinWithPrevious(Paragraph previous, Paragraph paragraph)
    {
        var tree = _session.Tree;
        if (tree.FindFrame(previous.Block) == tree.FindFrame(paragraph.Block))
        {
            if (Paragraphs.IsBlockSymbol(previous))
            {
                RemoveNode(previous.Leaves[0]);
            }
            else
            {
                Remove(previous.End, paragraph.Start);
            }

            return;
        }

        // The content of a cell never moves out of it. After a table, the first press selects the
        // table, and the second one deletes it.
        if (FindTableWithout(previous.Block, paragraph.Block) is not { } table)
        {
            return;
        }

        if (paragraph.IsEmpty)
        {
            RemoveParagraph(paragraph, previous.Block);
            _session.SetCaret(previous.End);
            return;
        }

        _session.Select(DomPosition.GetBefore(table), DomPosition.GetAfter(table));
    }

    private void JoinWithNext(Paragraph paragraph, Paragraph next)
    {
        var tree = _session.Tree;
        if (tree.FindFrame(next.Block) == tree.FindFrame(paragraph.Block))
        {
            if (Paragraphs.IsBlockSymbol(next))
            {
                RemoveNode(next.Leaves[0]);
            }
            else
            {
                Remove(paragraph.End, next.Start);
            }

            return;
        }

        if (FindTableWithout(next.Block, paragraph.Block) is { } table)
        {
            _session.Select(DomPosition.GetBefore(table), DomPosition.GetAfter(table));
        }
    }

    private void RemoveNode(Node node)
    {
        var parent = node.Parent!;
        node.Remove();
        _session.Structure.RemoveEmptyBlocks(_session.Structure.RemoveEmptyInlines(parent));
    }

    // The outermost table around the first block that does not contain the second one. An element
    // with columns, such as a flexbox, is the same for the user.
    private Element? FindTableWithout(Element inner, Element other)
    {
        Element? result = null;
        for (var element = inner; element is not null && element != _session.Root && !element.Contains(other); element = element.ParentElement)
        {
            if (element is TableElement || _session.Tree.HasColumns(element))
            {
                result = element;
            }
        }

        return result;
    }

    // Deletes some characters of a paragraph, and the inline elements that become empty.
    private void RemoveCharacters(Paragraph paragraph, int start, int end)
    {
        var index = 0;
        foreach (var leaf in paragraph.Leaves)
        {
            var length = Paragraph.GetLength(leaf);
            var leafStart = int.Max(start - index, 0);
            var leafEnd = int.Min(end - index, length);
            index += length;
            if (leafStart >= leafEnd)
            {
                continue;
            }

            if (leafEnd - leafStart < length)
            {
                ((Text)leaf).DeleteText(leafStart, leafEnd - leafStart);
                continue;
            }

            var parent = leaf.Parent!;
            leaf.Remove();
            _session.Structure.RemoveEmptyInlines(parent);
        }
    }

    private void RemoveAcross(Paragraph first, Paragraph last, DomRange range)
    {
        var tree = _session.Tree;
        var startIndex = first.FindIndex(range.Start);
        var endIndex = last.FindIndex(range.End);

        // Nothing can be on the same line as a block symbol, such as a horizontal line.
        var canJoin = tree.FindFrame(first.Block) == tree.FindFrame(last.Block)
            && !(Paragraphs.IsBlockSymbol(first) && startIndex > 0)
            && !(Paragraphs.IsBlockSymbol(last) && endIndex == 0);
        var previous = Paragraphs.FindPrevious(first);
        var next = Paragraphs.FindNext(last);
        _session.ProtectLater(last.Block);
        RemoveNodesBetween(first, last, canJoin);
        RemoveCharacters(last, 0, endIndex);
        RemoveCharacters(first, startIndex, first.Length);
        if (canJoin)
        {
            Join(range, startIndex == 0);
            KeepNeighborsApart(previous, last, next, range);
        }
        else
        {
            _session.EnsureLine(range.End);
        }

        Complete(range);
    }

    // A block between two lines of text ends the first line. If the block is gone, a line break has
    // to do the same.
    private void KeepNeighborsApart(Paragraph? previous, Paragraph last, Paragraph? next, DomRange range)
    {
        if (previous is not null && _session.KeepApart(previous, last) is { } lineBreak && range.Start == DomPosition.GetBefore(lineBreak))
        {
            var place = DomPosition.GetAfter(lineBreak);
            range.SetStart(place.Node, place.Offset);
        }

        if (next?.Leaves.Find(_session.Root.Contains) is { } leaf && Paragraphs.Find(range.Start).Leaves.Contains(leaf))
        {
            _session.StartLine(leaf, null);
        }
    }

    // Deletes the content between two paragraphs. The parts of a table only lose their content,
    // unless the whole table is between.
    private void RemoveNodesBetween(Paragraph first, Paragraph last, bool includesBreak)
    {
        var root = _session.Root;
        Node stop = last.Block;
        if (last.Leaves.Count > 0)
        {
            stop = last.Leaves[0];
        }
        else if (last.Break is not null)
        {
            stop = last.Break;
        }

        Node? node;
        if (first.Break is not null)
        {
            node = includesBreak
                ? first.Break
                : first.Break.GetNextSkippingChildren(root);
        }
        else
        {
            node = first.Leaves.Count > 0
                ? first.Leaves[^1].GetNextSkippingChildren(root)
                : first.Block.GetNextSkippingChildren(root);
        }

        while (node is not null && node != stop)
        {
            if (node.Contains(stop) || node is TableRowElement or TableSectionElement or TableColumnElement)
            {
                node = node.GetNext(root);
                continue;
            }

            var next = node.GetNextSkippingChildren(root);
            if (node is TableCellElement or TableCaptionElement)
            {
                Clear((Element)node);
            }
            else
            {
                node.Remove();
            }

            node = next;
        }
    }

    private void Clear(Element cell)
    {
        while (cell.LastChild is { } child)
        {
            child.Remove();
        }

        cell.AppendChild(_session.Document.CreateElement(HtmlTag.Br));
    }

    // Moves the rest of the second paragraph behind the rest of the first one.
    private void Join(DomRange range, bool isFirstWhole)
    {
        var structure = _session.Structure;
        var first = Paragraphs.Find(range.Start);
        var last = Paragraphs.Find(range.End);
        if (first.IsSame(last) || Paragraphs.IsBlockSymbol(last))
        {
            // The whole second line was selected, and there is only a horizontal line or the like
            // at its place now.
            return;
        }

        // A paragraph that is selected from its start disappears, and the other one keeps its look.
        if (isFirstWhole && first.IsEmpty && !last.IsEmpty)
        {
            range.SetStart(range.End.Node, range.End.Offset);
            RemoveParagraph(first, range.Start.Node);
            return;
        }

        var nodes = StructureEditor.IsolateParagraph(last);
        var target = first.Block;
        var reference = FindNodeAfter(range.Start, target);
        if (first.Leaves.Count > 0)
        {
            reference = StructureEditor.SplitAfter(first.Leaves[^1], target).NextSibling;
        }
        else if (first.Break is { Parent: { } breakParent } lineBreak)
        {
            reference = StructureEditor.SplitAfter(lineBreak, target).NextSibling;
            lineBreak.Remove();
            structure.RemoveEmptyInlines(breakParent);
        }

        // The caret stays before the nodes, which arrive at this place.
        var place = reference is null
            ? new DomPosition(target, target.GetLength())
            : DomPosition.GetBefore(reference);
        range.SetStart(place.Node, place.Offset);

        // In the same block, the lines are already beside each other.
        if (reference is null || !nodes.Contains(reference))
        {
            foreach (var node in nodes)
            {
                target.InsertBefore(node, reference);
            }
        }

        structure.RemoveEmptyBlocks(last.Block, range.Start.Node);

        // A block ended the line before, and a line break does it from now on.
        if (last.Break is null && nodes.Count > 0 && Paragraphs.HasContentAfter(nodes[^1]))
        {
            target.InsertBefore(_session.Document.CreateElement(HtmlTag.Br), nodes[^1].NextSibling);
        }
    }

    // The child of an ancestor after a position in it
    private static Node? FindNodeAfter(DomPosition position, ContainerNode ancestor)
    {
        if (position.Node == ancestor)
        {
            return StructureEditor.FindChild(ancestor, position.Offset);
        }

        var node = position.Node;
        while (node.Parent is { } parent && parent != ancestor)
        {
            node = parent;
        }

        return node.NextSibling;
    }

    private void Complete(DomRange range)
    {
        _session.EnsureLine(range.Start);
        _session.RemoveUselessBreak(Paragraphs.FindVisible(range.Start)!);
        var paragraph = Paragraphs.FindVisible(range.Start)!;
        var index = paragraph.FindIndex(range.Start);
        _session.Spaces.Balance(paragraph, index, index);
        _session.SetCaret(paragraph.FindPosition(index));
    }

    // A format of deleted text
    private readonly struct RemovedFormat
    {
        private readonly string? _value;

        // The value that the text would have had outside of its link
        private readonly string? _valueOutside;

        public CharacterFormat Format { get; }

        public RemovedFormat(CharacterFormat format, string? value, string? valueOutside)
        {
            Format = format;
            _value = value;
            _valueOutside = valueOutside;
        }

        public string? FindValue(bool isInLink)
        {
            return isInLink
                ? _value
                : _valueOutside;
        }
    }
}
