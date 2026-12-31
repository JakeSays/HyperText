using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;

namespace HyperText.Layout.ScrollMarks;

// Finds the current places of certain nodes in a box that scrolls. The coordinates are those of the
// page.
internal sealed class ContentAreaFinder
{
    private readonly LayoutTree _tree;
    private readonly HashSet<LayoutNode> _nodes;

    // Whether the nodes can also be in other boxes that scroll.
    private readonly bool _includesScrollers;
    private readonly Dictionary<LayoutNode, PhysicalRect> _areas = [];

    // The columns of the boxes among these nodes
    private readonly Dictionary<LayoutNode, List<PhysicalRect>> _columns = [];

    public ContentAreaFinder(BoxFragment container, PhysicalOffset offset, HashSet<LayoutNode> nodes, bool includesScrollers = false)
    {
        _tree = container.Node.Tree;
        _nodes = nodes;
        _includesScrollers = includesScrollers;
        var place = new ContentPlace(offset);
        if (nodes.Contains(container.Node))
        {
            AddArea(container.Node, place.FindArea(new PhysicalRect(default, container.Size)));
        }

        AddContent(container, place);
    }

    // The smallest area with all parts of the node, or that of a column. The result is null if the
    // node is not displayed.
    public PhysicalRect? Find(LayoutNode node, int? columnIndex)
    {
        if (columnIndex is { } index)
        {
            return _columns.TryGetValue(node, out var columns) && index < columns.Count
                ? columns[index]
                : null;
        }

        return _areas.TryGetValue(node, out var area)
            ? area
            : null;
    }

    private void AddContent(BoxFragment box, ContentPlace place)
    {
        if (box.Style.SkipsContent || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var columnBox = box.Node is LayoutBlock { ColumnContent: not null } block && _nodes.Contains(block)
            ? block
            : null;
        foreach (var child in box.Children)
        {
            Add(child.Fragment, place.FindInner(_tree, box, child.Fragment, child.Offset));
            if (columnBox is not null && child.Fragment.Node == columnBox.ColumnContent)
            {
                AddColumn(columnBox, place.FindArea(new PhysicalRect(child.Offset, child.Fragment.Size)));
            }
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } inner)
            {
                Add(inner, place.FindInner(_tree, box, inner, item.Rect.Offset));
                continue;
            }

            // An inline element consists of its parts in all lines.
            for (var node = item.Node; node is not null and not LayoutBox; node = node.Parent)
            {
                if (_nodes.Contains(node))
                {
                    AddArea(node, place.FindArea(item.Rect));
                }
            }
        }
    }

    // Whether the node or a column of it has been found.
    public bool Contains(LayoutNode node)
    {
        return _areas.ContainsKey(node) || _columns.ContainsKey(node);
    }

    // Adds the places of all nodes that this object lacks, from another one for the whole page. An
    // absolute box can be outside of the box that contains its element.
    public void AddMissing(ContentAreaFinder page)
    {
        foreach (var (node, area) in page._areas)
        {
            _areas.TryAdd(node, area);
        }
    }

    // Usually, everything in another box that scrolls belongs to that one.
    private void Add(BoxFragment box, ContentPlace place)
    {
        if (_nodes.Contains(box.Node))
        {
            AddArea(box.Node, place.FindArea(new PhysicalRect(default, box.Size)));
        }

        if (_includesScrollers || box.Node is not LayoutBox { IsScrollContainer: true })
        {
            AddContent(box, place);
        }
    }

    private void AddArea(LayoutNode node, PhysicalRect area)
    {
        _areas[node] = _areas.TryGetValue(node, out var previousArea)
            ? previousArea.UniteEvenIfEmpty(area)
            : area;
    }

    private void AddColumn(LayoutBlock box, PhysicalRect area)
    {
        if (!_columns.TryGetValue(box, out var columns))
        {
            columns = [];
            _columns.Add(box, columns);
        }

        columns.Add(area);
    }
}
