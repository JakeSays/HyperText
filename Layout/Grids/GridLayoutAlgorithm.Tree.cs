// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Grids;

// Finds the places of the items in a grid and in all of its subgrids.
internal sealed partial class GridLayoutAlgorithm
{
    // The children in the order of the property "order". The absolute ones are not a part of the
    // layout.
    private List<LayoutBox> FindChildren(List<LayoutBox>? absoluteBoxes)
    {
        var children = new List<LayoutBox>();
        if (_ignoresItems)
        {
            return children;
        }

        var needsOrder = false;
        foreach (var node in _box.Children)
        {
            if (node is not LayoutBox box)
            {
                continue;
            }

            if (box.IsAbsolute)
            {
                absoluteBoxes?.Add(box);
                continue;
            }

            children.Add(box);
            needsOrder |= box.Style.Flex.Order != 0;
        }

        return needsOrder
            ? [.. children.OrderBy(static box => box.Style.Flex.Order)]
            : children;
    }

    // The items of this grid. Those of a subgrid do not change the size of the tracks that the
    // subgrid inherits.
    private List<GridItem> CreateItems(List<LayoutBox> children, GridPlacement placement)
    {
        var sizesColumns = placement.Lines.FindSubgridSize(GridAxis.Columns) is null;
        var sizesRows = placement.Lines.FindSubgridSize(GridAxis.Rows) is null;
        var items = new List<GridItem>(children.Count);
        for (var i = 0; i < children.Count; i++)
        {
            items.Add(new GridItem(children[i], Style, Style, sizesColumns, sizesRows)
            {
                Area = placement.Areas[i],
            });
        }

        return items;
    }

    private GridSizingNode CreateSizingTree(List<LayoutBox>? absoluteBoxes)
    {
        return CreateSizingNode(new GridSizingTree(), absoluteBoxes, null, null);
    }

    // The last two arguments describe the grid around a subgrid.
    private GridSizingNode CreateSizingNode(GridSizingTree tree, List<LayoutBox>? absoluteBoxes, ItemInGrid? subgrid, ParentGrid? parent)
    {
        var children = FindChildren(absoluteBoxes);
        var placement = FindPlacement(children, parent);
        var node = new GridSizingNode(tree, _box, placement, CreateItems(children, placement));
        tree.Add(node);
        if (subgrid is not null)
        {
            tree.AddSubgridItems(node);
        }

        CreateTracks(node);
        if (!node.Items.Exists(static item => item.IsSubgrid))
        {
            return node;
        }

        // The number of lines with a name in a subgrid depends on its tracks here, so they have to
        // exist before the items in it.
        CreateSets(node, subgrid, GridAxis.Columns);
        CreateSets(node, subgrid, GridAxis.Rows);
        node.Tracks.FindSizingTracks(GridAxis.Columns)?.PlaceDefiniteSets();
        node.Tracks.FindSizingTracks(GridAxis.Rows)?.PlaceDefiniteSets();
        foreach (var item in node.Items)
        {
            if (!item.IsSubgrid)
            {
                continue;
            }

            item.GetAxis(GridAxis.Columns).FindSets(node.Tracks.GetTracks(GridAxis.Columns));
            item.GetAxis(GridAxis.Rows).FindSets(node.Tracks.GetTracks(GridAxis.Rows));
            var itemInGrid = new ItemInGrid(item, node.Tracks, Direction);
            var parentGrid = new ParentGrid(
                placement.Lines,
                item.GetSubgridArea(),
                item.IsParallel,
                item.GetAxis(item.GetSubgridAxis(GridAxis.Columns)).IsReversed,
                item.GetAxis(item.GetSubgridAxis(GridAxis.Rows)).IsReversed);
            var algorithm = CreateSubgridAlgorithm(itemInGrid, null);
            node.Subgrids.Add(algorithm.CreateSizingNode(tree, null, itemInGrid, parentGrid));
        }

        AddItemsOfSubgrids(node);

        // These items can divide the tracks at other lines.
        CreateTracks(node);
        return node;
    }

    // Adds the items of all subgrids that can change the size of the tracks here. The list grows
    // while the loop is running, because a subgrid can contain another one.
    private void AddItemsOfSubgrids(GridSizingNode node)
    {
        for (var i = 0; i < node.AllItems.Count; i++)
        {
            var item = node.AllItems[i];
            var sizesColumns = item.GetAxis(GridAxis.Columns).ConsidersSubgridItems;
            var sizesRows = item.GetAxis(GridAxis.Rows).ConsidersSubgridItems;
            if (!sizesColumns && !sizesRows)
            {
                continue;
            }

            foreach (var child in node.Tree.GetNode(item).Items)
            {
                node.AllItems.Add(new GridItem(child.Box, item.Box.Style, Style, sizesColumns, sizesRows, true)
                {
                    Area = item.ConvertSubgridArea(child.Area),
                });
            }
        }
    }

