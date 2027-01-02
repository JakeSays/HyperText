using System;
using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;
using HyperText.Editing.Tables;
using HyperText.Style;

namespace HyperText.Editing.Commands;

// Everything that a command needs to change a message
internal sealed class EditSession
{
    private readonly List<Element> _unprotected = [];

    public ContentTree Tree { get; }

    public ParagraphFinder Paragraphs { get; }

    public SpaceEditor Spaces { get; }

    public StructureEditor Structure { get; }

    public EditOptions Options { get; }

    public PendingFormats Pending { get; } = new();

    public Document Document => Tree.Document;

    public Element Root => Tree.Root;

    public bool HasSelection => Document.Selection is { RangeCount: > 0 };

    public bool IsCollapsed => Document.Selection.IsCollapsed;

    // Whether the user has selected the content from its end to its start.
    public bool IsBackward => Document.Selection is { Anchor: { } anchor, Focus: { } focus } && anchor.CompareTo(focus) > 0;

    // The first of the two ends of the selection. If nothing is selected, this is the start of the
    // message.
    public DomPosition Start
    {
        get
        {
            var selection = Document.Selection;
            if (selection is not { Anchor: { } anchor, Focus: { } focus })
            {
                return new DomPosition(Root, 0);
            }

            var first = anchor.CompareTo(focus) <= 0
                ? anchor
                : focus;
            return Limit(first);
        }
    }

    public DomPosition End
    {
        get
        {
            var selection = Document.Selection;
            if (selection is not { Anchor: { } anchor, Focus: { } focus })
            {
                return new DomPosition(Root, 0);
            }

            var last = anchor.CompareTo(focus) <= 0
                ? focus
                : anchor;
            return Limit(last);
        }
    }

    public EditSession(StyleEngine styles, Element root, EditOptions options)
        : this(new ContentTree(styles, root, options.IsObject), options)
    {
    }

    private EditSession(ContentTree tree, EditOptions options)
    {
        Tree = tree;
        Paragraphs = new ParagraphFinder(Tree);
        Spaces = new SpaceEditor(Tree);
        Structure = new StructureEditor(Tree);
        Options = options;
    }

    // The same message for reading its text. Some texts and pictures are left out, because a person
    // cannot see them, although their style does not show this.
    public EditSession HideNodes(HashSet<Node> hiddenNodes)
    {
        return new EditSession(Tree.HideNodes(hiddenNodes), Options);
    }

    // The selected cells of a table, or null if the selection does not go from one cell to another
    public CellRange? FindCells()
    {
        return HasSelection && !IsCollapsed
            ? CellRange.Find(Root, Start, End)
            : null;
    }

    // The texts and symbols that are selected. The first and the last one can also be selected only
    // in part.
    public List<Node> FindSelectedLeaves()
    {
        if (FindCells() is not { } range)
        {
            return Paragraphs.FindLeaves(Start, End);
        }

        var leaves = new List<Node>();
        foreach (var cell in range.Cells)
        {
            leaves.AddRange(Paragraphs.FindLeaves(new DomPosition(cell.Element, 0), new DomPosition(cell.Element, cell.Element.GetLength())));
        }

        return leaves;
    }

    // Selects the same cells again after a change of their content.
    public void SelectCells(CellRange range)
    {
        if (Paragraphs.FindAllIn(range.Start) is [var first, ..] && Paragraphs.FindAllIn(range.End) is [.., var last])
        {
            Select(first.FindPosition(0), last.FindPosition(last.Length));
        }
    }

    public void SetCaret(DomPosition position)
    {
        Document.Selection.Collapse(position.Node, position.Offset);
    }

    public void Select(DomPosition anchor, DomPosition focus)
    {
        Document.Selection.SetBaseAndExtent(anchor.Node, anchor.Offset, focus.Node, focus.Offset);
    }

    // Whether two positions are the same place for the user, for example before an element and at
    // the start of it.
    public bool IsSamePlace(DomPosition first, DomPosition second)
    {
        if (first == second)
        {
            return true;
        }

        return Root.Contains(first.Node)
            && Root.Contains(second.Node)
            && Paragraphs.FindVisible(first) is { } firstParagraph
            && Paragraphs.FindVisible(second) is { } secondParagraph
            && firstParagraph.IsSame(secondParagraph)
            && firstParagraph.FindIndex(first) == secondParagraph.FindIndex(second);
    }

