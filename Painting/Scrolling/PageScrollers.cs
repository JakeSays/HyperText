using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Timelines;

namespace HyperText.Painting.Scrolling;

// All boxes of a page that can scroll
internal sealed class PageScrollers
{
    private readonly Dictionary<LayoutNode, ScrollContainer> _containers = [];

    public PageScrollers(BoxFragment page)
    {
        AddContent(page, default);
        var foreignBoxes = page.Node.Tree.ForeignBoxes;
        if (!foreignBoxes.Exists(static box => box.Fragment.DependsOnScrolling))
        {
            return;
        }

        var places = new NodePlaces(page.Node.Tree);
        foreach (var box in foreignBoxes)
        {
            if (places.Find(box.Fragment.Node) is { } place)
            {
                AddContent(box.Fragment, place.Offset);
            }
        }
    }

    // The innermost one around a node, which can be the node itself
    public ScrollContainer? FindAround(LayoutNode? node)
    {
        if (_containers.Count == 0)
        {
            return null;
        }

        while (node is not null)
        {
            if (_containers.TryGetValue(node, out var container))
            {
                return container;
            }

            node = ScrollContainers.FindContainingNode(node);
        }

        return null;
    }

    // The next one around another one
    public ScrollContainer? FindOuter(ScrollContainer container)
    {
        return FindAround(ScrollContainers.FindContainingNode(container.Box));
    }

    // The same box as on an earlier page, or null if it cannot scroll anymore
    public ScrollContainer? Find(ScrollTarget target)
    {
        foreach (var container in _containers.Values)
        {
            if (new ScrollTarget(container.Box).Equals(target))
            {
                return container;
            }
        }

        return null;
    }

    private void AddContent(BoxFragment box, PhysicalOffset offset)
    {
        if (!box.DependsOnScrolling || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box is { IsInlineBox: false, Scroll: { } state })
        {
            _containers.TryAdd(box.Node, new ScrollContainer(box, offset, state));
        }

        foreach (var child in box.Children)
        {
            AddContent(child.Fragment, offset + child.Offset);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } inner)
            {
                AddContent(inner, offset + item.Rect.Offset);
            }
        }
    }
}
