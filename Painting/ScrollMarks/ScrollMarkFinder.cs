using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Painting.ScrollMarks;

// Finds all scroll buttons, scroll marks and groups of links in a tree.
internal sealed class ScrollMarkFinder
{
    private readonly LayoutTree _tree;

    // The first box or inline element of each element
    private readonly Dictionary<Element, LayoutNode> _nodes = [];

    // The boxes whose columns can have marks, for each element
    private readonly Dictionary<Element, LayoutBlock> _columnBoxes = [];

    public List<ScrollMarkList> Lists { get; } = [];

    public List<ScrollButton> Buttons { get; } = [];

    public ScrollMarkFinder(LayoutTree tree)
    {
        _tree = tree;
        var hasLinks = false;
        var nodes = new Stack<LayoutNode>();
        nodes.Push(tree.Root);
        while (nodes.TryPop(out var node))
        {
            if (node is { PseudoElement: null, Source: Element element } && _nodes.TryAdd(element, node))
            {
                Add(element, node);
            }
            else if (node is { PseudoElement: { } part, Source: Element owner } && ScrollControl.IsButton(part) && owner.RenderingData is ElementStyle style)
            {
                // The buttons of an element are always behind its box.
                var box = _nodes.TryGetValue(owner, out var ownerNode)
                    ? LayoutFieldset.FindContentBox(ownerNode)
                    : null;
                Buttons.Add(new ScrollButton(ScrollControl.CreateTarget(owner, part), node, box, style.Style.Direction));
            }

            if (node is not LayoutContainer container)
            {
                continue;
            }

            for (var i = container.Children.Count; i >= 1; i--)
            {
                nodes.Push(container.Children[i - 1]);
            }
        }

        foreach (var element in FindLinkGroups())
        {
            Lists.Add(new ScrollMarkList(new StyleTarget(element), null, null, false));
            hasLinks = true;
        }

        if (hasLinks)
        {
            AddLinks();
        }
    }

    // Tells the style engine how many columns there are, so that each one gets a mark. The result tells whether this has changed.
    public bool UpdateColumnCounts()
    {
        var hasChanged = false;
        foreach (var (element, box) in _columnBoxes)
        {
            hasChanged |= _tree.Engine.ChangeColumnCount(element, CountColumns(box));
        }

        return hasChanged;
    }

    // On paper, a box can have columns on several pages.
    private static int CountColumns(LayoutBlock box)
    {
        var count = 0;
        var parts = box.GetParts();
        if (parts.IsEmpty)
        {
            foreach (var child in box.LastResult?.Box.OriginalChildren ?? [])
            {
                count += CountColumn(box, child.Fragment.Node);
            }

            return count;
        }

        foreach (var part in parts)
        {
            foreach (var child in part.Box.OriginalChildren)
            {
                count += CountColumn(box, child.Fragment.Node);
            }
        }

        return count;
    }

    private static int CountColumn(LayoutBlock box, LayoutNode child)
    {
        return child == box.ColumnContent
            ? 1
            : 0;
    }

    private void Add(Element element, LayoutNode node)
    {
        if (element.RenderingData is ElementStyle { HasColumnMarks: true } && LayoutFieldset.FindContentBox(node) is LayoutBlock { ColumnContent: not null } box)
        {
            _columnBoxes.Add(element, box);
        }

        if (node.ScrollParts is not { Group: { } group } parts)
        {
            return;
        }

        var list = new ScrollMarkList(
            ScrollControl.CreateTarget(element, CssPseudoElement.ScrollMarkerGroup),
            group,
            LayoutFieldset.FindContentBox(node),
            ScrollMarkGroup.HasTabs(node.Style));
        foreach (var mark in parts.GroupMarks)
        {
            var target = ScrollControl.CreateTarget((Element)mark.Node.Source!, CssPseudoElement.ScrollMarker, mark.Node.ColumnIndex);

            // The mark is a part of its element, so the element itself can be the box that scrolls.
            list.Marks.Add(new ScrollMark(target, mark.Node, mark.Destination, ScrollMark.FindScroller(mark.Destination, _tree)));
        }

        Lists.Add(list);
    }

    // The elements with the property "scroll-target-group", also if they do not have a box
    private List<Element> FindLinkGroups()
    {
        var groups = new List<Element>();
        foreach (var node in _tree.Document.Descendants)
        {
            if (node is Element element && IsLinkGroup(element))
            {
                groups.Add(element);
            }
        }

        return groups;
    }

    private static bool IsLinkGroup(Element element)
    {
        return element.RenderingData is ElementStyle { Style: { Box.Display.IsNone: false, Scroll.ScrollTargetGroup: CssValueKeyword.Auto } };
    }

    // Each link belongs to the closest group around it.
    private void AddLinks()
    {
        foreach (var node in _tree.Document.Descendants)
        {
            if (node is not AnchorElement link || !_nodes.TryGetValue(link, out var box) || FindGroup(link) is not { } group || FindDestination(link) is not { } destination)
            {
                continue;
            }

            var key = new StyleTarget(group);
            var mark = new ScrollMark(new StyleTarget(link), box, _nodes.GetValueOrDefault(destination), FindScrollerAround(destination));
            Lists.Find(list => list.Key == key)?.Marks.Add(mark);
        }
    }

    private LayoutBox FindScrollerAround(Element element)
    {
        for (var node = element.GetComposedParent(); node is Element parent; node = parent.GetComposedParent())
        {
            if (_nodes.TryGetValue(parent, out var box))
            {
                return ScrollMark.FindScroller(LayoutFieldset.FindContentBox(box) ?? box, _tree);
            }
        }

        return _tree.Root;
    }

    private static Element? FindGroup(Element link)
    {
        for (Node? node = link; node is not null; node = node.GetComposedParent())
        {
            if (node is Element element && IsLinkGroup(element))
            {
                return element;
            }
        }

        return null;
    }

    private static Element? FindDestination(AnchorElement link)
    {
        return InnerLinks.FindFragment(link, InnerLinks.FindAddressText(link) ?? "") is { Length: > 0 } fragment
            ? InnerLinks.FindTarget(link.Document, fragment) as Element
            : null;
    }
}