    // The paragraph with the caret. An empty message gets its first one.
    public Paragraph EnsureParagraph(DomPosition position)
    {
        if (Paragraphs.FindVisible(position) is not { } paragraph)
        {
            throw new InvalidOperationException("The message does not have a place for a caret.");
        }

        if (paragraph.Block != Root || paragraph.Leaves.Count > 0 || paragraph.Break is not null)
        {
            return paragraph;
        }

        var block = Root.AppendChild(CreateLine());
        ApplyDefaultFormat(block);
        return Paragraphs.Find(new DomPosition(block, 0));
    }

    // An empty line. Call the next method after it was inserted.
    public Element CreateLine()
    {
        var block = Document.CreateElement(Options.LineTag);
        block.AppendChild(Document.CreateElement(HtmlTag.Br));
        return block;
    }

    // Sets the font of new text for a new line, unless the line has this font already.
    public void ApplyDefaultFormat(Element block)
    {
        foreach (var (format, value) in Options.DefaultFormats)
        {
            if (format.FindValueIn(Tree, block) != format.Normalize(value))
            {
                StyleText.Set(block, format.PropertyName, value);
            }
        }
    }

    // The paragraph with the caret, in which all characters are visible. The index is the number of
    // characters before the caret.
    public Paragraph PrepareParagraph(out int index)
    {
        var caret = Start;
        var paragraph = EnsureParagraph(caret);
        using var range = Document.CreateRange();
        range.SetStart(caret.Node, caret.Offset);
        range.Collapse(true);
        paragraph = Spaces.RemoveInvisibleSpaces(paragraph);
        index = paragraph.FindIndex(range.Start);
        return paragraph;
    }

    // Remembers an element that a command has split or created, because its start can need
    // protection.
    public void ProtectLater(Element element)
    {
        for (var inner = element; inner is not null; inner = inner.FirstChild as Element)
        {
            _unprotected.Add(inner);
        }
    }

    // The parser ignores a line break directly after the start of preformatted text, so an element
    // has to replace it there. This is the last step of each command, because the selection moves
    // along with the change.
    public void ProtectFirstLines()
    {
        _unprotected.Add(Tree.FindBlock(Start.Node));
        _unprotected.Add(Tree.FindBlock(End.Node));
        foreach (var element in _unprotected)
        {
            if (element is PreformattedElement && element.FirstChild is Text text && text.Data.StartsWith('\n') && Root.Contains(element))
            {
                BlockEditor.ReplaceLineBreak(text, 0);
            }
        }

        _unprotected.Clear();
    }

    // Moves the ends of the selection to the closest places in visible paragraphs, and removes the
    // invisible spaces there. A later command then does not remove a text with one of the ends.
    public void NormalizeSelection()
    {
        using var range = Document.CreateRange();
        range.SetEnd(End.Node, End.Offset);
        range.SetStart(Start.Node, Start.Offset);
        NormalizeRange(range);
        Select(range.Start, range.End);
    }

    public void NormalizeRange(DomRange range)
    {
        if (Paragraphs.FindVisible(range.End) is { } last)
        {
            Spaces.RemoveInvisibleSpaces(last);
        }

        if (Paragraphs.FindVisible(range.Start) is { } first)
        {
            Spaces.RemoveInvisibleSpaces(first);
        }

        if (Paragraphs.FindVisible(range.Start) is not { } start || Paragraphs.FindVisible(range.End) is not { } end)
        {
            return;
        }

        var startPosition = start.FindPosition(start.FindIndex(range.Start));
        var endPosition = end.FindPosition(end.FindIndex(range.End));
        range.SetEnd(endPosition.Node, endPosition.Offset);
        range.SetStart(startPosition.Node, startPosition.Offset);
    }

    // The place for new content. At the start or at the end of a link, it does not belong to the
    // link.
    public DomPosition LeaveLink(Paragraph paragraph, int index)
    {
        var position = paragraph.FindPosition(index);
        if (FindLink(position.Node) is not { } link)
        {
            return position;
        }

        if (IsAtPlace(paragraph, index, DomPosition.GetAfter(link)))
        {
            return DomPosition.GetAfter(link);
        }

        return IsAtPlace(paragraph, index, DomPosition.GetBefore(link))
            ? DomPosition.GetBefore(link)
            : position;
    }

