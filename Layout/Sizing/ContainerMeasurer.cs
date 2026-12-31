using System.Collections.Generic;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Style.Containers;

namespace HyperText.Layout.Sizing;

// Finds the sizes and the scroll positions of the elements that conditions of "@container" relate
// to.
internal sealed class ContainerMeasurer
{
    private readonly LayoutTree _tree;
    private HashSet<ScrollTarget>? _horizontalSnapTargets;
    private HashSet<ScrollTarget>? _verticalSnapTargets;

    // The elements at which the content of the boxes around them has stopped
    private HashSet<ScrollTarget> HorizontalSnapTargets => _horizontalSnapTargets ??= _tree.ScrollPositions.FindSnapTargets(true);

    private HashSet<ScrollTarget> VerticalSnapTargets => _verticalSnapTargets ??= _tree.ScrollPositions.FindSnapTargets(false);

    private ContainerMeasurer(LayoutTree tree)
    {
        _tree = tree;
    }

    // Passes the sizes to the style engine after a layout. The result is true if styles change
    // because of them, and another layout is necessary.
    public static bool Update(LayoutTree tree)
    {
        return !tree.Engine.Containers.IsEmpty && tree.Engine.UpdateContainers(new ContainerMeasurer(tree).MeasureAll());
    }

    // On paper, the first part of the box decides.
    private static BoxFragment? FindFragment(LayoutBox box)
    {
        var parts = box.GetParts();
        return parts.IsEmpty
            ? box.LastResult?.Box
            : parts[0].Box;
    }

    // Only a size that does not depend on the content is known.
    private static ContainerSize Measure(LayoutBox box, BoxFragment fragment, ContainerTypes types, ContainerScrolling scrolling)
    {
        var isInlineSizeKnown = (types & ContainerTypes.InlineSize) != 0 && box.Containment.HasFlag(Containment.InlineSize);
        var isBlockSizeKnown = (types & ContainerTypes.BlockSize) != 0 && box.Containment.HasFlag(Containment.BlockSize);
        var isHorizontal = box.Style.Direction.IsHorizontal;
        var isWidthKnown = isHorizontal
            ? isInlineSizeKnown
            : isBlockSizeKnown;
        var isHeightKnown = isHorizontal
            ? isBlockSizeKnown
            : isInlineSizeKnown;
        var content = new PhysicalRect(default, fragment.Size).Shrink(fragment.Borders + fragment.Padding + ScrollbarRules.FindUsualRoom(box)).Size;
        var position = (types & ContainerTypes.Anchored) == 0
            ? null
            : box.Anchored;
        float? width = isWidthKnown
            ? content.Width.ClampNegativeToZero().ToSingle()
            : null;
        float? height = isHeightKnown
            ? content.Height.ClampNegativeToZero().ToSingle()
            : null;
        return new ContainerSize(
            width,
            height,
            scrolling,
            position?.Fallback,
            position?.ContainerDirection ?? default);
    }

    private static ContainerSides FindScrollableSides(ScrollState? state)
    {
        var sides = ContainerSides.None;
        if (state is null)
        {
            return sides;
        }

        if (state.Position.Top > state.Minimum.Top)
        {
            sides |= ContainerSides.Top;
        }

        if (state.Position.Left < state.Maximum.Left)
        {
            sides |= ContainerSides.Right;
        }

        if (state.Position.Top < state.Maximum.Top)
        {
            sides |= ContainerSides.Bottom;
        }

        if (state.Position.Left > state.Minimum.Left)
        {
            sides |= ContainerSides.Left;
        }

        return sides;
    }

    private Dictionary<Element, ContainerSize> MeasureAll()
    {
        var containers = _tree.Engine.Containers;
        var sizes = new Dictionary<Element, ContainerSize>();
        var nodes = new Stack<LayoutNode>();
        nodes.Push(_tree.Root);
        while (nodes.TryPop(out var node))
        {
            if (node is { PseudoElement: null, Source: Element element } && containers.Contains(element))
            {
                sizes[element] = Measure(node);
            }

            if (node is LayoutContainer container)
            {
                foreach (var child in container.Children)
                {
                    nodes.Push(child);
                }
            }
        }

        return sizes;
    }

    // An inline element does not have a size, but it can be a sticky one.
    private ContainerSize Measure(LayoutNode node)
    {
        var types = ContainerSelector.FindTypes(node.Style);
        var scrolling = (types & ContainerTypes.ScrollState) == 0
            ? default
            : MeasureScrolling(node);
        return node is LayoutBox box && FindFragment(box) is { } fragment
            ? Measure(box, fragment, types, scrolling)
            : new ContainerSize(null, null, scrolling);
    }

    private ContainerScrolling MeasureScrolling(LayoutNode node)
    {
        // The root element stands for the window.
        var isWindow = node.Source == _tree.Document.DocumentElement;
        var target = new ScrollTarget(node);
        var scroller = target;
        var state = _tree.ScrollPositions.FindState(target);
        if (isWindow)
        {
            scroller = new ScrollTarget(_tree.Root);
            state = WindowScrolling.CreateState(_tree);
        }

        return new ContainerScrolling(
            FindScrollableSides(state),
            _tree.ScrollPositions.FindScrolledSides(scroller),
            FindStuckSides(node),
            HorizontalSnapTargets.Contains(target),
            VerticalSnapTargets.Contains(target));
    }

    // A sticky box moves away from the edge that it stays at.
    private ContainerSides FindStuckSides(LayoutNode node)
    {
        var distance = _tree.StickyBoxes.GetValueOrDefault(node)?.Distance ?? default;
        var sides = ContainerSides.None;
        if (distance.Top != LayoutUnit.Zero)
        {
            sides |= distance.Top > LayoutUnit.Zero
                ? ContainerSides.Top
                : ContainerSides.Bottom;
        }

        if (distance.Left != LayoutUnit.Zero)
        {
            sides |= distance.Left > LayoutUnit.Zero
                ? ContainerSides.Left
                : ContainerSides.Right;
        }

        return sides;
    }
}
