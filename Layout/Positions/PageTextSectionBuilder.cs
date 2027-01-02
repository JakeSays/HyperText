using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Layout.Positions;

// Creates the index for the content of single boxes.
internal sealed class PageTextSectionBuilder
{
    // A larger box only contains the sections of its children.
    public const int DefaultMaximumNodeCount = 256;

    private readonly int _maximumNodeCount;

    private readonly PageTextCollector _collector = new();
    private readonly List<Node> _nodes = [];

    // The index after the last descendant of each node
    private readonly List<int> _ends = [];

    public PageTextSectionBuilder(int maximumNodeCount)
    {
        _maximumNodeCount = maximumNodeCount;
    }

    // The box that the last layout has created for an element, or null
    public static LayoutBox? FindBox(Node node)
    {
        return node is Element { RenderingData: ElementStyle { LayoutData: KeptNode { Node: LayoutBox box } } }
            ? box
            : null;
    }

    // The result is null if the box is too large, or if its content does not belong to a single
    // element.
    public PageTextSection? Build(LayoutBox box, Element element)
    {
        _nodes.Clear();
        _ends.Clear();
        _collector.Clear();
        if (!AddNode(element))
        {
            return null;
        }

        _collector.Collect(box);
        if (_collector.HasDrawings)
        {
            return null;
        }

        var boxes = new LayoutNode?[_nodes.Count];
        var starts = new int[_nodes.Count + 1];
        var parts = new List<PageTextPart>(_collector.Parts.Count);
        for (var i = 0; i < _nodes.Count; i++)
        {
            boxes[i] = _collector.Boxes.GetValueOrDefault(_nodes[i]);
            starts[i] = parts.Count;
            if (_collector.Parts.TryGetValue(_nodes[i], out var part))
            {
                parts.Add(part);
            }

            if (boxes[i] is null && FindBox(_nodes[i]) is { } otherBox && otherBox.Tree == box.Tree && otherBox.Parent is not null)
            {
                // The box of this element is somewhere else.
                return null;
            }
        }

        if (parts.Count != _collector.Parts.Count)
        {
            return null;
        }

        starts[^1] = parts.Count;
        var ranges = new TextRange[_nodes.Count];
        for (var i = 0; i < ranges.Length; i++)
        {
            // A shadow root follows directly after its element, and contains the same.
            ranges[i] = _nodes[i] is ShadowRoot
                ? ranges[i - 1]
                : new TextRange(starts[i], starts[_ends[i]]);
        }

        return new PageTextSection([.. _nodes], boxes, ranges, [.. parts], [.. _collector.Letters]);
    }

    // Adds a node with everything in it. The result is false if this is too much.
    private bool AddNode(Node node)
    {
        if (_nodes.Count >= _maximumNodeCount)
        {
            return false;
        }

        var index = _nodes.Count;
        _nodes.Add(node);
        _ends.Add(0);
        if (node is Element { ShadowRoot: { } shadowRoot })
        {
            _nodes.Add(shadowRoot);
            _ends.Add(0);
        }

        foreach (var child in node.ComposedChildren)
        {
            if (!AddNode(child))
            {
                return false;
            }
        }

        _ends[index] = _nodes.Count;
        return true;
    }
}
