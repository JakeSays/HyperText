using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Snapping;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Scrolling;

// Moves everything to its place at the current scroll positions: the content of the boxes that the
// user has scrolled, sticky boxes, and fixed boxes in the window. This happens after each layout,
// because the layout itself does not depend on it.
internal sealed class ScrollUpdater
{
    private readonly LayoutTree _tree;
    private readonly BoxFragment _page;
    private PhysicalRect? _pageArea;

    // The sticky elements in lines, with their own distances
    private readonly Dictionary<LayoutInline, PhysicalOffset> _inlineDistances = [];

    // Everything that the user can scroll to in the window
    private PhysicalRect PageArea => _pageArea ??= FindPageArea();

    private ScrollUpdater(LayoutTree tree, BoxFragment page)
    {
        _tree = tree;
        _page = page;
    }

    public static void Update(LayoutTree tree, BoxFragment page)
    {
        var isWindow = page.Node == tree.Root;
        if (isWindow)
        {
            tree.StickyBoxes.Clear();
            tree.ScrollPositions.StartLayout();
            tree.FollowsWindow = false;
        }

        if (!page.DependsOnScrolling)
        {
            return;
        }

        var updater = new ScrollUpdater(tree, page);
        var root = isWindow
            ? updater.CreateWindow()
            : new PlacedBox(page);
        updater.UpdateContent(root, null);

        // Only a fixed box can be beside an anchor that the window moves.
        var hasMovedAnchors = isWindow
            && tree.FollowsWindow
            && !page.Anchors.IsEmpty
            && tree.AnchorMoves.ChangeContentDistance(tree.Root, default(PhysicalOffset) - tree.WindowPosition);
        if (hasMovedAnchors)
        {
            tree.MovedAnchorBoxes.Add(tree.Root);
        }
    }

    // The inside of the border, beside the room for the scroll bars
    public static PhysicalRect FindVisibleArea(BoxFragment box)
    {
        return new PhysicalRect(default, box.Size).Shrink(box.Borders + box.ScrollbarRoom);
    }

    // The window never leaves the page, even if the application displays something else around the
    // message.
    private PlacedBox CreateWindow()
    {
        var position = _tree.WindowPosition;
        if (position != default)
        {
            // As in Chrome, the last position is a whole pixel.
            var size = PageArea.Size;
            var limit = new PhysicalOffset(
                LayoutUnit.FromPixels((size.Width - _tree.WindowSize.Width).ToNearestInteger()),
                LayoutUnit.FromPixels((size.Height - _tree.WindowSize.Height).ToNearestInteger()));
            _tree.WindowPosition = new PhysicalOffset(
                LayoutUnit.Max(LayoutUnit.Zero, LayoutUnit.Min(position.Left, limit.Left)),
                LayoutUnit.Max(LayoutUnit.Zero, LayoutUnit.Min(position.Top, limit.Top)));
        }

        return new PlacedBox(_page, new PhysicalRect(_tree.WindowPosition, _tree.WindowSize));
    }

    private static LayoutUnit? ResolveInset(StyleLength inset, LayoutUnit length)
    {
        return inset.IsAuto
            ? null
            : inset.ToLayoutUnit(length);
    }

    private static LayoutUnit ResolveMargin(StyleLength margin, LayoutUnit width)
    {
        return margin.IsAuto
            ? LayoutUnit.Zero
            : margin.ToLayoutUnit(width);
    }

    // The box that a sticky one never leaves. For the parts of a table, this is the whole table.
    private static LayoutBox? FindStickyContainer(LayoutNode node)
    {
        var container = node.FindContainingBox();
        if (node is LayoutBox { Kind: LayoutBoxKind.TableCell or LayoutBoxKind.TableRow })
        {
            while (container is not null and not LayoutTable)
            {
                container = container.FindContainingBox();
            }
        }

        while (container is { IsAnonymous: true, Parent: not LayoutFieldset } && container.FindContainingBox() is { } outer)
        {
            container = outer;
        }

        return container;
    }

    // A direction that does not scroll only hides the content.
    private static PhysicalRect LimitContent(PhysicalRect contentArea, PhysicalRect visibleArea, ComputedStyle style)
    {
        var offset = contentArea.Offset;
        var size = contentArea.Size;
        if (!style.CanScroll(true))
        {
            offset.Left = visibleArea.Left;
            size.Width = visibleArea.Size.Width;
        }

        if (!style.CanScroll(false))
        {
            offset.Top = visibleArea.Top;
            size.Height = visibleArea.Size.Height;
        }

        return new PhysicalRect(offset, size);
    }

    private PhysicalRect FindPageArea()
    {
        var size = _tree.MeasureOverflow(_page);
        var window = _tree.WindowSize;
        return new PhysicalRect(
            default,
            new PhysicalSize(LayoutUnit.Max(size.Width, window.Width), LayoutUnit.Max(size.Height, window.Height)));
    }

