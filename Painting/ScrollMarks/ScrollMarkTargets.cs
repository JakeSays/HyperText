// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.ScrollMarks;
using HyperText.Painting.Pages;
using HyperText.Style;
using HyperText.Style.Selectors;

namespace HyperText.Painting.ScrollMarks;

// Connects scroll marks with places on a page.
internal static class ScrollMarkTargets
{
    // The scroll button or mark that contains a node, or null
    public static StyleTarget? FindPart(LayoutNode start)
    {
        for (var node = start; node is not null; node = node.Parent)
        {
            if (Create(node) is { } part)
            {
                return part.PseudoElement is CssPseudoElement.ScrollMarkerGroup
                    ? null
                    : part;
            }
        }

        return null;
    }

    // The group of scroll marks that contains a node, or null
    public static StyleTarget? FindGroup(LayoutNode start)
    {
        for (var node = start; node is not null; node = node.Parent)
        {
            if (Create(node) is { PseudoElement: CssPseudoElement.ScrollMarkerGroup } group)
            {
                return group;
            }
        }

        return null;
    }

    // The button, the mark or the group whose outermost node this is, or null for all others
    public static StyleTarget? FindStart(LayoutNode node)
    {
        // The content of a mark is a part of the same element.
        var isInside = node.Parent is { } parent && parent.PseudoElement == node.PseudoElement && parent.Source == node.Source;
        return isInside
            ? null
            : Create(node);
    }

    // The current place of a node on the page, or that of a column in it. The result is null if it
    // is not displayed.
    public static PhysicalRect? FindArea(RenderedPage page, LayoutNode node, int? columnIndex)
    {
        return new ContentAreaFinder(page.Root, default, new HashSet<LayoutNode> { node }, true).Find(node, columnIndex);
    }

    // The mark that becomes the current one if something in the content becomes visible, for
    // example because of a link to it. This is the mark of the element itself, or the last one
    // before it. The mark of a column is only the better one if the mark before the element is not
    // for something in the same column.
    public static ScrollMark? FindMark(RenderedPage page, ScrollMarkList list, LayoutNode target)
    {
        if (target == list.Owner)
        {
            return null;
        }

        var tree = page.Tree;
        var place = tree.GetPlaceInOrder(target);
        ScrollMark? result = null;
        foreach (var mark in list.Marks)
        {
            if (mark.ColumnIndex is not null || mark.Destination is not { } destination)
            {
                continue;
            }

            if (destination == target)
            {
                return mark;
            }

            var isBefore = tree.GetPlaceInOrder(destination) < place;
            if (isBefore && (result is null || tree.GetPlaceInOrder(result.Destination!) < tree.GetPlaceInOrder(destination)))
            {
                result = mark;
            }
        }

        return FindColumnMark(page, list, target, result) ?? result;
    }

    private static StyleTarget? Create(LayoutNode node)
    {
        return node is { PseudoElement: { } part, Source: Element element } && ScrollControl.IsControl(part)
            ? ScrollControl.CreateTarget(element, part, node.ColumnIndex)
            : null;
    }

    private static ScrollMark? FindColumnMark(RenderedPage page, ScrollMarkList list, LayoutNode target, ScrollMark? previousMark)
    {
        foreach (var mark in list.Marks)
        {
            if (mark.ColumnIndex is null || mark.Destination != list.Owner)
            {
                continue;
            }

            if (FindArea(page, target, null) is not { } targetArea
                || FindArea(page, mark.Destination!, mark.ColumnIndex) is not { } column
                || !column.Intersects(targetArea))
            {
                continue;
            }

            var isInSameColumn = previousMark?.Destination is { } destination
                && FindArea(page, destination, null) is { } area
                && column.Intersects(area);
            return isInSameColumn
                ? null
                : mark;
        }

        return null;
    }
}
