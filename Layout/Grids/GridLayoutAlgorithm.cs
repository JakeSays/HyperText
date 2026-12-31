// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// Lays out a grid: items in rows and columns, whose sizes depend on each other. See
// https://drafts.csswg.org/css-grid-2/.
internal sealed partial class GridLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly GridStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;

    // The border and the padding together with the room for scroll bars
    private readonly BoxStrut _edges;

    // Whether only the tracks of the style count, and not the items in them.
    private readonly bool _ignoresItems;

    // The room for the tracks. The height is not known before the first layout if it depends on the
    // content.
    private LogicalSize _availableSize;
    private LogicalSize _minimumSize;
    private LogicalSize _maximumSize;

    // The values of "break-before" and "break-after" between the rows, or null if the grid is not
    // on paper
    private CssValueKeyword[]? _breakValues;

    public CssWritingDirection Direction => _space.Direction;

    private ComputedStyle Style => _style.Style;

    public GridLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, bool ignoresItems = false)
    {
        _box = box;
        _ignoresItems = ignoresItems;
        _style = box.GridStyle;
        _space = space;
        _builder = new BoxFragmentBuilder(box, space, geometry);
        _borderPadding = geometry.BorderPadding;
        _edges = geometry.Edges;
        _availableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _minimumSize = _availableSize;
        _maximumSize = _availableSize;
        if (_availableSize.Inline.IsIndefinite)
        {
            // This is a measurement, and a limit such as "min-content" would depend on its own
            // result.
            var unknownSizes = new MinMaxSizesResult(new MinMaxSizes(LayoutUnit.Indefinite));
            var limits = BoxSizes.ComputeMinMaxInlineSizes(space, box, _borderPadding, null, _ => unknownSizes);
            _minimumSize.Inline = RemoveEdges(limits.Minimum, _edges.InlineSum);
            _maximumSize.Inline = RemoveEdges(limits.Maximum, _edges.InlineSum);
        }

        if (_availableSize.Block.IsIndefinite)
        {
            var limits = BoxSizes.ComputeInitialMinMaxBlockSizes(space, box, _borderPadding);
            _minimumSize.Block = RemoveEdges(limits.Minimum, _edges.BlockSum);
            _maximumSize.Block = RemoveEdges(limits.Maximum, _edges.BlockSum);
        }
    }

    public static LayoutResult Layout(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        var algorithm = new GridLayoutAlgorithm(box, space, geometry);
        if (!BoxBreaks.IsInvolved(space, input.Token))
        {
            return algorithm.Layout();
        }

        var previous = input.Token is { IsBreakInside: true, Data: GridContinuation continuation }
            ? continuation
            : algorithm.Prepare();
        return new GridPartLayout(algorithm, new BoxFragmentBuilder(box, space, geometry, input), previous).Layout();
    }

    // Finds the place of all items as if pages did not exist.
    private GridContinuation Prepare()
    {
        var absoluteBoxes = new List<LayoutBox>();
        var subtree = ComputeGeometry(absoluteBoxes, out var items, out var intrinsicSize);
        _box.ReadingItems = FindReadingItems(items);
        StartBreakValues(subtree);
        var offsets = new LogicalOffset[items.Count];
        var parts = new GridPartItem[items.Count];
        PlaceItems(items, subtree, (index, result, offset, areaSize) =>
        {
            offsets[index] = offset;
            parts[index] = new GridPartItem(areaSize, result.HasPercentageDescendant);
        });
        var gaps = Style.HasGapRule || !subtree.Tracks.GetTracks(GridAxis.Rows).Gap.IsZero
            ? new GridGaps(subtree)
            : null;
        return new GridContinuation(items, [.. parts], [.. _breakValues!], gaps, new GridPageState(offsets, subtree, intrinsicSize, absoluteBoxes));
    }

    // The result is null if the document does not define an order for the reader.
    private List<LayoutBox>? FindReadingItems(List<GridItem> items)
    {
        return Style.Rare.ReadingFlow switch
        {
            CssValueKeyword.GridOrder => [.. items.Select(static item => item.Box)],
            CssValueKeyword.GridRows => [.. items.OrderBy(static item => item.Area.Rows.Start).ThenBy(static item => item.Area.Columns.Start).Select(static item => item.Box)],
            CssValueKeyword.GridColumns =>
            [
                .. items.OrderBy(static item => item.Area.Columns.Start).ThenBy(static item => item.Area.Rows.Start).Select(static item => item.Box),
            ],
            _ => null,
        };
    }

    private void StartBreakValues(GridSubtree subtree)
    {
        _breakValues = new CssValueKeyword[subtree.Tracks.GetTracks(GridAxis.Rows).SetCount + 1];
        Array.Fill(_breakValues, CssValueKeyword.Auto);
    }

    private LayoutResult Layout()
    {
        var absoluteBoxes = new List<LayoutBox>();
        var subtree = ComputeGeometry(absoluteBoxes, out var items, out var intrinsicSize);
        _box.ReadingItems = FindReadingItems(items);
        if (_space.IsFragmentationDisabled)
        {
            StartBreakValues(subtree);
        }

        var baselines = PlaceItems(items, subtree, (_, result, offset, areaSize) => _builder.AddResult(result, offset, areaSize));
        if (_breakValues is not null)
        {
            _builder.Breaks!.ReplaceBreakValues(_breakValues[0], _breakValues[^1]);
        }

        if (_box.Traits is not { HidesBaseline: true })
        {
            baselines.AddRows(subtree.Tracks);
            _builder.FirstBaseline = baselines.First;
            _builder.LastBaseline = baselines.Last;
        }

        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);

        // The content does not change if the height of the grid becomes known, because the layout
        // already used the final height.
        _builder.MayHaveDescendantAboveStart = false;
        _builder.HasPercentageDescendant = false;
        _builder.HasStretchedDescendant = false;
        _builder.IntrinsicBlockSize = intrinsicSize;
        _builder.Size = new LogicalSize(_builder.InitialSize.Inline, blockSize);
        _builder.AbsoluteAreas = new AbsoluteAreas(subtree);
        if (Style.HasGapRule)
        {
            _builder.Gaps = new GridGaps(subtree);
        }

        foreach (var box in absoluteBoxes)
        {
            _builder.AddAbsoluteBox(box, FindStaticPosition(box, _builder.AbsoluteAreas, blockSize));
        }

        if (subtree.Placement.Lines.FindSubgridSize(GridAxis.Rows) is not null)
        {
            // The rows can be too low for the border and the padding of a subgrid.
            _builder.Size = new LogicalSize(_builder.InitialSize.Inline, intrinsicSize);
        }

        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        var defaultSize = _box.FindStyledContentInlineSize();
        if (defaultSize.IsIndefinite)
        {
            defaultSize = _box.FindDefaultContentInlineSize();
        }

        if (!defaultSize.IsIndefinite)
        {
            return new MinMaxSizesResult(new MinMaxSizes(defaultSize + _edges.InlineSum));
        }

        if (_space.GridSubtree is { } subtree)
        {
            var size = subtree.Tracks.GetTracks(GridAxis.Columns).GetSize();
            return new MinMaxSizesResult(new MinMaxSizes(size + _edges.InlineSum));
        }

        // Aspect ratios can lead to a smallest size that is larger than the largest one.
        var root = CreateSizingTree(null);
        var dependsOnBlockConstraints = false;
        var sizes = new MinMaxSizes(LayoutUnit.Zero, ComputeColumnSize(SizingConstraint.MaxContent));
        sizes.Encompass(ComputeColumnSize(SizingConstraint.MinContent));
        sizes.Add(_edges.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);

        LayoutUnit ComputeColumnSize(SizingConstraint constraint)
        {
            InitializeSizes(root, null, null);
            var needsAnotherPass = false;
            CompleteSizes(root, GridAxis.Columns, constraint, true, ref needsAnotherPass);
            var dependsOnSubgridRows = root.Tree is { HasSubgridWithIndefiniteTracks: true, HasBlockSizeDependentItem: true };
            if (needsAnotherPass || root.Tree.HasBlockSizeDependentItem)
            {
                dependsOnBlockConstraints = true;
                CompleteSizes(root, GridAxis.Rows, constraint, true, ref needsAnotherPass);
                if (needsAnotherPass || dependsOnSubgridRows)
                {
                    InitializeSizes(root, null, GridAxis.Columns);
                    CompleteSizes(root, GridAxis.Columns, constraint);
                }
            }

            return root.Tracks.GetTracks(GridAxis.Columns).GetSize();
        }
    }

    private static LayoutUnit RemoveEdges(LayoutUnit size, LayoutUnit edges)
    {
        return size == LayoutUnit.Maximum
            ? size
            : (size - edges).ClampNegativeToZero();
    }

    // Finds the sizes of all tracks. A subgrid already has them.
    private GridSubtree ComputeGeometry(List<LayoutBox> absoluteBoxes, out List<GridItem> items, out LayoutUnit intrinsicSize)
    {
        if (_space.GridSubtree is { } subtree)
        {
            items = CreateItems(FindChildren(absoluteBoxes), subtree.Placement);
            foreach (var item in items)
            {
                item.GetAxis(GridAxis.Columns).FindSets(subtree.Tracks.GetTracks(GridAxis.Columns));
                item.GetAxis(GridAxis.Rows).FindSets(subtree.Tracks.GetTracks(GridAxis.Rows));
            }

            intrinsicSize = ComputeIntrinsicBlockSize(items, subtree.Tracks);
            return subtree;
        }

        LayoutUnit? containedSize = null;
        if (_availableSize.Block.IsIndefinite && _box.Containment.HasFlag(Containment.BlockSize))
        {
            // The items do not count for the height, so this is already known.
            containedSize = MeasureWithoutItems();
            var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, containedSize.Value, _builder.InitialSize.Inline);
            _availableSize.Block = (blockSize - _edges.BlockSum).ClampNegativeToZero();
            _minimumSize.Block = _availableSize.Block;
            _maximumSize.Block = _availableSize.Block;
        }

        var root = CreateSizingTree(absoluteBoxes);
        var tree = root.Tree;
        items = root.Items;
        InitializeSizes(root, null, null);
        var needsAnotherPass = false;
        CompleteSizes(root, GridAxis.Columns, SizingConstraint.Layout, true, ref needsAnotherPass);
        CompleteSizes(root, GridAxis.Rows, SizingConstraint.Layout, true, ref needsAnotherPass);
        intrinsicSize = containedSize ?? ComputeIntrinsicBlockSize(items, root.Tracks);
        var dependsOnContent = Style.LogicalAspectRatio is not null && !Style.IsScrollableBlock && Style.LogicalMinHeight.HasAuto;
        if (_availableSize.Block.IsIndefinite || dependsOnContent)
        {
            var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);
            _availableSize.Block = (blockSize - _edges.BlockSum).ClampNegativeToZero();
            _minimumSize.Block = _availableSize.Block;
            var rows = root.Tracks.FindSizingTracks(GridAxis.Rows)!;
            needsAnotherPass |= DependsOnBlockSize(rows);
            if (!needsAnotherPass && !_style.GetContentAlignment(GridAxis.Rows).IsNormal)
            {
                // The free space for the alignment is only known now.
                rows.PlaceSets(_style, _availableSize, _edges);
            }
        }

        if (needsAnotherPass)
        {
            InitializeSizes(root, null, GridAxis.Columns);
            CompleteSizes(root, GridAxis.Columns, SizingConstraint.Layout);
            InitializeSizes(root, null, GridAxis.Rows);
            CompleteSizes(root, GridAxis.Rows, SizingConstraint.Layout);
        }
        else if (tree is { HasSubgridWithIndefiniteTracks: true, HasBlockSizeDependentItem: true })
        {
            // The first pass found the columns before the heights of the rows in the subgrids were
            // known.
            InitializeSizes(root, null, GridAxis.Columns);
            CompleteSizes(root, GridAxis.Columns, SizingConstraint.Layout);
        }

        if (tree.HasMissingBaseline)
        {
            AddMissingBaselines(root);
        }

        if (tree.HasBaselines)
        {
            UpdateBaselines(root, null, null, SizingConstraint.Layout);
        }

        return root.CreateSubtree();
    }

    // The height of the grid with border and padding if all its rows are empty.
    private LayoutUnit MeasureWithoutItems()
    {
        var size = _box.FindStyledContentBlockSize();
        if (!size.IsIndefinite)
        {
            return size + _edges.BlockSum;
        }

        var geometry = BoxSizes.ComputeInitialGeometry(_space, _box);
        var algorithm = new GridLayoutAlgorithm(_box, _space, geometry, true);
        var root = algorithm.CreateSizingTree(null);
        algorithm.InitializeSizes(root, null, null);
        algorithm.CompleteSizes(root, GridAxis.Columns, SizingConstraint.Layout);
        algorithm.CompleteSizes(root, GridAxis.Rows, SizingConstraint.Layout);
        return root.Tracks.GetTracks(GridAxis.Rows).GetSize() + _edges.BlockSum;
    }

    // Whether the rows can get other sizes now that the height of the grid is known.
    private bool DependsOnBlockSize(GridSizingTracks rows)
    {
        if (_style.GetGap(GridAxis.Rows).HasPercentage || rows.HasTraits(TrackTraits.DependsOnAvailableSize))
        {
            return true;
        }

        // Inside of a flexbox, a height that is already known can count as unknown for the content.
        return _space.IsInitialBlockSizeIndefinite
            && !BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, LayoutUnit.Indefinite, _builder.InitialSize.Inline).IsIndefinite;
    }

    private LayoutUnit ComputeIntrinsicBlockSize(List<GridItem> items, GridTrackData tracks)
    {
        var size = tracks.GetTracks(GridAxis.Rows).GetSize() + _edges.BlockSum;
        if (items.Count == 0 && _box.HasLineIfEmpty)
        {
            size = LayoutUnit.Max(size, _edges.BlockSum + _box.FindLineHeight());
        }

        return BoxSizes.AdjustIntrinsicBlockSize(_space, _box, _edges, size);
    }
}
