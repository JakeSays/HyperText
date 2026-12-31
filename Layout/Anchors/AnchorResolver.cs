// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Anchors;

namespace HyperText.Layout.Anchors;

// Finds the anchors of a box, and the lengths that depend on them. All places relate to the
// container of the box with its border.
internal sealed class AnchorResolver : AnchorSource
{
    private const float FullPercentage = 100;
    private const float Half = 0.5f;

    private readonly LayoutBox _box;
    private readonly ImmutableArray<AnchorPlace> _anchors;
    private readonly CssWritingDirection _containerDirection;

    private readonly ContainerAreas _areas;

    // The default anchor for the last values of these properties
    private CssValue? _defaultName;
    private bool _hadArea;
    private AnchorPlace? _defaultAnchor;

    public override CssWritingDirection ContainerDirection => _containerDirection;

    // Whether the place depends on the default anchor, or on another one that moves together with
    // it.
    public bool FollowsDefaultAnchor { get; private set; }

    // Whether a function relates to the default anchor.
    public bool ReferencesDefaultAnchor { get; private set; }

    public AnchorResolver(LayoutBox box, ImmutableArray<AnchorPlace> anchors, CssWritingDirection containerDirection, ContainerAreas areas)
    {
        _box = box;
        _anchors = anchors;
        _containerDirection = containerDirection;
        _areas = areas;
    }

    // Prepares everything for another position.
    public void Restart()
    {
        FollowsDefaultAnchor = false;
        ReferencesDefaultAnchor = false;
    }

    public override float? FindLength(AnchorQuery query, StyleBuilder builder)
    {
        var defaultAnchor = FindDefaultAnchor(builder.Rare, builder.AnchorTrees);
        ReferencesDefaultAnchor |= query.Name is null;
        var anchor = query.Name is null
            ? defaultAnchor
            : FindAnchor(query.Name, query.Tree);
        if (anchor is null)
        {
            return null;
        }

        var bounds = FindBounds(anchor, defaultAnchor);
        if (query.IsSize)
        {
            return FindSize(bounds.Size, query).ToSingle();
        }

        var area = FindArea(builder.Rare, defaultAnchor);
        if (FindSide(bounds, query.Side, query.Percentage, query.Property, area) is not { } side)
        {
            return null;
        }

        var isHorizontal = query.Property is CssPropertyId.Left or CssPropertyId.Right;
        FollowsDefaultAnchor |= MovesTogether(anchor, defaultAnchor, isHorizontal);
        return side.ToSingle();
    }

    // The part of the container for a finished style
    public AnchoredPosition CreatePosition(ComputedStyle style)
    {
        var anchor = FindDefaultAnchor(style.Rare, style.AnchorTrees);
        var area = FindArea(style.Rare, anchor);
        if (anchor is null)
        {
            return new AnchoredPosition(area, _areas.LimitArea, null, null);
        }

        var bounds = FindBounds(anchor, anchor);
        var center = new PhysicalOffset(FindMiddle(bounds.Left, bounds.Right), FindMiddle(bounds.Top, bounds.Bottom)) - area.Offset;
        PositionArea? positionArea = PositionArea.IsArea(style.Rare.PositionArea)
            ? FindPositionArea(style.Rare)
            : null;
        FollowsDefaultAnchor |= IsBesideAnchor(style);
        return new AnchoredPosition(area, _areas.AnchoredLimitArea, positionArea, center);
    }

    // Whether a property places the box beside its default anchor, although its value does not
    // contain a function.
    public static bool IsBesideAnchor(ComputedStyle style)
    {
        return PositionArea.IsArea(style.Rare.PositionArea) || IsCentered(style.Flex.AlignSelf) || IsCentered(style.Flex.JustifySelf);
    }

    // The default anchor of a finished style, or null if there is none
    public AnchorPlace? FindDefaultAnchor(ComputedStyle style)
    {
        return FindDefaultAnchor(style.Rare, style.AnchorTrees);
    }

    private static bool IsCentered(CssValue alignment)
    {
        return BoxAlignment.Create(alignment).Position is CssValueKeyword.AnchorCenter;
    }

    private static LayoutUnit FindMiddle(LayoutUnit start, LayoutUnit end)
    {
        return start + LayoutUnit.Round((end - start).ToSingle() * Half);
    }

    // Whether the box follows an anchor when the user scrolls, because the anchor is in the same
    // scroll container as the default one.
    private static bool MovesTogether(AnchorPlace anchor, AnchorPlace? defaultAnchor, bool isHorizontal)
    {
        return defaultAnchor is not null && AnchorMoves.AreMovedTogether(anchor.Node, defaultAnchor.Node, isHorizontal);
    }

