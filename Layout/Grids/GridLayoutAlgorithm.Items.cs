// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Layout.Absolute;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;

namespace Std.Html.Layout.Grids;

// Lays out the items in their areas.
internal sealed partial class GridLayoutAlgorithm
{
    // The space for the size of an item in one direction, while only the tracks in the other one are known. The last argument is the length
    // of the lines, if the item cannot find it alone.
    public ConstraintSpace CreateMeasureSpace(ItemInGrid itemInGrid, GridAxis axis, LayoutUnit? inlineSize = null)
    {
        var item = itemInGrid.Item;
        var size = LogicalSize.Indefinite;
        if (axis is GridAxis.Columns)
        {
            size.Block = item.GetAvailableSize(itemInGrid.GetTracks(GridAxis.Rows, Direction));
        }
        else
        {
            size.Inline = item.GetAvailableSize(itemInGrid.GetTracks(GridAxis.Columns, Direction));
        }

        var fixedSize = item.IsSubgrid
            ? size.Shrink(BoxEdges.ComputeMargins(item.Box.Style, size.Inline.ClampIndefiniteToZero(), Direction))
            : LogicalSize.Indefinite;
        if (inlineSize is { } knownSize)
        {
            if (item.Box.Style.Direction.IsParallelTo(Direction))
            {
                fixedSize.Inline = knownSize;
            }
            else
            {
                fixedSize.Block = knownSize;
            }
        }

        return CreateSpace(item, size, fixedSize, null, true);
    }

    // The space for the final layout of an item
    private ConstraintSpace CreateLayoutSpace(ItemInGrid itemInGrid, GridSubtree? subtree, out LogicalRect area)
    {
        var item = itemInGrid.Item;
        var columns = itemInGrid.GetTracks(GridAxis.Columns, Direction);
        var rows = itemInGrid.GetTracks(GridAxis.Rows, Direction);
        var size = new LogicalSize(item.GetAvailableSize(columns), item.GetAvailableSize(rows));
        var offset = new LogicalOffset(
            columns.GetSetOffset(item.GetAxis(columns.Axis).Sets.Start),
            rows.GetSetOffset(item.GetAxis(rows.Axis).Sets.Start));
        area = new LogicalRect(offset, size);
        var fixedSize = LogicalSize.Indefinite;
        if (item.IsSubgrid)
        {
            // A subgrid fills the tracks of the grid around it.
            var innerSize = size.Shrink(BoxEdges.ComputeMargins(item.Box.Style, size.Inline.ClampIndefiniteToZero(), Direction));
            if (item.GetAxis(GridAxis.Columns).IsSubgridded)
            {
                fixedSize.Inline = innerSize.Inline;
            }

            if (item.GetAxis(GridAxis.Rows).IsSubgridded)
            {
                fixedSize.Block = innerSize.Block;
            }
        }

        return CreateSpace(item, size, fixedSize, subtree, false);
    }

    // Where an item is in its area. In a subgrid, it can happen that an item does not find others to line up with.
    private static LayoutUnit GetAlignmentOffset(ItemAxis itemAxis, LayoutUnit areaSize, LayoutUnit itemSize, LayoutUnit marginStart, LayoutUnit marginEnd)
    {
        var freeSpace = areaSize - itemSize - marginStart - marginEnd;
        if (itemAxis.IsOverflowSafe)
        {
            freeSpace = freeSpace.ClampNegativeToZero();
        }

        return itemAxis.Alignment switch
        {
            ItemEdge.Start => marginStart,
            ItemEdge.Center => marginStart + (freeSpace / 2),
            ItemEdge.End => marginStart + freeSpace,
            ItemEdge.FirstBaseline or ItemEdge.LastBaseline => itemAxis.IsInMajorBaselineGroup
                ? marginStart
                : marginStart + freeSpace,
            _ => throw new ArgumentException("The alignment is not defined.", nameof(itemAxis)),
        };
    }

