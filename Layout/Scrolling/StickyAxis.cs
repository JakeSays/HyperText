// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Scrolling;

// Where a sticky box is in one direction. All places are those on the page after the user has
// scrolled, so the boxes around this one already have their own distances.
internal sealed class StickyAxis
{
    // The place from the layout
    public AxisRange Box { get; }

    // The box never leaves the content of the box around it.
    public AxisRange Container { get; }

    // How far the box stays away from both edges of the visible area, or null if it can move over
    // the edge
    public LayoutUnit? StartInset { get; }

    public LayoutUnit? EndInset { get; }

    // How far the box has moved
    public LayoutUnit Distance { get; }

    // The area is the visible part of the content that the user scrolls. In a reversed direction,
    // the box prefers the end of the area if it is too large for both insets.
    public StickyAxis(AxisRange box, AxisRange container, AxisRange area, LayoutUnit? startInset, LayoutUnit? endInset, bool isReversed)
    {
        Box = box;
        Container = container;
        StartInset = startInset;
        EndInset = endInset;
        if (startInset is { } start && endInset is { } end)
        {
            var freeSpace = area.Length - box.Length - start - end;
            if (freeSpace < LayoutUnit.Zero && isReversed)
            {
                StartInset = start + freeSpace;
            }
            else if (freeSpace < LayoutUnit.Zero)
            {
                EndInset = end + freeSpace;
            }
        }

        // The start is more important than the end, so it counts from the original place as well.
        Distance = FindDistanceFromEnd(area) + FindDistanceFromStart(area);
    }

    private LayoutUnit FindDistanceFromEnd(AxisRange area)
    {
        if (EndInset is not { } inset)
        {
            return LayoutUnit.Zero;
        }

        var distance = (area.End - inset - Box.End).ClampPositiveToZero();
        var limit = (Container.Start - Box.Start).ClampPositiveToZero();
        return LayoutUnit.Max(distance, limit);
    }

    private LayoutUnit FindDistanceFromStart(AxisRange area)
    {
        if (StartInset is not { } inset)
        {
            return LayoutUnit.Zero;
        }

        var distance = (area.Start + inset - Box.Start).ClampNegativeToZero();
        var limit = (Container.End - Box.End).ClampNegativeToZero();
        return LayoutUnit.Min(distance, limit);
    }
}
