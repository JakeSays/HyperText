using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Style;

namespace HyperText.Layout.Timelines;

// The places of all boxes and inline elements on a page. Transforms do not count, apart from those
// of SVG images around HTML. The coordinates start at the corner of the page.
internal sealed class NodePlaces
{
    private readonly Dictionary<LayoutNode, PhysicalRect> _places = [];

    // The same for the HTML in SVG images, as if these did not have any transformations
    private readonly Dictionary<LayoutNode, PhysicalRect> _foreignPlaces = [];

    private readonly Dictionary<(Element Element, CssPseudoElement? Part, int? ColumnIndex), LayoutNode> _nodes = [];

    public NodePlaces(LayoutTree tree)
    {
        AddNodes(tree.Root);
        if (tree.Root.LastResult?.Box is { } page)
        {
            AddContent(page, default, _places);
        }

        foreach (var box in tree.ForeignBoxes)
        {
            AddForeignBox(box);
        }
    }

    // The box or the inline element for an element of the document or a part of it. The result is
    // null if it is not displayed.
    public LayoutNode? FindNode(StyleTarget target)
    {
        return _nodes.GetValueOrDefault((target.Element, target.PseudoElement, target.ColumnIndex));
    }

    // A box with several parts has the place of the first one.
    public PhysicalRect? Find(LayoutNode node)
    {
        return _places.TryGetValue(node, out var place)
            ? place
            : null;
    }

    // The place of a node in a certain container. If this is in an SVG image, the transformations
    // of the image have the same effect on both.
    public PhysicalRect? Find(LayoutNode node, LayoutBox container)
    {
        return _foreignPlaces.ContainsKey(container) && _foreignPlaces.TryGetValue(node, out var place)
            ? place
            : Find(node);
    }

    private static void AddContent(BoxFragment box, PhysicalOffset offset, Dictionary<LayoutNode, PhysicalRect> places)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        foreach (var child in box.Children)
        {
            Add(child.Fragment, offset + child.Offset, places);
        }

        foreach (var item in box.Lines)
        {
            if (item is { Kind: LineItemKind.Box, Box: { IsInlineBox: false } atomicBox })
            {
                Add(atomicBox, offset + item.Rect.Offset, places);
            }
            else if (item.Kind is LineItemKind.Box or LineItemKind.Text)
            {
                AddInline(item, item.Rect.Move(offset), places);
            }
        }
    }

    private static void Add(BoxFragment box, PhysicalOffset offset, Dictionary<LayoutNode, PhysicalRect> places)
    {
        places.TryAdd(box.Node, new PhysicalRect(offset, box.Size));
        AddContent(box, offset, places);
    }

    // An inline element consists of its parts in all lines. If the element lacks a box, its text
    // counts.
    private static void AddInline(LineItem item, PhysicalRect rect, Dictionary<LayoutNode, PhysicalRect> places)
    {
        for (var node = item.Node; node is not null and not LayoutBox; node = node.Parent)
        {
            if (node is LayoutInline)
            {
                places[node] = places.TryGetValue(node, out var place)
                    ? place.UniteEvenIfEmpty(rect)
                    : rect;
            }
        }
    }

    private void AddNodes(LayoutNode root)
    {
        var nodes = new Stack<LayoutNode>();
        nodes.Push(root);
        while (nodes.TryPop(out var node))
        {
            if (node.Source is Element element)
            {
                // An element with several boxes, such as a table with its caption, consists of the
                // outer one.
                _nodes.TryAdd((element, node.PseudoElement, node.ColumnIndex), node);
            }

            if (node is LayoutContainer container)
            {
                foreach (var child in container.Children)
                {
                    nodes.Push(child);
                }
            }
        }
    }

    // As in Chrome, the image changes the positions in it, but not the sizes.
    private void AddForeignBox(ForeignBox box)
    {
        if (!_places.TryGetValue(box.Image, out var image))
        {
            return;
        }

        var places = new Dictionary<LayoutNode, PhysicalRect>();
        Add(box.Fragment, box.Offset, places);
        foreach (var (node, place) in places)
        {
            _foreignPlaces.TryAdd(node, place);
            _places.TryAdd(node, new PhysicalRect(image.Offset + box.FindDistance(place.Offset), place.Size));
        }
    }
}
