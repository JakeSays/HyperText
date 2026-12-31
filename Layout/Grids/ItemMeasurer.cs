// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// Finds out how much room an item needs in its columns or in its rows.
internal sealed class ItemMeasurer
{
    private readonly GridLayoutAlgorithm _algorithm;
    private readonly GridSizingNode _node;
    private readonly GridItem _item;
    private readonly GridAxis _axis;
    private readonly ItemAxis _itemAxis;
    private readonly ItemInGrid _itemInGrid;
    private readonly SizingConstraint _constraint;
    private readonly ComputedStyle _style;
    private readonly ConstraintSpace _space;

    // Whether the size is the width of the item, and not the height.
    private readonly bool _isInlineSize;

    // How far the item moves because its baseline lines up with that of another one
    private LayoutUnit _baselineShift;

    public ItemMeasurer(GridLayoutAlgorithm algorithm, GridSizingNode node, GridItem item, GridAxis axis, SizingConstraint constraint)
    {
        _algorithm = algorithm;
        _node = node;
        _item = item;
        _axis = axis;
        _itemAxis = item.GetAxis(axis);
        _constraint = constraint;
        _style = item.Box.Style;
        _isInlineSize = axis is GridAxis.Columns == item.IsParallel;
        _itemInGrid = item.IsInSubgrid
            ? node.Tree.GetSubgridItem(item)
            : new ItemInGrid(item, node.Tracks, algorithm.Direction);
        _space = algorithm.CreateMeasureSpace(_itemInGrid, axis);
    }

    // The size with all margins
    public LayoutUnit Measure(ContributionKind kind)
    {
        var tracks = _itemInGrid.GetTracks(_axis, _algorithm.Direction);
        var sets = _itemInGrid.Item.GetAxis(tracks.Axis).Sets;
        var margins = _axis.GetSum(BoxEdges.ComputeMargins(_space, _style, _algorithm.Direction))
            + tracks.GetStartMargin(sets.Start)
            + tracks.GetEndMargin(sets.End);
        var size = kind switch
        {
            ContributionKind.ContentMinimum or ContributionKind.IntrinsicMaximum => MeasureMinimum(),
            ContributionKind.IntrinsicMinimum => MeasureIntrinsicMinimum(tracks.GetSize(sets), margins),
            ContributionKind.MaxContentMinimum or ContributionKind.MaxContentMaximum => MeasureMaximum(),
            ContributionKind.FreeSpace => throw new ArgumentException("The free space does not belong to an item.", nameof(kind)),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The step is not defined."),
        };
        return (size + margins).ClampNegativeToZero();
    }

    private LayoutUnit MeasureMinimum()
    {
        return _isInlineSize
            ? MeasureContent().Minimum
            : MeasureBlockSize();
    }

    private LayoutUnit MeasureMaximum()
    {
        return _isInlineSize
            ? MeasureContent().Maximum
            : MeasureBlockSize();
    }

    // The smallest size of the item. See https://drafts.csswg.org/css-grid/#min-size-auto.
    private LayoutUnit MeasureIntrinsicMinimum(LayoutUnit largestTrackSize, LayoutUnit margins)
    {
        var size = _isInlineSize
            ? _style.LogicalWidth
            : _style.LogicalHeight;
        if (size.IsPixels || size is { IsKeyword: true, Keyword: CssValueKeyword.MinContent })
        {
            return MeasureMinimum();
        }

        if (size is { IsKeyword: true, Keyword: CssValueKeyword.MaxContent })
        {
            return MeasureMaximum();
        }

        // Each other size depends on that of the tracks, so it counts as "auto".
        var borderPadding = BoxEdges.ComputeBorders(_space, _item.Box) + BoxEdges.ComputePadding(_space, _style);
        if (!HasAutomaticMinimum())
        {
            return _isInlineSize
                ? new InlineSizeResolver(_space, _style, borderPadding, MeasureForMinimum).ResolveMinimum()
                : new BlockSizeResolver(_space, _style, borderPadding).ResolveMinimum();
        }

        // The content cannot make the item larger than the largest size of its tracks.
        var contentSize = MeasureMinimum();
        if (largestTrackSize.IsIndefinite)
        {
            return contentSize;
        }

        var borderPaddingSum = _isInlineSize
            ? borderPadding.InlineSum
            : borderPadding.BlockSum;
        var limit = LayoutUnit.Max(largestTrackSize, margins + _baselineShift + borderPaddingSum);
        return LayoutUnit.Min(contentSize + margins, limit) - margins;
    }

