using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Snapping;

// Finds the elements in a box at which its content can stop, and the element that is visible at
// first. Other boxes with scroll bars inside of the box keep theirs.
internal sealed class SnapAreaCollector
{
    private readonly BoxFragment _container;
    private readonly LayoutTree _tree;
    private readonly bool _includesAreas;

    // The areas of the elements, together with those that contain them. An element in several
    // columns has the common area of all parts.
    private readonly Dictionary<LayoutNode, PhysicalRect> _rects = [];
    private readonly Dictionary<LayoutNode, LayoutNode?> _parents = [];
    private readonly List<LayoutNode> _nodes = [];

    // The areas of columns, which follow after all others
    private readonly List<SnapArea> _columnAreas = [];

    // The first element in the document with "scroll-initial-target", or null
    public LayoutNode? InitialTarget { get; private set; }

    // Where it is before any scrolling, from the corner of the box
    public PhysicalRect InitialTargetRect { get; private set; }

    // The areas are only necessary if the content of the box stops at them.
    public SnapAreaCollector(BoxFragment container, bool includesAreas)
    {
        _container = container;
        _tree = container.Node.Tree;
        _includesAreas = includesAreas;
        AddContent(container, default, null);
    }

    public ImmutableArray<SnapArea> CreateAreas()
    {
        _nodes.Sort((first, second) => _tree.GetPlaceInOrder(first).CompareTo(_tree.GetPlaceInOrder(second)));
        var areas = new Dictionary<LayoutNode, SnapArea>();
        var result = ImmutableArray.CreateBuilder<SnapArea>(_nodes.Count + _columnAreas.Count);
        var focus = _tree.Document.FocusTarget;
        foreach (var node in _nodes)
        {
            var parent = _parents[node] is { } outer
                ? areas.GetValueOrDefault(outer)
                : null;
            var hasFocus = focus is not null && node.Source is Element element && element.ContainsWithShadows(focus);
            var area = CreateArea(new ScrollTarget(node), node.Style, _rects[node], hasFocus, parent);
            areas.Add(node, area);
            result.Add(area);
        }

        result.AddRange(_columnAreas);
        return result.MoveToImmutable();
    }

    private static bool IsArea(BoxFragment box)
    {
        return box is { IsInlineBox: false, Node: LayoutBox { IsAnonymous: false } } && IsAligned(box.Style);
    }

    private static bool IsAligned(ComputedStyle style)
    {
        return style.Scroll.ScrollSnapAlign is CssPairValue align && (IsAligned(align.First) || IsAligned(align.Second));
    }

    // The style of the columns in a box if the content can stop at them, or null
    private static ComputedStyle? FindColumnStyle(BoxFragment box)
    {
        return box.Node is LayoutBlock { ColumnContent: not null, PseudoElement: null, Source.RenderingData: ElementStyle style }
            && style.FindPseudoElement(CssPseudoElement.Column) is { } columnStyle
            && IsAligned(columnStyle)
                ? columnStyle
                : null;
    }

    private static bool IsAligned(CssValue value)
    {
        return value is not CssKeywordValue { Keyword: CssValueKeyword.None };
    }

    private void AddContent(BoxFragment box, ContentPlace place, LayoutNode? area)
    {
        if (box.Style.SkipsContent || !RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return;
        }

        var columnStyle = _includesAreas
            ? FindColumnStyle(box)
            : null;
        var columnIndex = 0;
        foreach (var child in box.OriginalChildren)
        {
            Add(child.Fragment, place.FindInner(_tree, box, child.Fragment, child.Offset), area);
            if (columnStyle is not null && box.Node is LayoutBlock block && child.Fragment.Node == block.ColumnContent)
            {
                var rect = place.FindArea(new PhysicalRect(child.Offset, child.Fragment.Size));
                _columnAreas.Add(CreateArea(new ScrollTarget(block, columnIndex), columnStyle, rect, false, null));
                columnIndex++;
            }
        }

        foreach (var item in box.OriginalLines)
        {
            if (item.Box is { IsInlineBox: false } inner)
            {
                Add(inner, place.FindInner(_tree, box, inner, item.Rect.Offset), area);
            }
            else if (item.Box is not null)
            {
                // For an inline element, the block around it counts.
                FindInitialTarget(item.Node, box, place);
            }
        }
    }

