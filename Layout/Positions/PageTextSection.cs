using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Positions;

// The texts and images of a single box. An element in which nothing has changed keeps its box, and
// the box keeps this object. So only the changed parts of a large page need a new index.
internal sealed class PageTextSection
{
    // The element of the box with everything in it, in the order of the document
    private readonly Node[] _nodes;

    // The box of each node, or null
    private readonly LayoutNode?[] _boxes;

    // The parts in each node, counted from the start of the section
    private readonly TextRange[] _ranges;

    private readonly KeyValuePair<Node, PageTextPart>[] _letters;

    public PageTextPart[] Parts { get; }

    // The number of the page that displays the box at the moment. A reference to the page itself
    // would be slower, because the garbage collector visits all sections then.
    public int PageNumber { get; set; }

    // The number of the first part on this page
    public int Start { get; set; }

    public int End => Start + Parts.Length;

    public PageTextSection(Node[] nodes, LayoutNode?[] boxes, TextRange[] ranges, PageTextPart[] parts, KeyValuePair<Node, PageTextPart>[] letters)
    {
        _nodes = nodes;
        _boxes = boxes;
        _ranges = ranges;
        _letters = letters;
        Parts = parts;
    }

    // Some parts that do not belong to a single box
    public PageTextSection(PageTextPart[] parts)
        : this([], [], [], parts, [])
    {
    }

    public LayoutNode? FindBox(Node node)
    {
        var index = FindIndex(node);
        return index < 0
            ? null
            : _boxes[index];
    }

    // The parts in a node, or null if the section does not contain it.
    public TextRange? FindRange(Node node)
    {
        var index = FindIndex(node);
        return index < 0
            ? null
            : new TextRange(Start + _ranges[index].Start, Start + _ranges[index].End);
    }

    public PageTextPart? FindLetter(Node node)
    {
        foreach (var (owner, letter) in _letters)
        {
            if (owner == node)
            {
                return letter;
            }
        }

        return null;
    }

    public void AddBoxedNodes(List<Node> nodes)
    {
        for (var i = 0; i < _nodes.Length; i++)
        {
            if (_boxes[i] is not null)
            {
                nodes.Add(_nodes[i]);
            }
        }
    }

    // A section is so small that a search from the start is fast enough.
    private int FindIndex(Node node)
    {
        for (var i = 0; i < _nodes.Length; i++)
        {
            if (_nodes[i] == node)
            {
                return i;
            }
        }

        return -1;
    }
}