    // The current place of an anchor. If the box does not follow it in a direction, this is the
    // place before scrolling.
    private PhysicalRect FindBounds(AnchorPlace anchor, AnchorPlace? defaultAnchor)
    {
        var bounds = anchor.Area.Bounds;
        var distance = _box.Tree.AnchorMoves.FindDistance(_box, anchor.Node);
        if (distance == default)
        {
            return bounds;
        }

        if (!MovesTogether(anchor, defaultAnchor, true))
        {
            distance.Left = LayoutUnit.Zero;
        }

        if (!MovesTogether(anchor, defaultAnchor, false))
        {
            distance.Top = LayoutUnit.Zero;
        }

        return bounds.Move(distance);
    }

    private AnchorPlace? FindDefaultAnchor(RareStyleGroup style, AnchorTrees trees)
    {
        var hasArea = PositionArea.IsArea(style.PositionArea);
        if (_defaultName == style.PositionAnchor && _hadArea == hasArea)
        {
            return _defaultAnchor;
        }

        _defaultName = style.PositionAnchor;
        _hadArea = hasArea;
        _defaultAnchor = AnchorNames.FindDefaultAnchor(style, _box.PseudoElement) switch
        {
            DefaultAnchorKind.None => null,
            DefaultAnchorKind.Element => FindElement(),
            DefaultAnchorKind.Named => FindAnchor(((CssIdentifierValue)style.PositionAnchor).Name, trees.DefaultAnchor),
            _ => throw new InvalidOperationException("The kind of the anchor is not defined."),
        };
        return _defaultAnchor;
    }

    // The element that this part belongs to
    private AnchorPlace? FindElement()
    {
        foreach (var place in _anchors)
        {
            if (place.Node.PseudoElement is null && place.Node.Source == _box.Source)
            {
                return place;
            }
        }

        return null;
    }

    // Finds the last element with a name in the order of the document. Its layout must be finished
    // before that of the box.
    private AnchorPlace? FindAnchor(string name, ShadowRoot? tree)
    {
        AnchorPlace? result = null;
        if (!FindScope(_box, name, tree, out var scope))
        {
            return null;
        }

        foreach (var place in _anchors)
        {
            var node = place.Node;
            var isCandidate = node != _box
                && AnchorNames.HasName(node.Style, name, tree)
                && (!place.IsAbsolute || node.IsBefore(_box))
                && FindScope(node, name, tree, out var otherScope)
                && otherScope == scope;
            if (isCandidate && (result is null || result.Node.IsBefore(node)))
            {
                result = place;
            }
        }

        return result;
    }

    // Finds the closest element that limits a name to its content, which can be the element of the
    // node itself. The scope is null for the whole document. The result is false if the node is a
    // part such as "::before" with a scope of its own, because nothing else can be in it.
    private static bool FindScope(LayoutNode node, string name, ShadowRoot? tree, out Element? scope)
    {
        scope = null;
        if (node.PseudoElement is not null && AnchorNames.IsScope(node.Style, name, tree))
        {
            return false;
        }

        for (var ancestor = node.Source; ancestor is not null; ancestor = ancestor.GetComposedParent())
        {
            if (ancestor is Element { RenderingData: ElementStyle { Style: var style } } element && AnchorNames.IsScope(style, name, tree))
            {
                scope = element;
                return true;
            }
        }

        return true;
    }

    private PositionArea FindPositionArea(RareStyleGroup style)
    {
        return PositionArea.Create(style.PositionArea, _containerDirection, _box.Style.Direction);
    }

