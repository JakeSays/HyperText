using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Planes;
using HyperText.Style;

namespace HyperText.Layout.Positions;

// Finds the place of an ordinary block through the boxes around it. In contrast to "PagePlaces",
// this does not visit the whole page, which matters for large documents.
internal static class BlockPlaceFinder
{
    // The fragment is the box of the window. The result is null if "PagePlaces" has to find the
    // place, for example that of an absolute box or of an element in a line.
    public static PaintRect? Find(LayoutTree tree, BoxFragment page, Element element)
    {
        if (element.RenderingData is not ElementStyle { LayoutData: KeptNode { IsOutdated: false, Node: LayoutBox box } } || box.Tree != tree)
        {
            return null;
        }

        // Every box on the way has to be a direct part of the one around it. Otherwise, it can be
        // somewhere else.
        var path = new List<FragmentLink>();
        var fragment = FindFragment(box, page);
        for (var node = box; fragment is not null && fragment != page;)
        {
            if (fragment.Part is not null || node.Parent is not LayoutBox parent || FindFragment(parent, page) is not { } outer)
            {
                return null;
            }

            if (FindLink(outer.Children, fragment) is not { } link)
            {
                return null;
            }

            path.Add(link);
            fragment = outer;
            node = parent;
        }

        if (fragment is null)
        {
            return null;
        }

        var offset = default(PhysicalOffset);
        var plane = PlaneTransform.Container.Enter(page, offset);
        for (var i = path.Count; i >= 1; i--)
        {
            offset += path[i - 1].Offset;
            plane = plane.Enter(path[i - 1].Fragment, offset);
        }

        var size = path.Count == 0
            ? page.Size
            : path[0].Fragment.Size;
        return PagePlaces.Transform(PaintRect.FromExactRect(new PhysicalRect(offset, size)), plane.Matrix);
    }

    private static BoxFragment? FindFragment(LayoutBox box, BoxFragment page)
    {
        return box == page.Node
            ? page
            : box.LastResult?.Fragment as BoxFragment;
    }

    private static FragmentLink? FindLink(ImmutableArray<FragmentLink> children, BoxFragment fragment)
    {
        foreach (var child in children)
        {
            if (child.Fragment == fragment)
            {
                return child;
            }
        }

        return null;
    }
}
