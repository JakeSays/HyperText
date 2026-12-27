// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Css.Properties;
using Std.Html.Layout.Absolute;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Gaps;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Grids;

// Lays out a grid: items in rows and columns, whose sizes depend on each other. See https://drafts.csswg.org/css-grid-2/.
internal sealed partial class GridLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly GridStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;
    private readonly LogicalSize _maximumSize;

    // The room for the tracks. The height is not known before the first layout if it depends on the content.
    private LogicalSize _availableSize;
    private LogicalSize _minimumSize;

    public CssWritingDirection Direction => _space.Direction;

    private ComputedStyle Style => _style.Style;

    public GridLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry)
    {
        _box = box;
        _style = box.GridStyle;
        _space = space;
        _builder = new BoxFragmentBuilder(box, space, geometry);
        _borderPadding = geometry.BorderPadding;
        _availableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry.BorderBoxSize, _borderPadding);
        _minimumSize = _availableSize;
        _maximumSize = _availableSize;
        if (_availableSize.Inline.IsIndefinite)
        {
            // This is a measurement, and a limit such as "min-content" would depend on its own result.
            var unknownSizes = new MinMaxSizesResult(new MinMaxSizes(LayoutUnit.Indefinite));
            var limits = BoxSizes.ComputeMinMaxInlineSizes(space, box, _borderPadding, null, _ => unknownSizes);
            _minimumSize.Inline = RemoveBorderPadding(limits.Minimum, _borderPadding.InlineSum);
            _maximumSize.Inline = RemoveBorderPadding(limits.Maximum, _borderPadding.InlineSum);
        }

        if (_availableSize.Block.IsIndefinite)
        {
            var limits = BoxSizes.ComputeInitialMinMaxBlockSizes(space, box, _borderPadding);
            _minimumSize.Block = RemoveBorderPadding(limits.Minimum, _borderPadding.BlockSum);
            _maximumSize.Block = RemoveBorderPadding(limits.Maximum, _borderPadding.BlockSum);
        }
    }

    public LayoutResult Layout()
    {
        var absoluteBoxes = new List<LayoutBox>();
        var subtree = ComputeGeometry(absoluteBoxes, out var items, out var intrinsicSize);
        PlaceItems(items, subtree);
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);

        // The content does not change if the height of the grid becomes known, because the layout already used the final height.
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
            AddAbsoluteBox(box, _builder.AbsoluteAreas);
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
        var defaultSize = _box.FindDefaultContentInlineSize();
        if (!defaultSize.IsIndefinite)
        {
            return new MinMaxSizesResult(new MinMaxSizes(defaultSize + _borderPadding.InlineSum));
        }

        if (_space.GridSubtree is { } subtree)
        {
            var size = subtree.Tracks.GetTracks(GridAxis.Columns).GetSize();
            return new MinMaxSizesResult(new MinMaxSizes(size + _borderPadding.InlineSum));
        }

        // Aspect ratios can lead to a smallest size that is larger than the largest one.
        var root = CreateSizingTree(null);
        var dependsOnBlockConstraints = false;
        var sizes = new MinMaxSizes(LayoutUnit.Zero, ComputeColumnSize(SizingConstraint.MaxContent));
        sizes.Encompass(ComputeColumnSize(SizingConstraint.MinContent));
        sizes.Add(_borderPadding.InlineSum);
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

    private static LayoutUnit RemoveBorderPadding(LayoutUnit size, LayoutUnit borderPadding)
    {
        return size == LayoutUnit.Maximum
            ? size
            : (size - borderPadding).ClampNegativeToZero();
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

        var root = CreateSizingTree(absoluteBoxes);
        var tree = root.Tree;
        items = root.Items;
        InitializeSizes(root, null, null);
        var needsAnotherPass = false;
        CompleteSizes(root, GridAxis.Columns, SizingConstraint.Layout, true, ref needsAnotherPass);
        CompleteSizes(root, GridAxis.Rows, SizingConstraint.Layout, true, ref needsAnotherPass);
        intrinsicSize = ComputeIntrinsicBlockSize(items, root.Tracks);
        var dependsOnContent = Style.LogicalAspectRatio is not null && !Style.IsScrollableBlock && Style.LogicalMinHeight.HasAuto;
        if (_availableSize.Block.IsIndefinite || dependsOnContent)
        {
            var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);
            _availableSize.Block = (blockSize - _borderPadding.BlockSum).ClampNegativeToZero();
            _minimumSize.Block = _availableSize.Block;
            var rows = root.Tracks.FindSizingTracks(GridAxis.Rows)!;
            needsAnotherPass |= DependsOnBlockSize(rows);
            if (!needsAnotherPass && !_style.GetContentAlignment(GridAxis.Rows).IsNormal)
            {
                // The free space for the alignment is only known now.
                rows.PlaceSets(_style, _availableSize, _borderPadding);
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
            // The first pass found the columns before the heights of the rows in the subgrids were known.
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
        var size = tracks.GetTracks(GridAxis.Rows).GetSize() + _borderPadding.BlockSum;
        if (items.Count == 0 && _box.HasLineIfEmpty)
        {
            size = LayoutUnit.Max(size, _borderPadding.BlockSum + _box.FindLineHeight());
        }

        return BoxSizes.AdjustIntrinsicBlockSize(_space, _box, _borderPadding, size);
    }
}
