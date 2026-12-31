// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Grids;

// Tracks that always get the same size, while the grid looks for it. All sizes are those of the
// whole set.
internal sealed class TrackSet
{
    public int TrackCount { get; }

    // The size in the style. A percentage of an unknown size counts as "auto".
    public TrackSize Size { get; }

    public LayoutUnit BaseSize { get; private set; }

    // The largest size, or indefinite if it does not have a limit
    public LayoutUnit GrowthLimit { get; private set; }

    // The argument of "fit-content()", or indefinite
    public LayoutUnit ContentLimit { get; }

    // How much the items of the current group add. It is indefinite if none of them is in these
    // tracks.
    public LayoutUnit PlannedIncrease { get; set; }

    // The same for a single item
    public LayoutUnit ItemIncrease { get; set; }

    // Whether the growth limit was not known before the last step, so it can still grow.
    public bool IsInfinitelyGrowable { get; set; }

    // The share of the free space
    public float Share => Size.Share!.Value * TrackCount;

    // The growth limit, or else the current size
    public LayoutUnit DefiniteGrowthLimit => GrowthLimit.IsIndefinite
        ? BaseSize
        : GrowthLimit;

    public TrackSet(int trackCount, TrackSize size, LayoutUnit availableSize)
    {
        TrackCount = trackCount;
        Size = availableSize.IsIndefinite
            ? size.RemovePercentages()
            : size;
        ContentLimit = Size.ContentLimit is { } limit
            ? limit.ToLayoutUnit(availableSize) * trackCount
            : LayoutUnit.Indefinite;
        GrowthLimit = Size.IsMaximumFixed
            ? Size.Maximum.ToLayoutUnit(availableSize) * trackCount
            : LayoutUnit.Indefinite;
        var minimum = Size.IsMinimumFixed
            ? Size.Minimum.ToLayoutUnit(availableSize) * trackCount
            : LayoutUnit.Zero;
        SetBaseSize(minimum);
    }

    public void SetBaseSize(LayoutUnit size)
    {
        BaseSize = size;
        if (!GrowthLimit.IsIndefinite && GrowthLimit < size)
        {
            GrowthLimit = size;
        }
    }

    public void SetGrowthLimit(LayoutUnit limit)
    {
        GrowthLimit = limit;
    }
}
