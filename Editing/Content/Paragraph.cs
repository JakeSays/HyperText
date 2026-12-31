using System.Collections.Generic;
using System.Text;
using HyperText.Dom;

namespace HyperText.Editing.Content;

// A line as the user sees it before it wraps: everything between two line breaks or the edges of
// blocks. It describes the document at one time, so a change makes it invalid.
internal sealed class Paragraph
{
    // The character that stands for an image and the like
    public const char Symbol = '\uFFFC';

    // The closest block around the paragraph
    public Element Block { get; }

    // The texts and symbols in their order. An empty line does not have any.
    public List<Node> Leaves { get; }

    // The line break at the end, or null if the paragraph ends together with its block
    public Node? Break { get; }

    // Whether the user sees a line here. Spaces between two blocks also form a paragraph, but an
    // invisible one.
    public bool IsVisible { get; }

    // Whether the line does not contain anything.
    public bool IsEmpty { get; }

    // The nodes to compare with another paragraph
    private Node FirstNode => Leaves.Count > 0
        ? Leaves[0]
        : Break ?? Block;

    // The number of characters, including one for each symbol
    public int Length
    {
        get
        {
            var length = 0;
            foreach (var leaf in Leaves)
            {
                length += GetLength(leaf);
            }

            return length;
        }
    }

    public DomPosition Start
    {
        get
        {
            if (Leaves.Count == 0)
            {
                return Break is null
                    ? new DomPosition(Block, 0)
                    : DomPosition.GetBefore(Break);
            }

            return Leaves[0] is Text text
                ? new DomPosition(text, 0)
                : DomPosition.GetBefore(Leaves[0]);
        }
    }

    // The place before the line break, if there is one
    public DomPosition End
    {
        get
        {
            if (Leaves.Count == 0)
            {
                return Start;
            }

            return Leaves[^1] is Text text
                ? new DomPosition(text, text.Length)
                : DomPosition.GetAfter(Leaves[^1]);
        }
    }

    public Paragraph(Element block, List<Node> leaves, Node? lineBreak, bool isVisible, bool isEmpty)
    {
        Block = block;
        Leaves = leaves;
        Break = lineBreak;
        IsVisible = isVisible;
        IsEmpty = isEmpty;
    }

    public bool IsSame(Paragraph other)
    {
        return FirstNode == other.FirstNode;
    }

    // All characters, with a replacement for each symbol
    public string GetText()
    {
        var text = new StringBuilder();
        foreach (var leaf in Leaves)
        {
            if (leaf is Text node)
            {
                text.Append(node.Data);
            }
            else
            {
                text.Append(Symbol);
            }
        }

        return text.ToString();
    }

    // The number of characters before a position
    public int FindIndex(DomPosition position)
    {
        var index = 0;
        foreach (var leaf in Leaves)
        {
            if (leaf == position.Node && leaf is Text)
            {
                return index + position.Offset;
            }

            if (position.CompareTo(DomPosition.GetBefore(leaf)) <= 0)
            {
                break;
            }

            index += GetLength(leaf);
        }

        return index;
    }

    // The position after some characters. Between two texts, this is the end of the first one,
    // because new text usually continues the text before it.
    public DomPosition FindPosition(int index)
    {
        var start = 0;
        for (var i = 0; i < Leaves.Count; i++)
        {
            var leaf = Leaves[i];
            var end = start + GetLength(leaf);
            if (index > end)
            {
                start = end;
                continue;
            }

            if (leaf is Text text)
            {
                return new DomPosition(text, index - start);
            }

            if (index == start)
            {
                return DomPosition.GetBefore(leaf);
            }

            return i + 1 < Leaves.Count && Leaves[i + 1] is Text { Length: > 0 } next
                ? new DomPosition(next, 0)
                : DomPosition.GetAfter(leaf);
        }

        return End;
    }

    public static int GetLength(Node leaf)
    {
        return leaf is Text text
            ? text.Length
            : 1;
    }
}