    // The part of the container that the property "position-area" selects
    private PhysicalRect FindArea(RareStyleGroup style, AnchorPlace? anchor)
    {
        if (anchor is null)
        {
            return _areas.Area;
        }

        var container = _areas.AnchoredArea;
        if (!PositionArea.IsArea(style.PositionArea))
        {
            return container;
        }

        var bounds = FindBounds(anchor, anchor);
        var area = FindPositionArea(style);
        FindEdges(area.Horizontal, container.Left, container.Right, bounds.Left, bounds.Right, out var left, out var right);
        FindEdges(area.Vertical, container.Top, container.Bottom, bounds.Top, bounds.Bottom, out var top, out var bottom);
        return new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(right - left, bottom - top));
    }

    // Finds both ends of an area in one direction. If the anchor is outside of the container, the
    // area can also be there.
    private static void FindEdges(
        AreaSpan span,
        LayoutUnit containerStart,
        LayoutUnit containerEnd,
        LayoutUnit anchorStart,
        LayoutUnit anchorEnd,
        out LayoutUnit start,
        out LayoutUnit end)
    {
        start = span switch
        {
            AreaSpan.All or AreaSpan.Start or AreaSpan.StartToCenter => LayoutUnit.Min(containerStart, anchorStart),
            AreaSpan.Center or AreaSpan.CenterToEnd => anchorStart,
            AreaSpan.End => anchorEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(span), span, "The area is not defined."),
        };
        end = span switch
        {
            AreaSpan.All or AreaSpan.End or AreaSpan.CenterToEnd => LayoutUnit.Max(containerEnd, anchorEnd),
            AreaSpan.Center or AreaSpan.StartToCenter => anchorEnd,
            AreaSpan.Start => anchorStart,
            _ => throw new ArgumentOutOfRangeException(nameof(span), span, "The area is not defined."),
        };
    }

    // The distance between a side of the anchor and that side of the area that the property belongs
    // to. The result is null if the side is one of the other direction.
    private LayoutUnit? FindSide(PhysicalRect anchor, CssValueKeyword? side, float percentage, CssPropertyId property, PhysicalRect area)
    {
        bool isHorizontal;
        bool isEnd;
        switch (property)
        {
            case CssPropertyId.Left:
                isHorizontal = true;
                isEnd = false;
                break;
            case CssPropertyId.Right:
                isHorizontal = true;
                isEnd = true;
                break;
            case CssPropertyId.Top:
                isHorizontal = false;
                isEnd = false;
                break;
            case CssPropertyId.Bottom:
                isHorizontal = false;
                isEnd = true;
                break;
            default:
                return null;
        }

        var start = isHorizontal
            ? anchor.Left
            : anchor.Top;
        var end = isHorizontal
            ? anchor.Right
            : anchor.Bottom;
        LayoutUnit place;
        if (side is null)
        {
            var part = _containerDirection.IsReversed(isHorizontal)
                ? FullPercentage - percentage
                : percentage;
            place = start + LayoutUnit.Round((end - start).ToSingle() * part / FullPercentage);
        }
        else if (side is CssValueKeyword.Center)
        {
            place = FindMiddle(start, end);
        }
        else
        {
            if (IsEndSide(side.Value, isHorizontal, isEnd) is not { } isAnchorEnd)
            {
                return null;
            }

            place = isAnchorEnd
                ? end
                : start;
        }

        var areaStart = isHorizontal
            ? area.Left
            : area.Top;
        var areaEnd = isHorizontal
            ? area.Right
            : area.Bottom;
        return isEnd
            ? areaEnd - place
            : place - areaStart;
    }

    // Whether a word stands for the right or bottom side, or null if it belongs to the other
    // direction. The last argument is that of the property.
    private bool? IsEndSide(CssValueKeyword side, bool isHorizontal, bool isEnd)
    {
        return side switch
        {
            CssValueKeyword.Left => isHorizontal
                ? false
                : null,
            CssValueKeyword.Right => isHorizontal
                ? true
                : null,
            CssValueKeyword.Top => isHorizontal
                ? null
                : false,
            CssValueKeyword.Bottom => isHorizontal
                ? null
                : true,
            CssValueKeyword.Start => _containerDirection.IsReversed(isHorizontal),
            CssValueKeyword.End => !_containerDirection.IsReversed(isHorizontal),
            CssValueKeyword.SelfStart => _box.Style.Direction.IsReversed(isHorizontal),
            CssValueKeyword.SelfEnd => !_box.Style.Direction.IsReversed(isHorizontal),
            CssValueKeyword.Inside => isEnd,
            CssValueKeyword.Outside => !isEnd,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not defined."),
        };
    }

    private LayoutUnit FindSize(PhysicalSize size, AnchorQuery query)
    {
        var isWidth = query.Side switch
        {
            // If the word is missing, the side follows from the property.
            null => query.Property is
                CssPropertyId.Left or
                CssPropertyId.Right or
                CssPropertyId.MarginLeft or
                CssPropertyId.MarginRight or
                CssPropertyId.Width or
                CssPropertyId.MinWidth or
                CssPropertyId.MaxWidth,
            CssValueKeyword.Width => true,
            CssValueKeyword.Height => false,
            CssValueKeyword.Inline => _containerDirection.IsHorizontal,
            CssValueKeyword.Block => !_containerDirection.IsHorizontal,
            CssValueKeyword.SelfInline => _box.Style.Direction.IsHorizontal,
            CssValueKeyword.SelfBlock => !_box.Style.Direction.IsHorizontal,
            _ => throw new ArgumentException($"The size {query.Side} is not defined.", nameof(query)),
        };
        return isWidth
            ? size.Width
            : size.Height;
    }
}
