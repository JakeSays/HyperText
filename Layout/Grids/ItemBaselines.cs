// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Grids;

// The baselines of items in a row or in a column, which line up with each other.
internal static class ItemBaselines
{
    // The baseline that the item shares with others. An item in several tracks lines up in its
    // first or in its last one.
    public static LayoutUnit GetTrackBaseline(ItemAxis itemAxis, GridTrackData tracks, GridAxis axis)
    {
        return tracks.FindBaselines(axis)?.GetBaseline(FindSet(itemAxis), itemAxis.IsInMajorBaselineGroup) ?? LayoutUnit.Minimum;
    }

    // The baseline of the item from the edge that its group counts from
    public static LayoutUnit GetBaseline(BoxFragment fragment, GridItem item, ItemAxis itemAxis)
    {
        var direction = itemAxis.BaselineDirection;
        var baseline = Baselines.GetBaseline(fragment, direction, item.Parent, itemAxis.IsLastBaselineSpecified);
        return itemAxis.IsLastBaselineSpecified
            ? fragment.GetSize(direction).Block - baseline
            : baseline;
    }

    // The distance between the edge of the tracks and the item. The last argument is the direction
    // of the grid.
    public static LayoutUnit GetMargin(ItemInGrid item, ConstraintSpace space, GridAxis axis, ItemAxis itemAxis, CssWritingDirection direction)
    {
        var margins = BoxEdges.ComputeMargins(space, item.Item.Box.Style, itemAxis.BaselineDirection);
        var tracks = item.GetTracks(axis, direction);
        var sets = item.Item.GetAxis(tracks.Axis).Sets;
        var ownAxis = item.Item.GetAxis(axis);
        var trackMargin = ownAxis.IsInMajorBaselineGroup
            ? tracks.GetStartMargin(sets.Start)
            : tracks.GetEndMargin(sets.End);
        var itemMargin = ownAxis.IsLastBaselineSpecified
            ? margins.BlockEnd
            : margins.BlockStart;
        return trackMargin + itemMargin;
    }

    // Adds the baseline of a finished item to those of its tracks.
    public static void Add(GridItem item, ItemInGrid itemInGrid, ConstraintSpace space, GridAxis axis, BoxFragment fragment, TrackBaselines baselines, CssWritingDirection direction)
    {
        var itemAxis = item.GetAxis(axis);
        itemAxis.UpdateFallback(item.Box, Baselines.HasBaseline(fragment, itemAxis.BaselineDirection), item.IsParallel, axis);
        if (itemAxis.IsBaselineAligned)
        {
            var baseline = GetMargin(itemInGrid, space, axis, itemAxis, direction) + GetBaseline(fragment, item, itemAxis);
            baselines.Add(FindSet(itemAxis), itemAxis.IsInMajorBaselineGroup, baseline);
        }
    }

    // The place of an item in its area if it lines up with others
    public static LayoutUnit GetOffset(GridItem item, GridTrackData tracks, BoxFragment fragment, GridAxis axis, LayoutUnit areaSize, LayoutUnit itemSize)
    {
        var itemAxis = item.GetAxis(axis);
        var distance = GetTrackBaseline(itemAxis, tracks, axis) - GetBaseline(fragment, item, itemAxis);
        return itemAxis.IsInMajorBaselineGroup
            ? distance
            : areaSize - distance - itemSize;
    }

    private static int FindSet(ItemAxis itemAxis)
    {
        return itemAxis.IsInMajorBaselineGroup
            ? itemAxis.Sets.Start
            : itemAxis.Sets.Last;
    }
}
