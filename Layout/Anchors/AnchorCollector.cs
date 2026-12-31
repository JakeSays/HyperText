// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Anchors;

// Collects the anchors in a box or in a line from its parts, whose layout is finished.
internal sealed class AnchorCollector
{
    private readonly LayoutNode _container;
    private readonly PhysicalSize _size;
    private readonly List<AnchorPlace> _places = [];
    private readonly Dictionary<LayoutNode, int> _indexes = [];

    // The size is that of the container around the parts.
    public AnchorCollector(LayoutNode container, PhysicalSize size)
    {
        _container = container;
        _size = size;
    }

    public static bool HasAnchors(Fragment fragment)
    {
        return !fragment.Anchors.IsEmpty || (fragment is BoxFragment && fragment.Node.IsAnchor);
    }

    // Adds the anchors in a part of the container itself.
    public void AddAll(Fragment part, PhysicalOffset offset)
    {
        foreach (var place in part.Anchors)
        {
            Add(place.Move(offset));
        }
    }

    // Adds the anchors in a child, and the child itself if it is one.
    public void Add(Fragment child, PhysicalOffset offset)
    {
        if (child is not BoxFragment box)
        {
            AddAll(child, offset);
            return;
        }

        if (box.Node.IsAnchor && !box.Style.SkipsContent)
        {
            var rect = new PhysicalRect(default, box.Size);
            var visibleRect = rect.Move(box.Node.Tree.AnchorMoves.FindStickyDistance(box.Node));
            Add(new AnchorPlace(box.Node, new AnchorArea(rect), visibleRect, false), offset, FindMatrix(box, offset), IsAbsoluteChild(box));
        }

        AddContent(box, box.Anchors, offset);
    }

    // Adds some of the anchors in a child.
    public void AddContent(BoxFragment child, ImmutableArray<AnchorPlace> anchors, PhysicalOffset offset)
    {
        if (anchors.IsEmpty || child.Style.SkipsContent)
        {
            return;
        }

        var matrix = FindMatrix(child, offset);
        var isAbsolute = IsAbsoluteChild(child);
        var clip = FindClip(child);
        var moves = child.Node.Tree.AnchorMoves;
        var contentDistance = moves.FindContentDistance(child.Node);
        var stickyDistance = moves.FindStickyDistance(child.Node);
        foreach (var place in anchors)
        {
            // The area is that of the layout, and only the visible part depends on the scroll
            // position.
            var visibleArea = place.VisibleArea?.Move(contentDistance);
            if (clip is not null)
            {
                visibleArea = Limit(visibleArea, clip.Value);
            }

            Add(new AnchorPlace(place.Node, place.Area, visibleArea?.Move(stickyDistance), false), offset, matrix, isAbsolute);
        }
    }

    public ImmutableArray<AnchorPlace> Finish()
    {
        return [.. _places];
    }

    // Adds an anchor with the coordinates of the child.
    private void Add(AnchorPlace place, PhysicalOffset offset, Matrix4x4? matrix, bool isAbsolute)
    {
        var area = place.Area;
        var visibleArea = place.VisibleArea;
        if (matrix is { } transform)
        {
            area = area.Transform(transform);
            visibleArea = visibleArea is { } visible
                ? new AnchorArea(visible).Transform(transform).Bounds
                : null;
        }

        if (!_container.Tree.Transforms.SharesSpace(_container.Style))
        {
            area = area.Flatten();
        }

        Add(new AnchorPlace(place.Node, area.Move(offset), visibleArea?.Move(offset), isAbsolute));
    }

    // Adds an anchor with the coordinates of the container.
    private void Add(AnchorPlace place)
    {
        if (_indexes.TryGetValue(place.Node, out var index))
        {
            _places[index] = _places[index].Unite(place);
            return;
        }

        _indexes.Add(place.Node, _places.Count);
        _places.Add(place);
    }

    // Whether the child is an absolute box that relates to the container, and not to an element
    // inside of it.
    private bool IsAbsoluteChild(BoxFragment child)
    {
        if (child.Node is not LayoutBox { IsAbsolute: true } box)
        {
            return false;
        }

        for (var node = box.Parent; node is not null && node != _container; node = node.Parent)
        {
            var isContainer = box.Style.IsFixed
                ? node.ContainsFixedBoxes
                : node.ContainsAbsoluteBoxes;
            if (isContainer)
            {
                return false;
            }
        }

        return true;
    }

    // The matrix in the coordinates of the part, or null if nothing changes
    private Matrix4x4? FindMatrix(BoxFragment box, PhysicalOffset offset)
    {
        return _container.Tree.Transforms.FindInnerMatrix(_container.Style, _size, box, offset);
    }

    // The area that a box limits its content to, or null. A direction that lacks a limit has the
    // size of the whole content.
    private static PhysicalRect? FindClip(BoxFragment box)
    {
        if (box.Node is not LayoutBox { IsWindowScroller: false } || !box.Style.HasClippedOverflow)
        {
            return null;
        }

        var rect = new PhysicalRect(default, box.Size).Shrink(box.Borders + box.ScrollbarRoom);
        var limit = LayoutUnit.FromPixels(1 << 20);
        var left = -limit;
        var width = limit * 2;
        if (box.Style.ClipsHorizontally)
        {
            left = rect.Left;
            width = rect.Size.Width;
        }

        var top = -limit;
        var height = limit * 2;
        if (box.Style.ClipsVertically)
        {
            top = rect.Top;
            height = rect.Size.Height;
        }

        return new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(width, height));
    }

    // The common part of both, or null if they do not even touch.
    private static PhysicalRect? Limit(PhysicalRect? area, PhysicalRect clip)
    {
        if (area is not { } rect)
        {
            return null;
        }

        var left = LayoutUnit.Max(rect.Left, clip.Left);
        var top = LayoutUnit.Max(rect.Top, clip.Top);
        var right = LayoutUnit.Min(rect.Right, clip.Right);
        var bottom = LayoutUnit.Min(rect.Bottom, clip.Bottom);
        return right < left || bottom < top
            ? null
            : new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(right - left, bottom - top));
    }
}
