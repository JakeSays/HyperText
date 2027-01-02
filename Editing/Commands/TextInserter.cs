using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Editing.Content;
using HyperText.Editing.Formats;

namespace HyperText.Editing.Commands;

// Adds text and symbols at the caret.
internal sealed class TextInserter
{
    private readonly EditSession _session;

    public TextInserter(EditSession session)
    {
        _session = session;
    }

    // Adds text that does not contain line breaks. The caret is after the text at the end.
    public void Insert(string text)
    {
        var formats = _session.Pending.FindAll(_session.Start);
        var paragraph = PrepareLine(out var index);
        var position = _session.LeaveLink(paragraph, index);
        var node = position.Node as Text;
        var offset = 0;
        if (node is not null)
        {
            offset = position.Offset;
            node.InsertText(offset, text);
        }
        else
        {
            node = _session.Document.CreateText(text);
            InsertNode(node, position);
        }

        var end = formats.Count == 0
            ? new DomPosition(node, offset + text.Length)
            : Format(node, offset, text.Length, formats);
        Complete(end, text.Length);
    }

    // Adds an image and the like.
    public void InsertSymbol(Element symbol)
    {
        var paragraph = PrepareLine(out var index);
        InsertNode(symbol, paragraph.FindPosition(index));
        Complete(DomPosition.GetAfter(symbol), 1);
    }

    // Adds a node at a position, which can be inside a text.
    public static void InsertNode(Node node, DomPosition position)
    {
        var reference = StructureEditor.SplitText(position);
        var parent = position.Node as ContainerNode ?? position.Node.Parent!;
        parent.InsertBefore(node, reference);
    }

    // The paragraph for the new content. Directly before or after a horizontal line, the content
    // gets an element of its own, because all other lines of a document have one.
    private Paragraph PrepareLine(out int index)
    {
        var paragraph = _session.PrepareParagraph(out index);
        var container = paragraph.Block;
        var needsLine = (container == _session.Root || container.Tag is HtmlTag.Blockquote) && _session.Paragraphs.IsBlockSymbol(paragraph);
        if (!needsLine)
        {
            return paragraph;
        }

        var symbol = paragraph.Leaves[0];
        var next = index == 0
            ? symbol
            : symbol.NextSibling;
        var line = _session.CreateLine();
        symbol.Parent!.InsertBefore(line, next);
        _session.ApplyDefaultFormat(line);
        index = 0;
        return _session.Paragraphs.Find(new DomPosition(line, 0));
    }

    // Sets the formats of a part of a text. The result is the position after this part.
    private DomPosition Format(Text text, int start, int length, Dictionary<CharacterFormat, string?> formats)
    {
        if (start + length < text.Length)
        {
            text.SplitText(start + length);
        }

        var part = start > 0
            ? text.SplitText(start)
            : text;
        var editor = new FormatEditor(_session);
        foreach (var format in CharacterFormats.All)
        {
            if (formats.TryGetValue(format, out var value))
            {
                editor.Apply(format, value, [part]);
            }
        }

        var end = new DomPosition(part, part.Length);
        var joiner = new NeighborJoiner(_session.Tree);
        joiner.Join(part);
        return joiner.FindNewPosition(end);
    }

    // Puts the caret after new text of a certain length, and corrects the spaces around it.
    public void Complete(DomPosition end, int length)
    {
        using var range = _session.Document.CreateRange();
        range.SetEnd(end.Node, end.Offset);
        range.Collapse();
        _session.RemoveUselessBreak(_session.Paragraphs.FindVisible(end)!);
        var paragraph = _session.Paragraphs.FindVisible(range.Start)!;
        var index = paragraph.FindIndex(range.Start);
        _session.Spaces.Balance(paragraph, index - length, index);
        _session.SetCaret(paragraph.FindPosition(index));
    }
}
