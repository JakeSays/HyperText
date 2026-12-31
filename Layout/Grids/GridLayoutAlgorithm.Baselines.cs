// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Sizing;

namespace HyperText.Layout.Grids;

// Collects the baselines of the items in a grid and in all of its subgrids.
internal sealed partial class GridLayoutAlgorithm
{
    // If the axis is null, this is about the final baselines.
    private void UpdateBaselines(GridSizingNode node, ItemInGrid? subgrid, GridAxis? axis, SizingConstraint constraint)
    {
        var phase = axis is null
            ? BaselinePhase.Final
            : BaselinePhase.TrackSizes;
        if (axis is not GridAxis.Rows)
        {
            UpdateBaselines(node, subgrid, GridAxis.Columns, constraint, phase);
        }

        if (axis is not GridAxis.Columns)
        {
            UpdateBaselines(node, subgrid, GridAxis.Rows, constraint, phase);
        }

        ForEachSubgrid(node, true, (algorithm, child, item) => algorithm.UpdateBaselines(child, item, FindSubgridAxis(item, axis), constraint));
    }

    private void UpdateBaselines(GridSizingNode node, ItemInGrid? subgrid, GridAxis axis, SizingConstraint constraint, BaselinePhase phase)
    {
        if (node.Tracks.FindSizingTracks(axis) is not null)
        {
            CollectBaselines(node, axis, phase);
            return;
        }

        // The items of a subgrid line up with those of the grid around it.
        var parent = subgrid!.Value;
        var parentAxis = parent.Item.GetSubgridAxis(axis);
        if (parent.Tracks.FindBaselines(parentAxis) is not { } parentBaselines)
        {
            return;
        }

        var parentTracks = parent.Tracks.GetTracks(parentAxis);
        var itemAxis = parent.Item.GetAxis(parentAxis);
        var baselines = parentTracks.CreateSubgridBaselines(
            parentBaselines,
            itemAxis.FirstRange,
            itemAxis.LastRange,
            GridSizingTracks.ResolveGap(_style, _availableSize, axis, parentTracks.Gap),
            BoxEdges.ComputeOwnMargins(_space, Style),
            _edges,
            axis,
            itemAxis.IsReversed);
        node.Tracks.SetBaselines(axis, baselines);
    }

    // The baseline of a subgrid depends on its items, and one of them can be another subgrid. So
    // the innermost subgrids come first.
    private void AddMissingBaselines(GridSizingNode node)
    {
        ForEachSubgrid(node, true, static (algorithm, child, _) => algorithm.AddMissingBaselines(child));
        if (node.Tracks.FindSizingTracks(GridAxis.Columns) is not null)
        {
            CollectBaselines(node, GridAxis.Columns, BaselinePhase.MissingSubgrids);
        }

        if (node.Tracks.FindSizingTracks(GridAxis.Rows) is not null)
        {
            CollectBaselines(node, GridAxis.Rows, BaselinePhase.MissingSubgrids);
        }
    }

    private void CollectBaselines(GridSizingNode node, GridAxis axis, BaselinePhase phase)
    {
        if (node.Tracks.FindBaselines(axis) is not { } baselines)
        {
            return;
        }

        if (phase is not BaselinePhase.MissingSubgrids)
        {
            baselines = new TrackBaselines(node.Tracks.GetTracks(axis).SetCount);
            node.Tracks.SetBaselines(axis, baselines);
        }

        foreach (var item in node.AllItems)
        {
            var isMissing = item.IsSubgrid || phase is not BaselinePhase.MissingSubgrids;
            if (isMissing && item.GetAxis(axis) is { IsBaselineSpecified: true, IsConsideredForSizing: true })
            {
                AddBaseline(node, item, axis, phase, baselines);
            }
        }
    }

    private void AddBaseline(GridSizingNode node, GridItem item, GridAxis axis, BaselinePhase phase, TrackBaselines baselines)
    {
        GridSubtree? subtree = null;
        if (item.IsSubgrid)
        {
            subtree = node.Tree.GetNode(item).CreateSubtree();
            if (subtree.HasIndefiniteSet)
            {
                // The subgrid cannot find its baseline before all sizes in it are known.
                node.Tree.HasMissingBaseline = true;
                return;
            }
        }

        var itemInGrid = item.IsInSubgrid
            ? node.Tree.GetSubgridItem(item)
            : new ItemInGrid(item, node.Tracks, Direction);
        var space = phase is BaselinePhase.TrackSizes
            ? CreateMeasureSpace(itemInGrid, axis)
            : CreateLayoutSpace(itemInGrid, subtree, out _);
        if (BoxSizes.ComputeInitialGeometry(space, item.Box).BorderBoxSize.Inline.IsIndefinite)
        {
            return;
        }

        ItemBaselines.Add(item, itemInGrid, space, axis, item.Box.Layout(space).Box, baselines, Direction);
    }
}