    private static StaticEdge FindStaticEdge(ItemEdge edge)
    {
        return edge switch
        {
            ItemEdge.Start or ItemEdge.FirstBaseline => StaticEdge.Start,
            ItemEdge.Center => StaticEdge.Center,
            ItemEdge.End or ItemEdge.LastBaseline => StaticEdge.End,
            _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "The edge is not defined."),
        };
    }

    private static LayoutUnit GetEdgeOffset(StaticEdge edge, LayoutUnit size)
    {
        return edge switch
        {
            StaticEdge.Start => LayoutUnit.Zero,
            StaticEdge.Center => size / 2,
            StaticEdge.End => size,
            _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "The edge is not defined."),
        };
    }

    // The first size contains the tracks of the item, or is indefinite. The second one is that of the item itself, as far as it is fixed.
    private ConstraintSpace CreateSpace(GridItem item, LogicalSize areaSize, LogicalSize fixedSize, GridSubtree? subtree, bool isMeasuring)
    {
        var builder = ConstraintSpaceBuilder.CreateForGridItem(Direction, item.Box.Style.Direction, isMeasuring || _space.IsMeasuring);
        var availableSize = areaSize;
        if (!fixedSize.Inline.IsIndefinite)
        {
            availableSize.Inline = fixedSize.Inline;
            builder.IsFixedInlineSize = true;
        }

        if (!fixedSize.Block.IsIndefinite)
        {
            availableSize.Block = fixedSize.Block;
            builder.IsFixedBlockSize = true;
        }

        builder.AvailableSize = availableSize;
        builder.PercentageSize = areaSize;
        builder.InlineAutoBehavior = item.GetAxis(GridAxis.Columns).AutoBehavior;
        builder.BlockAutoBehavior = item.GetAxis(GridAxis.Rows).AutoBehavior;
        var space = builder.Build();
        space.GridSubtree = subtree;
        return space;
    }

    private void PlaceItems(List<GridItem> items, GridSubtree subtree)
    {
        var baselines = new GridBaselines(Style, Direction);
        var subgridIndex = 0;
        foreach (var item in items)
        {
            GridSubtree? subgrid = null;
            if (item.IsSubgrid)
            {
                subgrid = subtree.Subgrids[subgridIndex];
                subgridIndex++;
            }

            var space = CreateLayoutSpace(new ItemInGrid(item, subtree.Tracks, Direction), subgrid, out var area);
            var margins = BoxEdges.ComputeMargins(space, item.Box.Style, Direction);
            var result = item.Box.Layout(space);
            var size = result.Fragment.GetSize(Direction);
            var offset = area.Offset + new LogicalOffset(
                GetOffset(GridAxis.Columns, area.Size.Inline, size.Inline, margins.InlineStart, margins.InlineEnd),
                GetOffset(GridAxis.Rows, area.Size.Block, size.Block, margins.BlockStart, margins.BlockEnd));
            _builder.AddResult(result, offset, area.Size);
            baselines.Add(item, result.Box, offset.Block);

            LayoutUnit GetOffset(GridAxis axis, LayoutUnit areaSize, LayoutUnit itemSize, LayoutUnit marginStart, LayoutUnit marginEnd)
            {
                var itemAxis = item.GetAxis(axis);
                return itemAxis.IsBaselineAligned && ItemBaselines.GetTrackBaseline(itemAxis, subtree.Tracks, axis) != LayoutUnit.Minimum
                    ? ItemBaselines.GetOffset(item, subtree.Tracks, result.Box, axis, areaSize, itemSize)
                    : GetAlignmentOffset(itemAxis, areaSize, itemSize, marginStart, marginEnd);
            }
        }

        if (_box.Traits is { HidesBaseline: true })
        {
            return;
        }

        baselines.AddRows(subtree.Tracks);
        _builder.FirstBaseline = baselines.First;
        _builder.LastBaseline = baselines.Last;
    }

    // The place of an absolute box whose style lacks an offset. If the box relates to the grid, this is in its area.
    private void AddAbsoluteBox(LayoutBox box, AbsoluteAreas areas)
    {
        var item = new GridItem(box, Style, Style);
        var border = _builder.Border;
        var area = OutOfFlowLayout.IsContainer(_box, box)
            ? areas.GetArea(box, new LogicalRect(border.StartOffset, _builder.Size.Shrink(border)))
            : new LogicalRect(_borderPadding.StartOffset, _builder.Size.Shrink(_borderPadding));
        var inlineEdge = FindStaticEdge(item.GetAxis(GridAxis.Columns).Alignment);
        var blockEdge = FindStaticEdge(item.GetAxis(GridAxis.Rows).Alignment);
        var offset = area.Offset + new LogicalOffset(GetEdgeOffset(inlineEdge, area.Size.Inline), GetEdgeOffset(blockEdge, area.Size.Block));
        _builder.OutOfFlowCandidates.Add(new OutOfFlowBox(box, new StaticPosition(offset, inlineEdge, blockEdge), _builder.Direction));
    }
}
