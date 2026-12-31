using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using HyperText.Dom;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Links;
using HyperText.Layout.Pagination;
using HyperText.Painting.Display;

namespace HyperText.Painting.Pages;

// Finds the places on printed pages that links in the same document lead to.
internal sealed class LinkTargetFinder
{
    private readonly ImmutableArray<PageFragment> _pages;

    // The first place of each node, with the number of the page
    private readonly Dictionary<Node, Place> _places = [];

    private LinkTargetFinder(ImmutableArray<PageFragment> pages)
    {
        _pages = pages;
        foreach (var page in pages)
        {
            AddBox(page.Index, page.Content, default);
        }
    }

    // The targets on each page. The display lists contain the links.
    public static ILookup<int, LinkTarget> Find(Document document, ImmutableArray<PageFragment> pages, List<DisplayList> contents)
    {
        var nodes = FindNodes(document, contents);
        if (nodes.Count == 0)
        {
            return Enumerable.Empty<LinkTarget>().ToLookup(static _ => 0);
        }

        var finder = new LinkTargetFinder(pages);
        var targets = new List<(int Page, LinkTarget Target)>();
        foreach (var (name, node) in nodes)
        {
            if (node is Document)
            {
                targets.Add((0, new LinkTarget(name, Vector2.Zero)));
            }
            else if (finder.FindPlace(node) is { } place)
            {
                var offset = new Vector2(place.Offset.Left.ToSingle(), place.Offset.Top.ToSingle());
                targets.Add((place.Page, new LinkTarget(name, Vector2.Transform(offset, pages[place.Page].CreateContentTransform()))));
            }
        }

        return targets.ToLookup(static target => target.Page, static target => target.Target);
    }

    private static Dictionary<string, Node> FindNodes(Document document, List<DisplayList> contents)
    {
        var nodes = new Dictionary<string, Node>();
        foreach (var content in contents)
        {
            foreach (var step in content.Steps)
            {
                if (step is LinkStep { IsInner: true, Uri: var name } && !nodes.ContainsKey(name) && InnerLinks.FindTarget(document, name) is { } node)
                {
                    nodes.Add(name, node);
                }
            }
        }

        return nodes;
    }

    private void AddBox(int page, BoxFragment box, PhysicalOffset offset)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        Add(page, box.Node.Source, offset);
        foreach (var child in box.Children)
        {
            AddBox(page, child.Fragment, offset + child.Offset);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: false } inner)
            {
                AddBox(page, inner, offset + item.Rect.Offset);
            }
            else
            {
                Add(page, item.Node.Source, offset + item.Rect.Offset);
            }
        }
    }

    private void Add(int page, Node? node, PhysicalOffset offset)
    {
        if (node is not null)
        {
            _places.TryAdd(node, new Place(page, offset));
        }
    }

    // An empty element does not have a place, so the next thing after its start counts.
    private Place? FindPlace(Node node)
    {
        for (var next = (Node?)node; next is not null; next = FindNext(next))
        {
            if (_places.TryGetValue(next, out var place))
            {
                return place;
            }
        }

        return null;
    }

    private static Node? FindNext(Node node)
    {
        if (node.FirstChild is { } child)
        {
            return child;
        }

        var current = (Node?)node;
        while (current is not null && current.NextSibling is null)
        {
            current = current.Parent;
        }

        return current?.NextSibling;
    }

    private readonly struct Place
    {
        public int Page { get; }

        public PhysicalOffset Offset { get; }

        public Place(int page, PhysicalOffset offset)
        {
            Page = page;
            Offset = offset;
        }
    }
}
