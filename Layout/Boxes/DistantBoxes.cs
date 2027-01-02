using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Boxes;

// The boxes that are far from the visible part of the page. While the user changes the width of the
// window, they keep the lines for an earlier width, because a new layout of a large page for each
// step would be slow. All places on such a page still fit together. The next layout of the whole
// page corrects the lines.
internal sealed class DistantBoxes
{
    // With fewer boxes, a layout of the whole page is fast enough.
    private const int MinimumCount = 200;

    private readonly HashSet<LayoutBox> _boxes = [];

    // Those with lines for an earlier width in the last layout
    private readonly HashSet<LayoutBox> _outdatedBoxes = [];

    // Whether the last layout contains lines for an earlier width.
    public bool AreOutdated => _outdatedBoxes.Count > 0;

    // Finds the boxes for the next layout. The page is the last one, and the area its visible part.
    public void Find(BoxFragment page, PhysicalRect area)
    {
        // The content can move a little during the layout, and the user can scroll after it.
        var margin = area.Size.Height;
        _boxes.Clear();
        AddBoxes(page, LayoutUnit.Zero, new VerticalRange(area.Top - margin, area.Bottom + margin));
        if (_boxes.Count < MinimumCount)
        {
            _boxes.Clear();
        }
    }

    // All boxes are a part of the next layout.
    public void Clear()
    {
        _boxes.Clear();
    }

    public bool Contains(LayoutBox box)
    {
        return _boxes.Contains(box);
    }

    // Whether the box is in one of these boxes, or is one itself.
    public bool ContainsAncestor(LayoutBox box)
    {
        if (_boxes.Count == 0)
        {
            return false;
        }

        for (LayoutNode? node = box; node is not null; node = node.Parent)
        {
            if (node is LayoutBox ancestor && _boxes.Contains(ancestor))
            {
                return true;
            }
        }

        return false;
    }

    // Remembers that the current layout contains the box with lines for an earlier width.
    public void AddOutdatedBox(LayoutBox box)
    {
        _outdatedBoxes.Add(box);
    }

    // The boxes around the outdated ones are not valid for any later layout.
    public void StartLayout()
    {
        foreach (var box in _outdatedBoxes)
        {
            box.InvalidateContainers();
        }

        _outdatedBoxes.Clear();
    }

    // Whether the user can see lines for an earlier width.
    public bool AreOutdatedIn(BoxFragment page, PhysicalRect area)
    {
        return AreOutdated && HasOutdatedBox(page, LayoutUnit.Zero, new VerticalRange(area.Top, area.Bottom));
    }

    private void AddBoxes(BoxFragment container, LayoutUnit top, VerticalRange range)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        // The user can see another part of the content than the places from the layout show if the
        // box scrolls or has a transform.
        var hasFlow = container.Node is LayoutBlock { ColumnContent: null, IsScrollContainer: false }
            && container.Part is null
            && !container.Style.HasTransform;

        foreach (var child in container.Children)
        {
            var childTop = top + child.Offset.Top;
            if (range.CanContain(child.Fragment, childTop))
            {
                AddBoxes(child.Fragment, childTop, range);
            }
            else if (hasFlow && child.Fragment.Node is LayoutBox { IsFloatingOrAbsolute: false } box)
            {
                _boxes.Add(box);
            }
        }
    }

    private bool HasOutdatedBox(BoxFragment container, LayoutUnit top, VerticalRange range)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return false;
        }

        foreach (var child in container.Children)
        {
            var childTop = top + child.Offset.Top;
            if (!range.CanContain(child.Fragment, childTop))
            {
                continue;
            }

            var isOutdated = child.Fragment.Node is LayoutBox box && _outdatedBoxes.Contains(box);
            if (isOutdated || HasOutdatedBox(child.Fragment, childTop, range))
            {
                return true;
            }
        }

        return false;
    }
}
