// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Grids;

// Finds the sizes of the tracks in a grid and in all of its subgrids.
internal sealed partial class GridLayoutAlgorithm
{
    // Measures the smallest and the largest useful width of a subgrid with its own columns.
    public static MinMaxSizesResult MeasureSubgridColumns(GridSizingNode subgrid, ConstraintSpace space)
    {
        if (subgrid.MeasuredSizes is not { } sizes)
        {
            var algorithm = CreateForMeasurement(subgrid, space);
            sizes = new MinMaxSizes(
                algorithm.MeasureTracks(subgrid, GridAxis.Columns, SizingConstraint.MinContent),
                algorithm.MeasureTracks(subgrid, GridAxis.Columns, SizingConstraint.MaxContent));
            subgrid.SetMeasuredSizes(sizes, GridAxis.Columns);
        }

        return new MinMaxSizesResult(sizes);
    }

    // The height of a subgrid with its own rows
    public static LayoutUnit MeasureSubgridRows(GridSizingNode subgrid, ConstraintSpace space, SizingConstraint constraint)
    {
        if (subgrid.MeasuredSizes is not { } sizes)
        {
            sizes = new MinMaxSizes(CreateForMeasurement(subgrid, space).MeasureTracks(subgrid, GridAxis.Rows, constraint));
            subgrid.SetMeasuredSizes(sizes, GridAxis.Rows);
        }

        return sizes.Maximum;
    }

    private static GridLayoutAlgorithm CreateForMeasurement(GridSizingNode subgrid, ConstraintSpace space)
    {
        return new GridLayoutAlgorithm(subgrid.Box, space, BoxSizes.ComputeInitialGeometry(space, subgrid.Box, true));
    }

    // The items whose width depends on the height of their rows, with the height that the
    // measurement of the width used
    private static List<LayoutUnit> FindRowSizes(GridSizingNode node, GridTracks rows)
    {
        var sizes = new List<LayoutUnit>();
        foreach (var item in node.Items)
        {
            if (item.DependsOnBlockSize)
            {
                sizes.Add(rows.GetSize(item.GetAxis(GridAxis.Rows).Sets));
            }
        }

        return sizes;
    }

    private LayoutUnit MeasureTracks(GridSizingNode node, GridAxis axis, SizingConstraint constraint)
    {
        ComputeUsedSizes(node, axis, constraint);
        return axis.GetSum(_edges) + node.Tracks.FindSizingTracks(axis)!.GetTotalSize();
    }

    // Calls the action for each subgrid that is an item of this grid. The width of a subgrid with
    // its own columns can only be measured after the initialization of all sizes.
    private void ForEachSubgrid(GridSizingNode node, bool canMeasure, Action<GridLayoutAlgorithm, GridSizingNode, ItemInGrid> action)
    {
        var index = 0;
        foreach (var item in node.Items)
        {
            if (!item.IsSubgrid)
            {
                continue;
            }

            var subgrid = node.Subgrids[index];
            index++;
            var itemInGrid = new ItemInGrid(item, node.Tracks, Direction);
            var measuredSubgrid = canMeasure
                ? subgrid
                : null;
            action(CreateSubgridAlgorithm(itemInGrid, measuredSubgrid), subgrid, itemInGrid);
        }
    }