    // Whether a position is at an index of a paragraph. A link can continue on other lines, and
    // then its ends are not in the paragraph.
    private bool IsAtPlace(Paragraph paragraph, int index, DomPosition position)
    {
        return paragraph.FindIndex(position) == index && Paragraphs.Find(position).IsSame(paragraph);
    }

    // The element that text at the caret would be in
    public Element FindContainer()
    {
        var caret = Start;
        if (Paragraphs.FindVisible(caret) is not { } paragraph)
        {
            return Root;
        }

        var node = LeaveLink(paragraph, paragraph.FindIndex(caret)).Node;
        return node as Element ?? node.ParentElement ?? Root;
    }

    // The link around a node, or null
    public AnchorElement? FindLink(Node node)
    {
        for (var current = node; current is not null && current != Root; current = current.Parent)
        {
            if (current is AnchorElement link && link.HasAttribute(HtmlAttribute.Href))
            {
                return link;
            }
        }

        return null;
    }

    // Whether the user sees any of the nodes.
    public bool HasVisibleContent(List<Node> nodes)
    {
        foreach (var node in nodes)
        {
            var isVisible = Tree.Classify(node) switch
            {
                ContentKind.Hidden => false,
                ContentKind.Text => !Paragraphs.IsBlank((Text)node),
                ContentKind.LineBreak => true,
                ContentKind.Symbol => true,
                ContentKind.BlockSymbol => true,
                ContentKind.Inline => !Structure.IsWithoutContent((ContainerNode)node),
                ContentKind.Block => Tree.HasHeightWithoutContent((Element)node) || !Structure.IsWithoutContent((ContainerNode)node),
                _ => throw new InvalidOperationException("The kind is not defined."),
            };
            if (isVisible)
            {
                return true;
            }
        }

        return false;
    }

    // Puts a line break between two paragraphs if only something that is gone now has kept them
    // apart. The result is null if they still are.
    public Element? KeepApart(Paragraph first, Paragraph second)
    {
        if (first.Leaves.FindLast(Root.Contains) is not { } last
            || second.Leaves.Find(Root.Contains) is not { } next
            || !Paragraphs.Find(DomPosition.GetBefore(next)).Leaves.Contains(last))
        {
            return null;
        }

        return StartLine(next, last);
    }

    // Starts a new line before a node. The line break goes as far outside as possible, but not
    // outside an element with the content before it.
    public Element StartLine(Node node, Node? previous)
    {
        var block = Tree.FindBlock(node.Parent!);
        var place = node;
        while (place.Parent is { } parent && parent != block && (previous is null || !parent.Contains(previous)))
        {
            place = parent;
        }

        var lineBreak = Document.CreateElement(HtmlTag.Br);
        place.Parent!.InsertBefore(lineBreak, place);
        return lineBreak;
    }

    // Adds a line break to a line that would not have any height otherwise. The container is the
    // place where the content was.
    public void EnsureLine(DomPosition place)
    {
        var paragraph = Paragraphs.Find(place);
        if (paragraph.IsVisible)
        {
            return;
        }

        var reference = place.Node is ContainerNode container
            ? StructureEditor.FindChild(container, place.Offset)
            : place.Node;
        var parent = place.Node as ContainerNode ?? place.Node.Parent!;
        parent.InsertBefore(Document.CreateElement(HtmlTag.Br), reference);
    }

    // Removes the line break at the end of a line if the line would end there anyway.
    public void RemoveUselessBreak(Paragraph paragraph)
    {
        if (paragraph is { Break: { } lineBreak, IsEmpty: false } && Paragraphs.IsUseless(lineBreak))
        {
            var parent = lineBreak.Parent!;
            lineBreak.Remove();
            Structure.RemoveEmptyInlines(parent);
        }
    }

    // Commands never change anything outside the message, for example in the head of the
    // document.
    private DomPosition Limit(DomPosition position)
    {
        if (Root.Contains(position.Node))
        {
            return position;
        }

        return position.CompareTo(new DomPosition(Root, 0)) < 0
            ? new DomPosition(Root, 0)
            : new DomPosition(Root, Root.GetLength());
    }
}
