using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Layers;
using HyperText.Layout.Pagination;

namespace HyperText.Painting.Pages;

// Finds the pages that belong together because of their layers. An absolute box can be on another
// page than the element that defines its layer, for example one with "opacity". The box then needs
// the page of that element as well.
internal sealed class LinkedPages
{
    // The pages with a part of each stacking context
    private readonly Dictionary<LayoutNode, List<int>> _contextPages = [];

    // The absolute boxes on each page
    private readonly List<HashSet<LayoutNode>> _absoluteBoxes = [];

    private LinkedPages()
    {
    }

    // The result has the numbers of the other pages for each page, in ascending order.
    public static ImmutableArray<SortedSet<int>> Find(ImmutableArray<PageFragment> pages)
    {
        var finder = new LinkedPages();
        foreach (var page in pages)
        {
            finder._absoluteBoxes.Add([]);
            finder.AddBox(page.Content);
        }

        var links = ImmutableArray.CreateBuilder<SortedSet<int>>(pages.Length);
        for (var i = 0; i < pages.Length; i++)
        {
            links.Add(finder.FindLinks(i));
        }

        return links.MoveToImmutable();
    }

    private void AddBox(BoxFragment box)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        if (box.Node.IsAbsolute)
        {
            _absoluteBoxes[^1].Add(box.Node);
        }

        AddContext(box.Node);
        foreach (var child in box.Children)
        {
            AddBox(child.Fragment);
        }

        foreach (var item in box.Lines)
        {
            if (item.Box is { IsInlineBox: true })
            {
                AddContext(item.Node);
            }
            else if (item.Box is { } inner)
            {
                AddBox(inner);
            }
        }
    }

    private void AddContext(LayoutNode node)
    {
        if (!StackingRules.IsStackingContext(node))
        {
            return;
        }

        var page = _absoluteBoxes.Count - 1;
        if (!_contextPages.TryGetValue(node, out var pages))
        {
            _contextPages.Add(node, [page]);
        }
        else if (pages[^1] != page)
        {
            pages.Add(page);
        }
    }

    // One page with a part of the element is enough for its layer.
    private SortedSet<int> FindLinks(int page)
    {
        var links = new SortedSet<int>();
        foreach (var box in _absoluteBoxes[page])
        {
            for (var node = box.Parent; node is not null; node = node.Parent)
            {
                if (_contextPages.TryGetValue(node, out var pages) && !pages.Contains(page))
                {
                    links.Add(pages[0]);
                }
            }
        }

        return links;
    }
}