    private GridLayoutAlgorithm CreateSubgridAlgorithm(ItemInGrid item, GridSizingNode? subgrid)
    {
        var box = (LayoutBlock)item.Item.Box;
        var space = CreateLayoutSpace(item, null, out _);
        var border = BoxEdges.ComputeBorders(space, box);
        var padding = BoxEdges.ComputePadding(space, box.Style);
        var borderPadding = border + padding;
        var isMissing = false;
        var hasOwnColumns = !item.Item.GetAxis(item.Item.GetSubgridAxis(GridAxis.Columns)).IsSubgridded;
        var inlineSize = space.IsFixedInlineSize
            ? space.AvailableSize.Inline
            : BoxSizes.ComputeInlineSize(space, box, borderPadding, _ => Measure());
        if (isMissing)
        {
            return new GridLayoutAlgorithm(box, space, BoxSizes.ComputeInitialGeometry(space, box, true));
        }

        var blockSize = BoxSizes.ComputeInitialBlockSize(space, box, borderPadding, LayoutUnit.Indefinite, inlineSize);
        var scrollbarRoom = BoxSizes.FindScrollbarRoom(space, box, borderPadding, inlineSize);
        return new GridLayoutAlgorithm(box, space, new BoxGeometry(new LogicalSize(inlineSize, blockSize), border, padding, scrollbarRoom));

        MinMaxSizesResult Measure()
        {
            if (subgrid is not null && hasOwnColumns)
            {
                return MeasureSubgridColumns(subgrid, space);
            }

            // The content of the subgrid is not known yet.
            isMissing = true;
            return default;
        }
    }

    // Starts over with the sizes of the style, in one direction or in both.
    private void InitializeSizes(GridSizingNode node, ItemInGrid? subgrid, GridAxis? axis)
    {
        if (axis is not GridAxis.Rows)
        {
            InitializeAxis(node, subgrid, GridAxis.Columns);
        }

        if (axis is not GridAxis.Columns)
        {
            InitializeAxis(node, subgrid, GridAxis.Rows);
        }

        ForEachSubgrid(node, false, (algorithm, child, item) => algorithm.InitializeSizes(child, item, FindSubgridAxis(item, axis)));
    }

    private void InitializeAxis(GridSizingNode node, ItemInGrid? subgrid, GridAxis axis)
    {
        CreateSets(node, subgrid, axis);
        if (node.Tracks.FindSizingTracks(axis) is not { } tracks)
        {
            foreach (var item in node.Items)
            {
                item.GetAxis(axis).FindSets(node.Tracks.GetTracks(axis));
            }

            return;
        }

        foreach (var item in node.AllItems)
        {
            if (item.NeedsSets(axis))
            {
                item.GetAxis(axis).FindSets(tracks);
            }
        }

        if (!tracks.HasTraits(TrackTraits.Indefinite))
        {
            tracks.PlaceSets(_style, _availableSize, _edges);
        }
        else
        {
            node.Tree.HasSubgridWithIndefiniteTracks |= subgrid is not null;
            tracks.PlaceInitialSets(axis.GetStart(_edges));
        }

        if (node.Tracks.FindBaselines(axis) is not null)
        {
            node.Tracks.SetBaselines(axis, new TrackBaselines(tracks.SetCount));
        }
    }

    private void CreateSets(GridSizingNode node, ItemInGrid? subgrid, GridAxis axis)
    {
        if (node.Tracks.FindSizingTracks(axis) is { } tracks)
        {
            tracks.CreateSets(_style, _availableSize);
        }
        else
        {
            node.Tracks.SetTracks(CreateSubgridTracks(subgrid!.Value, axis));
        }
    }

    // The tracks of the grid around this subgrid
    private GridTracks CreateSubgridTracks(ItemInGrid subgrid, GridAxis axis)
    {
        var parentAxis = subgrid.Item.GetSubgridAxis(axis);
        var parentTracks = subgrid.Tracks.GetTracks(parentAxis);
        var itemAxis = subgrid.Item.GetAxis(parentAxis);
        return parentTracks.CreateSubgridTracks(
            itemAxis.FirstRange,
            itemAxis.LastRange,
            GridSizingTracks.ResolveGap(_style, _availableSize, axis, parentTracks.Gap),
            BoxEdges.ComputeOwnMargins(_space, Style),
            _edges,
            axis,
            itemAxis.IsReversed);
    }

    private void CompleteSizes(GridSizingNode root, GridAxis axis, SizingConstraint constraint)
    {
        var needsAnotherPass = false;
        CompleteSizes(root, axis, constraint, false, ref needsAnotherPass);
    }

