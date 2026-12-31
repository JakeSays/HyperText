using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Commands;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;
using HyperText.Editing.Paragraphs;

namespace HyperText.Editing.Tables;

// Moves the content of several cells into one. The content of each cell starts on a new line and
// keeps its look.
internal sealed class CellContentMover
{
    private const string LeftToRight = "ltr";
    private const string RightToLeft = "rtl";

    private readonly EditSession _session;
    private readonly Element _target;

    // The blocks around text that was directly in a cell
    private readonly List<Element> _lines = [];

    private ContentTree Tree => _session.Tree;

    public CellContentMover(EditSession session, Element target)
    {
        _session = session;
        _target = target;
    }

    // Moves the content of a cell to the end of the target. Empty cells do not leave an empty line.
    public void Add(Element cell)
    {
        if (IsEmpty(cell))
        {
            return;
        }

        if (IsEmpty(_target))
        {
            RemoveContent(_target);
        }

        WrapLines(cell);
        var alignment = AlignCommand.Find(Tree, cell);
        while (cell.FirstChild is { } child)
        {
            var block = child as Element;
            if (block is null || Tree.Classify(block) is not ContentKind.Block)
            {
                _target.AppendChild(child);
                continue;
            }

            var isAligned = AlignCommand.Find(Tree, block) == alignment;
            InheritedFormat.KeepAll(Tree, block, _target);
            KeepDirection(block);
            _target.AppendChild(block);
            if (isAligned && AlignCommand.Find(Tree, block) != alignment)
            {
                AlignCommand.Set(Tree, block, alignment);
            }
        }
    }

    // The first line of a cell does not need a block of its own, unless this has attributes for the
    // look of the text.
    public void Complete()
    {
        if (_lines.Find(line => !line.HasAttributes && line.Parent == _target && line.PreviousSibling is null) is { } first)
        {
            StructureEditor.Unwrap(first);
        }
    }

    private static void RemoveContent(Element cell)
    {
        while (cell.FirstChild is { } child)
        {
            child.Remove();
        }
    }

    private bool IsEmpty(Element cell)
    {
        return _session.Paragraphs.FindAllIn(cell) is not { Count: > 0 } paragraphs
            || (paragraphs is [{ IsEmpty: true } paragraph] && Tree.FindFrame(paragraph.Block) == cell);
    }

    // Puts a block around all text that is not in one.
    private void WrapLines(Element cell)
    {
        var line = new List<Node>();
        foreach (var child in (Node[])[.. cell.Children])
        {
            if (Tree.Classify(child) is ContentKind.Block or ContentKind.BlockSymbol)
            {
                WrapLine(line);
            }
            else
            {
                line.Add(child);
            }
        }

        WrapLine(line);
    }

    private void WrapLine(List<Node> nodes)
    {
        if (nodes.Exists(HasContent))
        {
            var line = _session.Document.CreateElement(HtmlTag.Div);
            StructureEditor.Wrap(line, nodes);
            _lines.Add(line);
        }

        nodes.Clear();
    }

    private bool HasContent(Node node)
    {
        return node switch
        {
            Text text => !_session.Paragraphs.IsBlank(text),
            ContainerNode container when Tree.Classify(container) is ContentKind.Inline => !_session.Structure.IsWithoutContent(container),
            _ => Tree.Classify(node) is ContentKind.LineBreak or ContentKind.Symbol,
        };
    }

    private void KeepDirection(Element block)
    {
        var isRightToLeft = Tree.GetStyle(block).Direction.IsRightToLeft;
        var direction = isRightToLeft
            ? RightToLeft
            : LeftToRight;
        if (isRightToLeft != Tree.GetStyle(_target).Direction.IsRightToLeft && !block.HasAttribute(HtmlAttribute.Dir))
        {
            block.SetAttribute(HtmlAttribute.Dir, direction);
        }
    }
}
