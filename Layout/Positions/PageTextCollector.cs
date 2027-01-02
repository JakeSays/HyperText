using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Positions;

// Visits boxes, and finds the texts and images in them. They are not in the order of the document
// yet.
internal sealed class PageTextCollector
{
    // Finds a block for each text in the SVG image of a box. The value is null if such texts do not
    // matter.
    private readonly Func<SvgRootElement, List<LayoutBlock>>? _findShapeTexts;

    // Decides which boxes have an index of their own, so that their content does not belong to this
    // one. The value is null if there are none.
    private readonly Predicate<LayoutBox>? _hasSection;

    // The box of each node that has one. Generated content does not count.
    public Dictionary<Node, LayoutNode> Boxes { get; } = [];

    public Dictionary<Node, PageTextPart> Parts { get; } = [];

    // The first letters that float, so that they are in another block than the rest of their text
    public Dictionary<Node, PageTextPart> Letters { get; } = [];

    // The boxes of texts in SVG images, which are not in the tree of the page
    public Dictionary<Node, LayoutNode> ShapeNodes { get; } = [];

    // The images around the blocks of these texts
    public Dictionary<LayoutNode, LayoutNode> Drawings { get; } = [];

    // Whether an SVG image is in one of the boxes. Its texts can change although its box stays.
    public bool HasDrawings { get; private set; }

    public PageTextCollector(Func<SvgRootElement, List<LayoutBlock>>? findShapeTexts = null, Predicate<LayoutBox>? hasSection = null)
    {
        _findShapeTexts = findShapeTexts;
        _hasSection = hasSection;
    }

    public void Clear()
    {
        Boxes.Clear();
        Parts.Clear();
        Letters.Clear();
        ShapeNodes.Clear();
        Drawings.Clear();
        HasDrawings = false;
    }

    public void Collect(LayoutNode node)
    {
        foreach (var child in CollectNode(node, _hasSection is not null, out var allowsSections))
        {
            Collect(child, allowsSections);
        }
    }

    private void Collect(LayoutNode node, bool allowsSections)
    {
        if (allowsSections && node is LayoutBox box && _hasSection!(box))
        {
            return;
        }

        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in CollectNode(node, allowsSections, out var innerAllowsSections))
        {
            Collect(child, innerAllowsSections);
        }
    }

    // Adds the node itself. The result contains its children, which can only have an index of their
    // own if they are not parts of a line.
    private List<LayoutNode> CollectNode(LayoutNode node, bool allowsSections, out bool innerAllowsSections)
    {
        innerAllowsSections = allowsSections && node is LayoutBox;
        if (node is { Source: { } source, PseudoElement: null })
        {
            Boxes.TryAdd(source, node);
            if (node is LayoutReplaced)
            {
                Parts.TryAdd(source, new PageTextPart(source, node));
            }

            if (source is SvgRootElement svg)
            {
                HasDrawings = true;
                CollectShapes(svg, node);
            }
        }

        if (node is LayoutBlock { HasLines: true } block)
        {
            innerAllowsSections = false;
            CollectText(block.InlineContent);
        }

        return node is LayoutContainer container
            ? container.Children
            : [];
    }

    private void CollectShapes(SvgRootElement svg, LayoutNode image)
    {
        if (_findShapeTexts is null)
        {
            return;
        }

        foreach (var text in _findShapeTexts(svg))
        {
            Drawings.Add(text, image);
            CollectShapeNodes(text);
            CollectText(text.InlineContent);
        }
    }

    private void CollectShapeNodes(LayoutNode node)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (node.Source is { } source)
        {
            ShapeNodes.TryAdd(source, node);
        }

        if (node is LayoutContainer container)
        {
            foreach (var child in container.Children)
            {
                CollectShapeNodes(child);
            }
        }
    }

    private void CollectText(InlineContent content)
    {
        var units = content.Map.Units;
        var first = 0;
        while (first < units.Length)
        {
            var node = units[first].Node;
            var end = first + 1;
            while (end < units.Length && units[end].Node == node)
            {
                end++;
            }

            AddPart(new PageTextPart(node, FindNode(content, units[first]), content, first, end - first));
            first = end;
        }
    }

    private void AddPart(PageTextPart part)
    {
        if (Parts.TryAdd(part.Node, part))
        {
            return;
        }

        var other = Parts[part.Node];
        if (other.Content is null || part.Content is null)
        {
            Parts[part.Node] = part;
            return;
        }

        var isLetter = part.NodeEnd <= other.NodeEnd;
        Letters[part.Node] = isLetter
            ? part
            : other;
        Parts[part.Node] = isLetter
            ? other
            : part;
    }

    // The box of a unit is that of the item with the same characters. A completely collapsed text
    // lacks one, and the block serves in its place.
    private static LayoutNode FindNode(InlineContent content, TextMapUnit unit)
    {
        var items = content.Items;
        var low = 0;
        var high = items.Count - 1;
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (items[middle].End < unit.TextStart)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        for (var i = low; i < items.Count && items[i].Start <= unit.TextEnd; i++)
        {
            if (items[i].Node.Source == unit.Node)
            {
                return items[i].Node;
            }
        }

        return content.Block;
    }
}
