// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;
using HyperText.Style.Anchors;
using HyperText.Style.Containers;

namespace HyperText.Layout.Anchors;

// Finds the position of an absolute box that depends on anchors. If the box does not fit there, it
// can have other positions.
internal sealed class AnchoredLayout
{
    // Stands for the original position.
    private const int FirstPosition = -1;

    private readonly AbsoluteContainer _container;
    private readonly OutOfFlowBox _candidate;
    private readonly LayoutBox _box;
    private readonly Element _element;
    private readonly bool _isMeasuring;
    private readonly AnchorResolver _resolver;
    private readonly ImmutableArray<PositionFallback> _fallbacks;

    // The last layout, which is often that with the chosen position
    private AbsoluteBoxLayout? _layout;
    private int _position;

    private AnchoredLayout(AbsoluteContainer container, OutOfFlowBox candidate, Element element, bool isMeasuring)
    {
        _container = container;
        _candidate = candidate;
        _box = candidate.Box;
        _element = element;
        _isMeasuring = isMeasuring;
        _resolver = container.CreateResolver(candidate);
        _fallbacks = PositionFallback.Create(_box.OriginalStyle);
    }

    // Finds the size and the place of any absolute box. If the layout only measures the box, it
    // still has to become a part of its page.
    public static AbsoluteBoxLayout Create(AbsoluteContainer container, OutOfFlowBox candidate, bool isMeasuring = false)
    {
        var box = candidate.Box;
        return box.Source is Element element && AnchorNames.NeedsAnchors(box.OriginalStyle, box.PseudoElement)
            ? new AnchoredLayout(container, candidate, element, isMeasuring).Run()
            : AbsoluteBoxLayout.Create(container, candidate, null, isMeasuring);
    }

    private AbsoluteBoxLayout Run()
    {
        var visibility = _box.OriginalStyle.Rare.PositionVisibility;
        var hidesOverflow = AnchorNames.Contains(visibility, CssValueKeyword.NoOverflow);
        var position = FirstPosition;
        var isTooLarge = false;
        if (!_fallbacks.IsEmpty)
        {
            position = FindPosition(out isTooLarge);
        }

        var layout = LayoutAt(position)!;
        if (hidesOverflow && _fallbacks.IsEmpty)
        {
            isTooLarge = !layout.Fits;
        }

        var style = _box.Style;
        var anchor = _resolver.FindDefaultAnchor(style);
        var needsAnchor = _resolver.ReferencesDefaultAnchor || AnchorResolver.IsBesideAnchor(style);
        var lacksAnchor = AnchorNames.Contains(visibility, CssValueKeyword.AnchorValid) && needsAnchor && anchor is null;
        var hidesWithAnchor = AnchorNames.Contains(visibility, CssValueKeyword.AnchorVisible) && _resolver.FollowsDefaultAnchor;
        var hidingAnchor = hidesWithAnchor
            ? anchor
            : null;
        _box.Anchored = new AnchoredState(hidingAnchor, (hidesOverflow && isTooLarge) || lacksAnchor, FindFallback(position), _resolver.ContainerDirection);
        _box.Tree.AnchoredBoxes.Add(_box);
        _box.Tree.HasAnchoredBoxes = true;
        return layout;
    }

    private PositionFallback? FindFallback(int position)
    {
        return position is FirstPosition
            ? null
            : _fallbacks[position];
    }

    // Finds the first position where the box does not overflow, or the one with the most space. If
    // the position from the last frame still fits, the box stays there.
    private int FindPosition(out bool isTooLarge)
    {
        var value = _box.OriginalStyle.Rare.PositionTryFallbacks;
        var order = _box.OriginalStyle.Rare.PositionTryOrder;
        var memory = _box.Tree.Positions.FindMemory(_element, _box.PseudoElement);
        var lastPosition = memory.Find(value);
        var positions = new List<FittingPosition>();
        var count = 0;
        isTooLarge = false;
        for (var i = FirstPosition; i < _fallbacks.Length && count < _box.Tree.MaximumPositionCount; i++)
        {
            if (LayoutAt(i) is not { } layout)
            {
                // The rule for this position is missing.
                continue;
            }

            count++;
            if (!Fits(layout, i, memory))
            {
                continue;
            }

            if (i == lastPosition)
            {
                memory.Add(value, i);
                return i;
            }

            positions.Add(new FittingPosition(i, layout.AreaSize));
            if (lastPosition is null && order is CssValueKeyword.Normal)
            {
                break;
            }
        }

        if (positions.Count == 0)
        {
            isTooLarge = true;
            return lastPosition is { } last && LayoutAt(last) is not null
                ? last
                : FirstPosition;
        }

        var result = FindLargest(positions, order);
        memory.Add(value, result);
        return result;
    }