    private void Add(BoxFragment box, ContentPlace place, LayoutNode? area)
    {
        FindInitialTarget(box.Node, box, place);
        if (_includesAreas && IsArea(box))
        {
            AddArea(box.Node, place.FindArea(new PhysicalRect(default, box.Size)), area);
            area = box.Node;
        }

        if (box.Node is not LayoutBox { IsScrollContainer: true })
        {
            AddContent(box, place, area);
        }
    }

    private void AddArea(LayoutNode node, PhysicalRect rect, LayoutNode? parent)
    {
        if (_rects.TryGetValue(node, out var previousRect))
        {
            _rects[node] = previousRect.UniteEvenIfEmpty(rect);
            return;
        }

        _rects.Add(node, rect);
        _parents.Add(node, parent);
        _nodes.Add(node);
    }

    private void FindInitialTarget(LayoutNode node, BoxFragment box, ContentPlace place)
    {
        if (node.Style.Scroll.ScrollInitialTarget is not CssValueKeyword.Nearest || node.Source is null)
        {
            return;
        }

        if (InitialTarget is null || _tree.GetPlaceInOrder(node) < _tree.GetPlaceInOrder(InitialTarget))
        {
            InitialTarget = node;
            InitialTargetRect = place.FindArea(new PhysicalRect(default, box.Size));
        }
    }

    private SnapArea CreateArea(ScrollTarget target, ComputedStyle style, PhysicalRect rect, bool hasFocus, SnapArea? parent)
    {
        var margins = new PhysicalStrut(
            LayoutUnit.FromPixels(style.Scroll.ScrollMarginTop),
            LayoutUnit.FromPixels(style.Scroll.ScrollMarginRight),
            LayoutUnit.FromPixels(style.Scroll.ScrollMarginBottom),
            LayoutUnit.FromPixels(style.Scroll.ScrollMarginLeft));

        // As in Chrome, a completely empty element counts as if it were at the corner of the box.
        rect = rect.Size == default
            ? default
            : rect;
        rect = rect.Expand(margins);
        return new SnapArea(
            target,
            rect,
            FindAlignment(style, rect, true),
            FindAlignment(style, rect, false),
            style.Scroll.ScrollSnapStop is CssValueKeyword.Always,
            hasFocus,
            parent);
    }

    // The container decides about the direction, but a large area decides itself, so that the user
    // always sees its start.
    private SnapAlignment FindAlignment(ComputedStyle style, PhysicalRect rect, bool isHorizontal)
    {
        var align = (CssPairValue)style.Scroll.ScrollSnapAlign;
        var containerDirection = _container.Style.Direction;
        var value = containerDirection.IsHorizontal == isHorizontal
            ? align.Second
            : align.First;
        var isLarger = isHorizontal
            ? rect.Size.Width > _container.Size.Width
            : rect.Size.Height > _container.Size.Height;
        var direction = isLarger
            ? style.Direction
            : containerDirection;
        var isReversed = direction.IsReversed(isHorizontal);
        return ((CssKeywordValue)value).Keyword switch
        {
            CssValueKeyword.None => SnapAlignment.None,
            CssValueKeyword.Center => SnapAlignment.Center,
            CssValueKeyword.Start when isReversed => SnapAlignment.End,
            CssValueKeyword.Start => SnapAlignment.Start,
            CssValueKeyword.End when isReversed => SnapAlignment.Start,
            CssValueKeyword.End => SnapAlignment.End,
            _ => throw new InvalidOperationException($"The alignment {value} is not defined."),
        };
    }
}
