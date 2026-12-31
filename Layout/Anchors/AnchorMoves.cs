using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Anchors;

// How far scrolling moves the anchors on a page. The place of a box beside an anchor depends on
// this, but the distances are only known after a layout. So the layout uses those of the last one,
// and it is repeated if they were wrong.
internal sealed class AnchorMoves
{
    // The distances of sticky boxes and elements
    private readonly Dictionary<ScrollTarget, PhysicalOffset> _stickyDistances = [];

    // The distances of the content of the boxes that the user has scrolled
    private readonly Dictionary<ScrollTarget, PhysicalOffset> _contentDistances = [];

    private bool IsEmpty => _stickyDistances.Count == 0 && _contentDistances.Count == 0;

    // An element with another style now can still have a distance from an earlier layout.
    public PhysicalOffset FindStickyDistance(LayoutNode node)
    {
        return node.Style.IsSticky
            ? Find(_stickyDistances, node)
            : default;
    }

    public PhysicalOffset FindContentDistance(LayoutNode node)
    {
        return node == node.Tree.Root || node is LayoutBox { IsScrollContainer: true }
            ? Find(_contentDistances, node)
            : default;
    }

    // The result is true if the distance is another one.
    public bool ChangeStickyDistance(LayoutNode node, PhysicalOffset distance)
    {
        return Change(_stickyDistances, node, distance);
    }

    public bool ChangeContentDistance(LayoutNode node, PhysicalOffset distance)
    {
        return Change(_contentDistances, node, distance);
    }

    // How far an anchor has moved away from the place that the layout defines, seen from an
    // absolute box. As in Chrome, transforms do not count here.
    public PhysicalOffset FindDistance(LayoutBox box, LayoutNode anchor)
    {
        if (IsEmpty)
        {
            return default;
        }

        var end = FindContainer(box);
        var distance = FindDistance(anchor, end, out var isInContainer);
        if (isInContainer || end is null)
        {
            return distance;
        }

        // An inline element can contain the box, but not the anchor. Everything around both of them
        // moves them together. Chrome overlooks this, so there the box leaves its anchor when the
        // window scrolls.
        return distance - FindContentDistance(end) - FindDistance(end, null, out _);
    }

    // Whether two anchors move together in one direction, because the closest box around them that
    // can scroll is the same.
    public static bool AreMovedTogether(LayoutNode anchor, LayoutNode other, bool isHorizontal)
    {
        return anchor == other || FindScroller(anchor, isHorizontal) == FindScroller(other, isHorizontal);
    }

    private static PhysicalOffset Find(Dictionary<ScrollTarget, PhysicalOffset> distances, LayoutNode node)
    {
        return distances.Count == 0
            ? default
            : distances.GetValueOrDefault(new ScrollTarget(node));
    }

    private static bool Change(Dictionary<ScrollTarget, PhysicalOffset> distances, LayoutNode node, PhysicalOffset distance)
    {
        if (Find(distances, node) == distance)
        {
            return false;
        }

        distances[new ScrollTarget(node)] = distance;
        return true;
    }

    // The closest box around an anchor that scrolls in a direction, or null for a fixed box in the
    // window
    private static LayoutNode? FindScroller(LayoutNode anchor, bool isHorizontal)
    {
        for (var node = FindContainer(anchor); node is not null; node = FindContainer(node))
        {
            if (node == node.Tree.Root || (node is LayoutBox { IsScrollContainer: true } && node.Style.CanScroll(isHorizontal)))
            {
                return node;
            }
        }

        return null;
    }

    // The box that a node moves with. The window does not move fixed boxes.
    private static LayoutNode? FindContainer(LayoutNode node)
    {
        var container = ScrollContainers.FindContainingNode(node);
        var isInWindow = node is LayoutBox && node.Style.IsFixed && container == node.Tree.Root;
        return isInWindow
            ? null
            : container;
    }

    // How far a node has moved in the container at the end, or in the window if the end is null
    private PhysicalOffset FindDistance(LayoutNode start, LayoutNode? end, out bool isInContainer)
    {
        var distance = default(PhysicalOffset);
        var node = start;
        while (node is not null && node != end)
        {
            distance += FindStickyDistance(node);
            if (node != start)
            {
                distance += FindContentDistance(node);
            }

            node = FindContainer(node);
        }

        isInContainer = node == end;
        return distance;
    }
}
