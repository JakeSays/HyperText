// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// A grid or a subgrid while the outermost grid looks for the sizes of all tracks.
internal sealed class GridSizingNode
{
    // The tracks from the grid around this one at the time when the sizes below were measured
    private GridTracks? _measuredTracks;

    public GridSizingTree Tree { get; }

    public LayoutBlock Box { get; }

    public GridPlacement Placement { get; }

    public GridTrackData Tracks { get; } = new();

    // The items of this grid
    public List<GridItem> Items { get; }

    // The same, followed by the items of all subgrids that change the sizes of the tracks here
    public List<GridItem> AllItems { get; }

    // The subgrids in the order of the items
    public List<GridSizingNode> Subgrids { get; } = [];

    // The smallest and the largest useful size of a subgrid, in the direction in which it has its
    // own tracks
    public MinMaxSizes? MeasuredSizes { get; private set; }

    public GridSizingNode(GridSizingTree tree, LayoutBlock box, GridPlacement placement, List<GridItem> items)
    {
        Tree = tree;
        Box = box;
        Placement = placement;
        Items = items;
        AllItems = [.. items];
    }

    public void SetMeasuredSizes(MinMaxSizes sizes, GridAxis axis)
    {
        MeasuredSizes = sizes;
        _measuredTracks = Tracks.GetTracks(axis.Opposite).Copy();
    }

    // Clears the measured sizes if they belong to other tracks, here or in one of the subgrids. The
    // result is true if this happened.
    public bool UpdateMeasuredSizes(GridAxis axis)
    {
        var isOutdated = false;
        var index = 0;
        foreach (var item in Items)
        {
            if (item.IsSubgrid)
            {
                isOutdated |= Subgrids[index].UpdateMeasuredSizes(item.GetSubgridAxis(axis));
                index++;
            }
        }

        if (!Tracks.HasOwnTracksOnlyIn(axis))
        {
            return isOutdated;
        }

        isOutdated |= _measuredTracks is { } tracks && !tracks.Equals(Tracks.GetTracks(axis.Opposite));
        if (isOutdated)
        {
            MeasuredSizes = null;
            _measuredTracks = null;
        }

        return isOutdated;
    }

    // Copies the sizes that are known so far.
    public GridSubtree CreateSubtree()
    {
        var subgrids = ImmutableArray.CreateBuilder<GridSubtree>(Subgrids.Count);
        foreach (var subgrid in Subgrids)
        {
            subgrids.Add(subgrid.CreateSubtree());
        }

        return new GridSubtree(Tracks.Copy(), Placement, subgrids.MoveToImmutable());
    }
}