    private void UpdateContent(PlacedBox box, ScrollState? state)
    {
        // An absolute box can be in a sticky element of a line, so the lines are first.
        var lines = PlaceLines(box, state);
        var children = PlaceChildren(box, state);
        box.Fragment.Place(state, children, lines);
    }

    private void UpdateInner(PlacedBox outer, BoxFragment fragment, PhysicalOffset place)
    {
        if (!fragment.DependsOnScrolling || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var state = CreateState(fragment);
        UpdateContent(new PlacedBox(fragment, place, outer, state), state);
    }

    private ScrollState? CreateState(BoxFragment fragment)
    {
        if (fragment is not { IsInlineBox: false, Node: LayoutBox { IsScrollContainer: true } box })
        {
            return null;
        }

        // Shared borders belong to the content of their table, and nobody can scroll to them.
        var visibleArea = fragment.Table?.SharedBorders is null
            ? FindVisibleArea(fragment)
            : new PhysicalRect(default, fragment.Size);
        var contentArea = LimitContent(_tree.MeasureContentArea(fragment), visibleArea, fragment.Style);
        var state = new ScrollState(visibleArea, SnapUpdater.FindPreferredArea(box, visibleArea), contentArea, _tree.ScrollPositions.Find(box));
        state = SnapUpdater.Update(fragment, state);
        _tree.ScrollPositions.SetState(box, state);
        if (!fragment.Anchors.IsEmpty && _tree.AnchorMoves.ChangeContentDistance(box, default(PhysicalOffset) - state.Position))
        {
            RepeatLayoutAround(box);
        }

        return state;
    }

    // The boxes beside the anchors in a node relate to one of the boxes around it.
    private void RepeatLayoutAround(LayoutNode node)
    {
        if (node.FindContainingBox() is { } container)
        {
            _tree.MovedAnchorBoxes.Add(container);
        }
    }

    private ImmutableArray<LineItem> PlaceLines(PlacedBox box, ScrollState? state)
    {
        var original = box.Fragment.OriginalLines;
        if (original.IsEmpty)
        {
            return original;
        }

        var start = default(PhysicalOffset) - (state?.Position ?? default);
        FindInlineDistances(box, box.Place + start);
        ImmutableArray<LineItem>.Builder? builder = null;
        for (var i = 0; i < original.Length; i++)
        {
            var item = original[i];
            var distance = start + FindInlineDistance(item.Node);
            if (item.Box is { IsInlineBox: false } inner)
            {
                distance += FindStickyDistance(box, item.Node, item.Rect.Move(box.Place + distance));
                UpdateInner(box, inner, box.Place + item.Rect.Offset + distance);
            }

            if (distance != default && builder is null)
            {
                builder = ImmutableArray.CreateBuilder<LineItem>(original.Length);
                builder.AddRange(original, i);
            }

            var newItem = distance == default
                ? item
                : new LineItem(item, distance);
            builder?.Add(newItem);
        }

        return builder?.MoveToImmutable() ?? original;
    }

    private ImmutableArray<FragmentLink> PlaceChildren(PlacedBox box, ScrollState? state)
    {
        var original = box.Fragment.OriginalChildren;
        var start = default(PhysicalOffset) - (state?.Position ?? default);
        var isWindow = box.Fragment.Node == _tree.Root;
        ImmutableArray<FragmentLink>.Builder? builder = null;
        for (var i = 0; i < original.Length; i++)
        {
            var child = original[i];
            var node = child.Fragment.Node;
            var distance = start + FindInlineDistance(node);
            if (isWindow && child.Fragment.Style.IsFixed)
            {
                distance += _tree.WindowPosition;
                _tree.FollowsWindow = true;
            }

            distance += FindStickyDistance(box, node, new PhysicalRect(box.Place + child.Offset + distance, child.Fragment.Size));
            UpdateInner(box, child.Fragment, box.Place + child.Offset + distance);
            if (distance != default && builder is null)
            {
                builder = ImmutableArray.CreateBuilder<FragmentLink>(original.Length);
                builder.AddRange(original, i);
            }

            builder?.Add(new FragmentLink(child.Fragment, child.Offset + distance));
        }

        return builder?.MoveToImmutable() ?? original;
    }

    // Finds the distances of the sticky elements in the lines of a box. Such an element consists of
    // its parts in all lines.
    private void FindInlineDistances(PlacedBox box, PhysicalOffset place)
    {
        // Nearly all boxes lack such elements.
        List<LayoutInline>? elements = null;
        Dictionary<LayoutInline, PhysicalRect>? areas = null;
        foreach (ref readonly var item in box.Fragment.OriginalLines.AsSpan())
        {
            if (item is not { Box.IsInlineBox: true, Node: LayoutInline { Style.IsSticky: true } element })
            {
                continue;
            }

            // As in Chrome, an empty element counts as if it were at the corner of the block.
            var hasSize = !item.Rect.Size.Width.IsZero || !item.Rect.Size.Height.IsZero;
            areas ??= [];
            if (!areas.TryGetValue(element, out var area))
            {
                // An element is always before those in it.
                elements ??= [];
                elements.Add(element);
                areas.Add(element, default);
                _inlineDistances.Remove(element);
            }

            if (hasSize)
            {
                areas[element] = area == default
                    ? item.Rect
                    : area.UniteEvenIfEmpty(item.Rect);
            }
        }

        if (elements is null || areas is null)
        {
            return;
        }

        foreach (var element in elements)
        {
            var area = areas[element].Move(place + FindInlineDistance(element));
            _inlineDistances[element] = FindStickyDistance(box, element, area);
        }
    }

    // How far the sticky elements around a node in the same block have moved, together with the
    // node itself if it is one of them
    private PhysicalOffset FindInlineDistance(LayoutNode node)
    {
        var distance = default(PhysicalOffset);
        if (_inlineDistances.Count == 0)
        {
            return distance;
        }

        var element = (node as LayoutInline) ?? ScrollContainers.FindContainingNode(node) as LayoutInline;
        while (element is not null)
        {
            distance += _inlineDistances.GetValueOrDefault(element);
            element = ScrollContainers.FindContainingNode(element) as LayoutInline;
        }

        return distance;
    }

    // The area is the current place of the node on the page, before its own distance.
    private PhysicalOffset FindStickyDistance(PlacedBox box, LayoutNode node, PhysicalRect area)
    {
        if (!node.Style.IsSticky)
        {
            return default;
        }

        if (_tree.StickyBoxes.TryGetValue(node, out var firstState))
        {
            // The parts in all columns have the distance of the first one.
            return firstState.Distance;
        }

        if (node is LayoutBox stickyBox && !stickyBox.GetParts().IsEmpty)
        {
            var direction = stickyBox.Style.Direction;
            var size = direction.ToLogical(area.Size);
            size.Block = stickyBox.GetTotalBlockSize(direction);
            area.Size = direction.ToPhysical(size);
        }

        var container = box;
        var containerNode = FindStickyContainer(node);
        for (var candidate = box; candidate is not null; candidate = candidate.Outer)
        {
            if (candidate.Fragment.Node == containerNode)
            {
                container = candidate;
                break;
            }
        }

        var state = new StickyState(
            CreateAxis(node.Style, area, container, box.HorizontalScroller, true),
            CreateAxis(node.Style, area, container, box.VerticalScroller, false));
        _tree.StickyBoxes[node] = state;
        _tree.FollowsWindow |= box.HorizontalScroller is { Outer: null } || box.VerticalScroller is { Outer: null };
        if (_tree.HasAnchors && _tree.AnchorMoves.ChangeStickyDistance(node, state.Distance))
        {
            RepeatLayoutAround(node);
        }

        return state.Distance;
    }

    private StickyAxis? CreateAxis(ComputedStyle style, PhysicalRect area, PlacedBox container, PlacedBox? scroller, bool isHorizontal)
    {
        if (scroller is null)
        {
            return null;
        }

        var fragment = container.Fragment;
        var limits = container == scroller
            ? container.ContentArea ?? PageArea
            : FindVisibleArea(fragment).Move(container.Place);
        var contentSize = FindVisibleArea(fragment).Shrink(fragment.Padding).Size;
        var width = fragment.Style.Direction.ToLogical(contentSize).Inline;
        var margins = new PhysicalStrut(
            ResolveMargin(style.Edge.MarginTop, width),
            ResolveMargin(style.Edge.MarginRight, width),
            ResolveMargin(style.Edge.MarginBottom, width),
            ResolveMargin(style.Edge.MarginLeft, width));
        var scrollerPadding = scroller.ContentArea is null
            ? default
            : scroller.Fragment.Padding;
        var visibleArea = AxisRange.Create(scroller.VisibleArea, isHorizontal).Shrink(scrollerPadding, isHorizontal);
        var startInset = isHorizontal
            ? style.Box.Left
            : style.Box.Top;
        var endInset = isHorizontal
            ? style.Box.Right
            : style.Box.Bottom;
        return new StickyAxis(
            AxisRange.Create(area, isHorizontal),
            AxisRange.Create(limits, isHorizontal).Shrink(fragment.Padding + margins, isHorizontal),
            visibleArea,
            ResolveInset(startInset, visibleArea.Length),
            ResolveInset(endInset, visibleArea.Length),
            fragment.Style.Direction.IsReversed(isHorizontal));
    }
}
