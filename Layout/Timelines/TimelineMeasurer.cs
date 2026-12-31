// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Animations.Timelines;
using HyperText.Style.Values;

namespace HyperText.Layout.Timelines;

// Finds the current positions of the timelines that animations follow, such as "scroll()" and
// "view()".
internal sealed class TimelineMeasurer
{
    private readonly LayoutTree _tree;
    private readonly NodePlaces _places;
    private readonly Dictionary<LayoutBox, ShapeMeasurer> _shapes = [];

    private TimelineMeasurer(LayoutTree tree)
    {
        _tree = tree;
        _places = new NodePlaces(tree);
    }

    // Passes the positions to the style engine after a layout. The result is true if styles change
    // because of them, and another layout is necessary.
    public static bool Update(LayoutTree tree)
    {
        return tree.Engine.Animations.DependsOnLayout && tree.Engine.Animations.UpdateTimelines(new TimelineMeasurer(tree).Measure);
    }

    private static bool IsHorizontal(CssValueKeyword axis, CssWritingDirection direction)
    {
        return axis switch
        {
            CssValueKeyword.Block => !direction.IsHorizontal,
            CssValueKeyword.Inline => direction.IsHorizontal,
            CssValueKeyword.X => true,
            CssValueKeyword.Y => false,
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "The word does not describe a direction."),
        };
    }

    private static bool CanScroll(LayoutBox box, bool isHorizontal)
    {
        return box.IsScrollContainer && box.Style.CanScroll(isHorizontal);
    }

    // If nobody can scroll, the element is in the middle of the visible part. Animations at its
    // entry are finished then, and those at its exit have not started.
    private static TimelineState CreateMiddleState(double size, double visibleSize)
    {
        // An empty element would not have an entry or an exit.
        const double MinimumSize = 1;
        const double Half = 0.5;
        size = double.Max(size, MinimumSize);
        var length = visibleSize + size;
        return new TimelineState(length * Half, length, 0, length, size, size);
    }

    // All parts of a box count together.
    private static double FindSize(LayoutNode node, PhysicalSize size, bool isHorizontal)
    {
        if (node is LayoutBox box && box.Style.Direction.IsHorizontal != isHorizontal && !box.GetParts().IsEmpty)
        {
            return box.GetTotalBlockSize(box.Style.Direction).ToDouble();
        }

        return FindLength(size, isHorizontal).ToDouble();
    }

    private static LayoutUnit FindLength(PhysicalSize size, bool isHorizontal)
    {
        return isHorizontal
            ? size.Width
            : size.Height;
    }

    private static LayoutUnit FindStart(PhysicalRect rect, bool isHorizontal)
    {
        return isHorizontal
            ? rect.Left
            : rect.Top;
    }

    private static StyleLength FindScrollPadding(ComputedStyle style, bool isHorizontal, bool isFarSide)
    {
        if (isHorizontal)
        {
            return isFarSide
                ? style.Scroll.ScrollPaddingRight
                : style.Scroll.ScrollPaddingLeft;
        }

        return isFarSide
            ? style.Scroll.ScrollPaddingBottom
            : style.Scroll.ScrollPaddingTop;
    }

    private TimelineState Measure(ScrollTimeline timeline)
    {
        var isWindow = timeline.Kind is TimelineKind.Root || (timeline.Kind is TimelineKind.Self && IsWindow(timeline.Target));
        var isInContainer = timeline.Kind is TimelineKind.Nearest or TimelineKind.View;
        var node = isWindow
            ? _tree.Root
            : _places.FindNode(timeline.Target);
        if (node is null && isInContainer)
        {
            node = FindImage(timeline.Target);
        }

        if (node is null)
        {
            return default;
        }

        var directionNode = isInContainer
            ? FindContainer(node, null)
            : node;
        var isHorizontal = IsHorizontal(timeline.Axis, directionNode.Style.Direction);
        var container = isInContainer
            ? FindContainer(node, isHorizontal)
            : node as LayoutBox;
        if (container is null || (container != _tree.Root && !CanScroll(container, isHorizontal)))
        {
            return default;
        }

        return timeline.Kind is TimelineKind.View
            ? MeasureView(timeline, node, container, isHorizontal)
            : MeasureScroll(container, isHorizontal);
    }

    // Whether the element stands for the window. In quirks mode, this is the body, unless it
    // scrolls on its own.
    private bool IsWindow(StyleTarget target)
    {
        if (target.PseudoElement is not null)
        {
            return false;
        }

        var document = _tree.Document;
        return _tree.IsQuirksMode
            ? target.Element == document.Body && _places.FindNode(target) is not LayoutBox { IsScrollContainer: true }
            : target.Element == document.DocumentElement;
    }

    // Finds the closest scroll container for a direction, or for any of the two. If there is none,
    // the box of the window is the result.
    private LayoutBox FindContainer(LayoutNode start, bool? isHorizontal)
    {
        for (var node = ScrollContainers.FindContainingNode(start); node is not null; node = ScrollContainers.FindContainingNode(node))
        {
            // The property "overflow" of an image does not make it one.
            if (node is not LayoutBox { IsScrollContainer: true, Kind: not LayoutBoxKind.Replaced } box)
            {
                continue;
            }

            if (isHorizontal is not { } direction || CanScroll(box, direction))
            {
                return box;
            }
        }

        return _tree.Root;
    }

    private TimelineState MeasureScroll(LayoutBox container, bool isHorizontal)
    {
        if (_tree.VisibleArea is null)
        {
            // Nobody can scroll here, so this is always the start.
            return new TimelineState(0, 1, 0, 1);
        }

        MeasureContainer(container, isHorizontal, out var position, out var limit, out _);
        return new TimelineState(double.Clamp(position, 0, limit), limit, 0, limit);
    }

    // The box around the SVG image that contains an element, or null for all other elements
    private LayoutBox? FindImage(StyleTarget target)
    {
        if (target is not { Element: SvgElement, PseudoElement: null })
        {
            return null;
        }

        for (var node = target.Element.GetComposedParent(); node is SvgElement element; node = element.GetComposedParent())
        {
            if (_places.FindNode(new StyleTarget(element)) is LayoutBox { Source: SvgRootElement } image)
            {
                return image;
            }
        }

        return null;
    }

    // The place of an element in the image of a box, or null for all other elements
    private PhysicalRect? MeasureShape(StyleTarget target, LayoutNode node)
    {
        if (target.Element == node.Source || target.Element is not SvgElement element || node is not LayoutBox image)
        {
            return null;
        }

        if (!_shapes.TryGetValue(image, out var shapes))
        {
            shapes = _tree.CreateShapeMeasurer(image);
            _shapes.Add(image, shapes);
        }

        return shapes.Measure(element);
    }

    private TimelineState MeasureView(ScrollTimeline timeline, LayoutNode node, LayoutBox container, bool isHorizontal)
    {
        var place = _places.Find(node, container);
        var shape = MeasureShape(timeline.Target, node);
        if (_tree.VisibleArea is null)
        {
            // On paper, the box can be on a later page.
            var unplacedSize = (node as LayoutBox)?.LastResult?.Box.Size ?? default;
            var middleSize = shape is null
                ? FindSize(node, place?.Size ?? unplacedSize, isHorizontal)
                : FindLength(shape.Value.Size, isHorizontal).ToDouble();
            return CreateMiddleState(middleSize, FindLength(FindVisibleArea(container).Size, isHorizontal).ToDouble());
        }

        if (place is not { } visiblePlace)
        {
            return default;
        }

        MeasureContainer(container, isHorizontal, out var position, out var limit, out var visibleSize);
        var currentOffset = visiblePlace.Offset;
        var stickyBox = FindStickyBox(node, container, ref visiblePlace);
        var stickyDistance = currentOffset - visiblePlace.Offset;
        var isReversed = container.Style.Direction.IsReversed(isHorizontal);
        var size = FindSize(node, visiblePlace.Size, isHorizontal);
        if (shape is not null)
        {
            visiblePlace = shape.Value.Move(visiblePlace.Offset);
            size = FindLength(visiblePlace.Size, isHorizontal).ToDouble();
        }

        var distance = FindDistance(container, visiblePlace, size, isHorizontal);
        var start = distance - visibleSize + FindInset(timeline.InsetEnd, container, isHorizontal, !isReversed, visibleSize);
        var end = distance + size - FindInset(timeline.InsetStart, container, isHorizontal, isReversed, visibleSize);
        var state = new TimelineState(position, limit, start, end, size, size);
        var axis = isHorizontal
            ? stickyBox?.Horizontal
            : stickyBox?.Vertical;
        if (axis is null || isReversed)
        {
            return state;
        }

        // The place of the box contains the distances of the sticky boxes around it, but not its
        // own one.
        var placeBesideBox = FindStart(visiblePlace.Move(stickyDistance), isHorizontal) - axis.Distance;
        return StickyTimeline.Extend(state, axis, placeBesideBox.ToDouble(), size, visibleSize);
    }

    // The closest sticky box around an element, which can be the element itself. The place becomes
    // that from the layout, before any sticky or fixed box in the container has moved.
    private StickyState? FindStickyBox(LayoutNode start, LayoutBox container, ref PhysicalRect place)
    {
        StickyState? result = null;
        var node = start;
        while (node != container)
        {
            if (_tree.StickyBoxes.TryGetValue(node, out var state))
            {
                result ??= state;
                place.Offset -= state.Distance;
            }

            if (ScrollContainers.FindContainingNode(node) is not { } outer)
            {
                break;
            }

            if (outer == _tree.Root && node is LayoutBox && node.Style.IsFixed)
            {
                place.Offset -= _tree.WindowPosition;
            }

            node = outer;
        }

        return result;
    }

    // The area inside of the borders and scroll bars of a scroll container, in the coordinates of
    // the page. For the window, this is the visible part.
    private PhysicalRect FindVisibleArea(LayoutBox container)
    {
        if (container == _tree.Root)
        {
            return _tree.VisibleArea ?? new PhysicalRect(default, _tree.WindowSize);
        }

        return _places.Find(container, container) is { } place && container.LastResult?.Box is { } fragment
            ? place.Shrink(fragment.Borders + fragment.ScrollbarRoom)
            : default;
    }

    // Everything that the user can scroll to, in the coordinates of the page
    private PhysicalRect FindContentArea(LayoutBox container, PhysicalRect visibleArea)
    {
        if (container.LastResult?.Box is not { } fragment)
        {
            return visibleArea;
        }

        if (container != _tree.Root)
        {
            var place = _places.Find(container, container)?.Offset ?? default;
            return _tree.MeasureContentArea(fragment).Move(place - (fragment.Scroll?.Position ?? default));
        }

        var size = _tree.MeasureOverflow(fragment);
        return new PhysicalRect(
            default,
            new PhysicalSize(LayoutUnit.Max(size.Width, visibleArea.Size.Width), LayoutUnit.Max(size.Height, visibleArea.Size.Height)));
    }

    // Finds the scroll position, the last possible one, and the length of the visible part. Only
    // the window can move so far.
    private void MeasureContainer(LayoutBox container, bool isHorizontal, out double position, out double limit, out double visibleSize)
    {
        var visibleArea = FindVisibleArea(container);
        var contentArea = FindContentArea(container, visibleArea);
        var visibleLength = FindLength(visibleArea.Size, isHorizontal);
        var contentLength = FindLength(contentArea.Size, isHorizontal);
        var distance = FindStart(visibleArea, isHorizontal) - FindStart(contentArea, isHorizontal);
        if (container.Style.Direction.IsReversed(isHorizontal))
        {
            distance = contentLength - visibleLength - distance;
        }

        position = distance.ToDouble();
        limit = LayoutUnit.Max(contentLength - visibleLength, LayoutUnit.Zero).ToDouble();
        visibleSize = visibleLength.ToDouble();
    }

    // The distance of an element from the start of the content
    private double FindDistance(LayoutBox container, PhysicalRect place, double size, bool isHorizontal)
    {
        var contentArea = FindContentArea(container, FindVisibleArea(container));
        var distance = (FindStart(place, isHorizontal) - FindStart(contentArea, isHorizontal)).ToDouble();
        return container.Style.Direction.IsReversed(isHorizontal)
            ? FindLength(contentArea.Size, isHorizontal).ToDouble() - distance - size
            : distance;
    }

    // The word "auto" stands for the padding that the author has chosen for scrolling to an
    // element. The window has that of the root element.
    private double FindInset(StyleLength inset, LayoutBox container, bool isHorizontal, bool isFarSide, double visibleSize)
    {
        if (inset.IsAuto)
        {
            var style = container == _tree.Root && _tree.Document.DocumentElement?.RenderingData is ElementStyle rootStyle
                ? rootStyle.Style
                : container.Style;
            inset = FindScrollPadding(style, isHorizontal, isFarSide);
        }

        return LayoutUnit.FromPixels(inset.Resolve((float)visibleSize)).ToDouble();
    }
}