    // Finds the sizes in one direction. The last argument is true afterward if the width of an item
    // depended on a height that changed.
    private void CompleteSizes(GridSizingNode root, GridAxis axis, SizingConstraint constraint, bool checksRows, ref bool needsAnotherPass)
    {
        root.UpdateMeasuredSizes(axis);
        if (root.Tree.HasBaselines)
        {
            UpdateBaselines(root, null, axis, constraint);
        }

        CompleteSizes(root, null, axis, constraint, checksRows, ref needsAnotherPass);
    }

    private void CompleteSizes(
        GridSizingNode node,
        ItemInGrid? subgrid,
        GridAxis axis,
        SizingConstraint constraint,
        bool checksRows,
        ref bool needsAnotherPass)
    {
        if (node.Tracks.GetTracks(axis).HasTraits(TrackTraits.Indefinite))
        {
            if (node.Tracks.FindSizingTracks(axis) is { } tracks)
            {
                ComputeUsedSizes(node, axis, constraint);
                var checksItems = checksRows && !needsAnotherPass && axis is GridAxis.Rows;
                var oldSizes = checksItems
                    ? FindRowSizes(node, tracks)
                    : [];
                tracks.PlaceSets(_style, _availableSize, _edges);
                if (checksItems)
                {
                    needsAnotherPass = !oldSizes.SequenceEqual(FindRowSizes(node, tracks));
                }
            }
            else
            {
                node.Tracks.SetTracks(CreateSubgridTracks(subgrid!.Value, axis));
            }
        }

        var result = needsAnotherPass;
        ForEachSubgrid(node, true, (algorithm, child, item) =>
            algorithm.CompleteSizes(child, item, item.Item.GetSubgridAxis(axis), constraint, checksRows, ref result));
        needsAnotherPass = result;
    }

    private void ComputeUsedSizes(GridSizingNode node, GridAxis axis, SizingConstraint constraint)
    {
        var tracks = node.Tracks.FindSizingTracks(axis)!;
        tracks.CreateSets(_style, _availableSize);
        AddMarginsOfSubgrids(node, tracks);
        TrackSizer.Run(
            _style,
            tracks,
            node.AllItems,
            _availableSize,
            _minimumSize,
            constraint,
            (kind, item) => new ItemMeasurer(this, node, item, axis, constraint).Measure(kind));
    }

    // Makes room for the margins, borders and paddings of the subgrids, because the tracks at their
    // edges can be empty.
    private static void AddMarginsOfSubgrids(GridSizingNode node, GridSizingTracks tracks)
    {
        foreach (var item in node.AllItems)
        {
            var itemAxis = item.GetAxis(tracks.Axis);
            if (!itemAxis.ConsidersSubgridItems || !itemAxis.HasTraits(TrackTraits.Intrinsic))
            {
                continue;
            }

            var subgridTracks = node.Tree.GetNode(item).Tracks.GetTracks(item.GetSubgridAxis(tracks.Axis));
            var startMargin = subgridTracks.GetStartMargin();
            var endMargin = subgridTracks.GetEndMargin();
            if (itemAxis.IsReversed)
            {
                (startMargin, endMargin) = (endMargin, startMargin);
            }

            var sets = itemAxis.Sets;
            if (sets.Start == sets.Last)
            {
                AddMargin(sets.Start, startMargin + endMargin);
            }
            else
            {
                AddMargin(sets.Start, startMargin);
                AddMargin(sets.Last, endMargin);
            }
        }

        void AddMargin(int index, LayoutUnit margin)
        {
            var set = tracks.Sets[index];
            if (set.Size.IsMinimumIntrinsic && set.BaseSize < margin)
            {
                set.SetBaseSize(margin);
            }
        }
    }

    private static GridAxis? FindSubgridAxis(ItemInGrid item, GridAxis? axis)
    {
        return axis is { } direction
            ? item.Item.GetSubgridAxis(direction)
            : null;
    }
}