    // Whether the content defines the smallest size, because the style does not contain one
    private bool HasAutomaticMinimum()
    {
        var minimum = _isInlineSize
            ? _style.LogicalMinWidth
            : _style.LogicalMinHeight;
        var contentStyle = LayoutFieldset.FindContentBox(_item.Box)!.Style;
        var isScrollable = _isInlineSize
            ? contentStyle.IsScrollableInline
            : contentStyle.IsScrollableBlock;
        return minimum.HasAuto
            && !isScrollable
            && _itemAxis.HasTraits(TrackTraits.AutomaticMinimum)
            && !(_itemAxis.HasTraits(TrackTraits.Flexible) && _itemAxis.Span.Size > 1);
    }

    private MinMaxSizes MeasureContent()
    {
        var result = BoxSizes.ComputeOwnContribution(_item.Box, _space, MeasureContent);
        if (_item.IsParallel && result.DependsOnBlockConstraints)
        {
            MarkAsDependentOnBlockSize();
        }

        var sizes = result.Sizes;
        if (!_itemAxis.IsBaselineAligned)
        {
            return sizes;
        }

        var minimum = sizes.Minimum;
        UpdateBaselineShift(SynthesizeBaseline(sizes.Maximum));
        var maximum = sizes.Maximum + _baselineShift;
        UpdateBaselineShift(SynthesizeBaseline(minimum));
        return new MinMaxSizes(minimum + _baselineShift, maximum);
    }

    private MinMaxSizesResult MeasureContent(ContentSizeKind kind)
    {
        return _item.IsSubgrid
            ? GridLayoutAlgorithm.MeasureSubgridColumns(_node.Tree.GetNode(_item), _space)
            : _item.Box.ComputeMinMaxSizes(_style.Direction, kind, _space);
    }

    // The same for the property "min-width". The columns of a subgrid can be those of the grid
    // around it.
    private MinMaxSizesResult MeasureForMinimum(ContentSizeKind kind)
    {
        return _item.IsSubgrid && !_node.Tree.GetNode(_item).Tracks.HasOwnTracksOnlyIn(GridAxis.Columns)
            ? default
            : MeasureContent(kind);
    }

    private LayoutUnit MeasureBlockSize()
    {
        if (_item.IsSubgrid)
        {
            var borderPadding = BoxEdges.ComputeBorders(_space, _item.Box) + BoxEdges.ComputePadding(_space, _style);
            var intrinsicSize = GridLayoutAlgorithm.MeasureSubgridRows(_node.Tree.GetNode(_item), _space, _constraint);
            return BoxSizes.ComputeBlockSize(_space, _item.Box, borderPadding, intrinsicSize, _space.AvailableSize.Inline);
        }

        if (_axis is GridAxis.Columns)
        {
            MarkAsDependentOnBlockSize();
        }

        // The lines of the item can run along the columns although their height is not known. They
        // are as long as necessary then.
        var space = _space.AvailableSize.Inline.IsIndefinite
            ? _algorithm.CreateMeasureSpace(_itemInGrid, _axis, MeasureContent().Maximum)
            : _space;
        var fragment = _item.Box.Layout(space).Box;
        if (_itemAxis.IsBaselineAligned)
        {
            UpdateBaselineShift(ItemBaselines.GetBaseline(fragment, _item, _itemAxis));
        }

        return fragment.GetSize(_itemAxis.BaselineDirection).Block + _baselineShift;
    }

    private LayoutUnit SynthesizeBaseline(LayoutUnit size)
    {
        var baseline = Baselines.Synthesize(_itemAxis.BaselineDirection, _item.Parent, size);
        return _itemAxis.IsLastBaselineSpecified
            ? size - baseline
            : baseline;
    }

    private void UpdateBaselineShift(LayoutUnit baseline)
    {
        var trackBaseline = ItemBaselines.GetTrackBaseline(_itemAxis, _node.Tracks, _axis);
        if (trackBaseline != LayoutUnit.Minimum)
        {
            _baselineShift = trackBaseline - baseline - ItemBaselines.GetMargin(_itemInGrid, _space, _axis, _itemAxis, _algorithm.Direction);
        }
    }

    // The columns need another pass after the height of the rows is known.
    private void MarkAsDependentOnBlockSize()
    {
        _item.DependsOnBlockSize = true;
        _node.Tree.HasBlockSizeDependentItem = true;
    }
}