    // Divides the tracks at the edges of all items. A subgrid inherits the tracks of the grid
    // around it.
    private void CreateTracks(GridSizingNode node)
    {
        if (node.Placement.Lines.FindSubgridSize(GridAxis.Columns) is null)
        {
            CreateTracks(node, GridAxis.Columns);
        }

        if (node.Placement.Lines.FindSubgridSize(GridAxis.Rows) is null)
        {
            CreateTracks(node, GridAxis.Rows);
        }
    }

    private void CreateTracks(GridSizingNode node, GridAxis axis)
    {
        var builder = new TrackRangeBuilder(_style, axis, node.Placement.Lines.GetRepetitions(axis), node.Placement.GetOffset(axis));
        var hasBaselines = false;
        foreach (var item in node.AllItems)
        {
            var itemAxis = item.GetAxis(axis);
            hasBaselines |= itemAxis is { IsConsideredForSizing: true, IsBaselineSpecified: true };
            if (item.NeedsSets(axis))
            {
                builder.Add(itemAxis.Span);
            }
        }

        node.Tracks.SetTracks(new GridSizingTracks(axis, builder.Build()));
        if (hasBaselines)
        {
            node.Tracks.SetBaselines(axis, new TrackBaselines(0));
            node.Tree.HasBaselines = true;
        }
    }

    private GridPlacement FindPlacement(List<LayoutBox> children, ParentGrid? parent)
    {
        var columnRepetitions = FindRepetitions(GridAxis.Columns, parent?.FindSpan(GridAxis.Columns)?.Size);
        var rowRepetitions = FindRepetitions(GridAxis.Rows, parent?.FindSpan(GridAxis.Rows)?.Size);
        var canKeep = parent is null && !_ignoresItems;
        if (canKeep
            && _box.GridPlacement is { } last
            && last.Lines.ColumnRepetitions == columnRepetitions
            && last.Lines.RowRepetitions == rowRepetitions)
        {
            return last;
        }

        var lines = new GridLineResolver(_style, columnRepetitions, rowRepetitions, parent);
        var placement = ItemPlacer.Place(_style, lines, children, _box.Tree.CancellationToken);
        if (canKeep)
        {
            _box.GridPlacement = placement;
        }

        return placement;
    }

    // How often the tracks of "repeat(auto-fill, …)" fit into the grid. The last argument is the
    // number of tracks that a subgrid inherits.
    private int FindRepetitions(GridAxis axis, int? subgridSize)
    {
        var tracks = _style.GetTracks(axis);
        if (tracks.AutomaticRepeater is not { } repeater)
        {
            return 0;
        }

        if (!tracks.IsSubgrid)
        {
            return CountRepetitions(tracks, axis);
        }

        // In a subgrid, the names of the lines repeat until each line has one.
        return subgridSize is { } size && tracks.FixedLineCount <= size && repeater.TrackCount <= size
            ? (size - tracks.FixedLineCount + 1) / repeater.TrackCount
            : 0;
    }

    private int CountRepetitions(TrackList tracks, GridAxis axis)
    {
        var gap = GridSizingTracks.ResolveGap(_style, _availableSize, axis);
        var availableSize = axis.GetSize(_availableSize);
        var maximumSize = availableSize;
        if (availableSize.IsIndefinite)
        {
            availableSize = axis.GetSize(_minimumSize);
            maximumSize = axis.GetSize(_maximumSize);
        }

        var repeatedSize = LayoutUnit.Zero;
        var otherSize = LayoutUnit.Zero;
        foreach (var repeater in tracks.Repeaters)
        {
            var size = LayoutUnit.Zero;
            foreach (var track in repeater.Sizes)
            {
                var trackSize = FindFixedSize(track, availableSize);
                if (repeater.IsAutomatic)
                {
                    trackSize = LayoutUnit.Max(trackSize, LayoutUnit.FromPixels(1));
                }

                size += gap + trackSize;
            }

            if (repeater.IsAutomatic)
            {
                repeatedSize = size;
            }
            else
            {
                otherSize += size * repeater.GetCount(0);
            }
        }

        // The last track does not have a gap after it.
        otherSize -= gap;
        var count = maximumSize == LayoutUnit.Maximum
            ? ((availableSize - otherSize) / repeatedSize).ToCeiling()
            : ((maximumSize - otherSize) / repeatedSize).ToFloor();
        return int.Max(count, 1);
    }

    private static LayoutUnit FindFixedSize(TrackSize size, LayoutUnit availableSize)
    {
        var minimum = size.IsMinimumFixed
            ? size.Minimum.ToLayoutUnit(availableSize)
            : LayoutUnit.Zero;
        return size.IsMaximumFixed
            ? LayoutUnit.Max(size.Maximum.ToLayoutUnit(availableSize), minimum)
            : minimum;
    }
}
