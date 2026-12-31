// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// The floating boxes on both sides of a free area, if at least one of them has a shape. Each line
// then has another width.
internal sealed class ShapedAreas
{
    private readonly List<ExclusionArea> _left;
    private readonly List<ExclusionArea> _right;

    public ShapedAreas()
        : this([], [])
    {
    }

    private ShapedAreas(List<ExclusionArea> left, List<ExclusionArea> right)
    {
        _left = left;
        _right = right;
    }

    public ShapedAreas Clone()
    {
        return new ShapedAreas([.. _left], [.. _right]);
    }

    public void Add(ExclusionArea area)
    {
        var areas = area.Side is FloatSide.Left
            ? _left
            : _right;
        areas.Add(area);
    }

    // Whether the lines from here on have the usual width.
    public bool IsBelowAll(LayoutUnit offset)
    {
        return IsBelowAll(_left, offset) && IsBelowAll(_right, offset);
    }

    // The left end of a line. The block starts at the first position, and the free area is the
    // usual one for boxes that do not have a shape.
    public LayoutUnit FindLeft(FlowRect freeArea, LayoutUnit blockLeft, LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        if (_left.Count == 0)
        {
            return freeArea.LineStart;
        }

        var left = blockLeft;
        foreach (var area in _left)
        {
            if (!Intersects(area, lineOffset, lineHeight))
            {
                continue;
            }

            if (area.Shape is null)
            {
                left = LayoutUnit.Max(left, area.Rect.LineEnd);
            }
            else if (area.Shape.FindInterval(area.Rect, lineOffset, lineHeight) is { } interval)
            {
                left = LayoutUnit.Max(left, interval.Right);
            }
        }

        return LayoutUnit.Min(left, freeArea.LineEnd);
    }

    // The right end of a line. The block ends at the first position.
    public LayoutUnit FindRight(FlowRect freeArea, LayoutUnit blockRight, LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        if (_right.Count == 0)
        {
            return freeArea.LineEnd;
        }

        var right = blockRight;
        foreach (var area in _right)
        {
            if (!Intersects(area, lineOffset, lineHeight))
            {
                continue;
            }

            if (area.Shape is null)
            {
                right = LayoutUnit.Min(right, area.Rect.LineStart);
            }
            else if (area.Shape.FindInterval(area.Rect, lineOffset, lineHeight) is { } interval)
            {
                right = LayoutUnit.Min(right, interval.Left);
            }
        }

        return LayoutUnit.Max(right, freeArea.LineStart);
    }

    private static bool IsBelowAll(List<ExclusionArea> areas, LayoutUnit offset)
    {
        foreach (var area in areas)
        {
            if (offset < area.Rect.BlockEnd)
            {
                return false;
            }
        }

        return true;
    }

    private static bool Intersects(ExclusionArea area, LayoutUnit lineOffset, LayoutUnit lineHeight)
    {
        return lineOffset < area.Rect.BlockEnd && lineOffset + lineHeight > area.Rect.BlockStart;
    }
}