    // Conditions of "@container" can change the content for a position, and with it the size of the
    // box. A layout only has the styles for one of the positions, so the tests of the others are
    // uncertain. If the box gets one of these, there is another layout with other styles. The
    // results of certain tests remain valid until then.
    private bool Fits(AbsoluteBoxLayout layout, int position, PositionMemory memory)
    {
        var containers = _box.Tree.Engine.Containers;
        var isContainer = _box.PseudoElement is null
            && containers.Contains(_element)
            && (ContainerSelector.FindTypes(_box.OriginalStyle) & ContainerTypes.Anchored) != 0;
        if (!isContainer)
        {
            return layout.Fits;
        }

        if (Equals(FindFallback(position), containers.FindSize(_element).Position))
        {
            memory.AddTest(position, layout.AreaSize, layout.Fits);
            return layout.Fits;
        }

        return memory.FindTest(position, layout.AreaSize) ?? layout.Fits;
    }

    // Finds the position with the largest area in one direction. The first one wins if several of
    // them are equal, or if the order is that of the list.
    private int FindLargest(List<FittingPosition> positions, CssValueKeyword order)
    {
        var isHorizontal = _resolver.ContainerDirection.IsHorizontal;
        bool isWidth;
        switch (order)
        {
            case CssValueKeyword.Normal:
                return positions[0].Index;
            case CssValueKeyword.MostWidth:
                isWidth = true;
                break;
            case CssValueKeyword.MostHeight:
                isWidth = false;
                break;
            case CssValueKeyword.MostInlineSize:
                isWidth = isHorizontal;
                break;
            case CssValueKeyword.MostBlockSize:
                isWidth = !isHorizontal;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(order), order, "The order is not defined.");
        }

        var result = positions[0];
        foreach (var position in positions)
        {
            var isLarger = isWidth
                ? position.Size.Width > result.Size.Width
                : position.Size.Height > result.Size.Height;
            if (isLarger)
            {
                result = position;
            }
        }

        return result.Index;
    }

    // Finds the place of the box with one of its positions. The result is null if the rule for the
    // position is missing.
    private AbsoluteBoxLayout? LayoutAt(int position)
    {
        if (_layout is not null && _position == position)
        {
            return _layout;
        }

        _resolver.Restart();
        var engine = _box.Tree.Engine;
        if (engine.FindPositionStyle(_element, _box.PseudoElement, _resolver, FindFallback(position)) is not { } style)
        {
            return null;
        }

        var elementStyle = FindElementStyle();
        var positionStyle = _box.OriginalStyle == elementStyle
            ? style
            : engine.ReplacePosition(_box.OriginalStyle, elementStyle, style);
        _box.ChangePosition(positionStyle);
        _position = position;
        _layout = AbsoluteBoxLayout.Create(_container, _candidate, _resolver.CreatePosition(_box.Style), _isMeasuring);
        return _layout;
    }

    // The style before the tree changed it, for example because of the direction of the page
    private ComputedStyle FindElementStyle()
    {
        var style = (ElementStyle)_element.RenderingData!;
        return _box.PseudoElement is { } part
            ? style.FindPseudoElement(part)!
            : style.Style;
    }

    private readonly struct FittingPosition
    {
        public int Index { get; }

        // The size of the area that the box could use
        public PhysicalSize Size { get; }

        public FittingPosition(int index, PhysicalSize size)
        {
            Index = index;
            Size = size;
        }
    }
}
