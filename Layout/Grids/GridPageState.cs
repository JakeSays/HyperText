// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// How far the layout of a grid on paper is. Each page changes a copy, because its layout can run
// several times.
internal sealed class GridPageState
{
    // The place of each item in a layout that ignores pages, together with everything that breaks
    // have added so far
    public LogicalOffset[] Offsets { get; }

    // How far breaks have moved each set of rows
    public LayoutUnit[] RowAdjustments { get; }

    // The absolute children whose place is not known yet
    public List<LayoutBox> AbsoluteBoxes { get; }

    // The tracks. A row can become higher because of a break.
    public GridSubtree Subtree { get; set; }

    // How much of the gaps at the ends of the pages is missing. This is zero or negative.
    public LayoutUnit GapAdjustment { get; set; }

    // The first gap that is not on the pages so far
    public int NextRowGap { get; set; }

    // The height of the content of all pages
    public LayoutUnit IntrinsicBlockSize { get; set; }

    // The height of the content on the pages so far
    public LayoutUnit FlowOffset { get; set; }

    public GridPageState(LogicalOffset[] offsets, GridSubtree subtree, LayoutUnit intrinsicBlockSize, List<LayoutBox> absoluteBoxes)
    {
        Offsets = offsets;
        RowAdjustments = new LayoutUnit[subtree.Tracks.GetTracks(GridAxis.Rows).SetCount + 1];
        AbsoluteBoxes = absoluteBoxes;
        Subtree = subtree;
        IntrinsicBlockSize = intrinsicBlockSize;
    }

    private GridPageState(GridPageState other)
    {
        Offsets = [.. other.Offsets];
        RowAdjustments = [.. other.RowAdjustments];
        AbsoluteBoxes = [.. other.AbsoluteBoxes];
        Subtree = other.Subtree;
        GapAdjustment = other.GapAdjustment;
        NextRowGap = other.NextRowGap;
        IntrinsicBlockSize = other.IntrinsicBlockSize;
        FlowOffset = other.FlowOffset;
    }

    public GridPageState Copy()
    {
        return new GridPageState(this);
    }
}
