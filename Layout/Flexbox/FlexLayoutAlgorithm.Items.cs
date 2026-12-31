// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Flexbox;

// Finds the size of each item before the distribution of the free space.
internal sealed partial class FlexLayoutAlgorithm
{
    // The largest of the smallest widths of all items, for the measurement of several columns
    private LayoutUnit _largestMinimumContribution;

    // The children in the order of the property "order".
    private List<LayoutBox> FindChildren()
    {
        var children = new List<LayoutBox>();
        var needsOrder = false;
        foreach (var node in _box.Children)
        {
            if (node is LayoutBox box)
            {
                children.Add(box);
                needsOrder |= _flex.GetOrder(box.Style) != _flex.GetOrder(ComputedStyle.Initial);
            }
        }

        return needsOrder
            ? [.. children.OrderBy(box => _flex.GetOrder(box.Style))]
            : children;
    }

    private List<FlexItem> CreateItems(FlexPhase phase, List<LayoutBox>? absoluteBoxes = null)
    {
        var children = FindChildren();
        var items = new List<FlexItem>();
        foreach (var child in children)
        {
            if (child.IsAbsolute)
            {
                absoluteBoxes?.Add(child);
            }
            else
            {
                items.Add(CreateItem(child, phase, children.Count == 1));
            }
        }

        return items;
    }

    private FlexItem CreateItem(LayoutBox box, FlexPhase phase, bool isAlone)
    {
        var alignment = _flex.ResolveAlignSelf(box.Style);
        LayoutUnit? maximumContribution = null;
        if (phase is FlexPhase.MeasureColumns)
        {
            var measureSpace = CreateMeasureSpace(box, alignment);
            var sizes = BoxSizes.ComputeContribution(_style, box, measureSpace).Sizes;
            maximumContribution = sizes.Maximum;
            var margins = BoxEdges.ComputeMargins(measureSpace, box.Style, _space.Direction);
            _largestMinimumContribution = LayoutUnit.Max(_largestMinimumContribution, sizes.Minimum + margins.InlineSum);
        }

        var isMainAxisInline = box.Style.Direction.IsHorizontal == _flex.IsHorizontal;
        var layoutSpace = CreateItemSpace(box, alignment, _flex.IsColumn && !isMainAxisInline, maximumContribution);
        var basisSpace = CreateBasisSpace(box);
        var measurer = new FlexItemMeasurer(box, _flex, _style, basisSpace, layoutSpace);
        var baseSize = measurer.ComputeBaseSize();
        if (_flex.IsColumn && box.Style.Flex.FlexBasis.HasPercentage)
        {
            _builder.HasPercentageDescendant = true;
        }

        LayoutUnit? minimumSize = null;
        if (HasAutomaticMinimum(box))
        {
            minimumSize = CanShrink(box, measurer, baseSize, isAlone)
                ? measurer.ComputeAutomaticMinimum()
                : measurer.FindStyledMainSize();
        }

        var limits = measurer.ComputeLimits(minimumSize);
        var physicalMargins = _space.Direction.ToLogical(ComputePhysicalMargins(box, basisSpace));
        var isInitialBlockSizeIndefinite = _flex.IsColumn
            && !isMainAxisInline
            && _childAvailableSize.Block.IsIndefinite
            && measurer.HasContentBasis
            && !measurer.HasBlockSizeFromRatio;
        return new FlexItem(
            box,
            _flex,
            alignment,
            measurer,
            baseSize - measurer.MainBorderPadding,
            limits,
            new FlexEdges(physicalMargins, _flex.IsColumn),
            maximumContribution,
            isInitialBlockSizeIndefinite,
            _space.Direction);
    }

    private PhysicalStrut ComputePhysicalMargins(LayoutBox box, ConstraintSpace space)
    {
        return _space.Direction.ToPhysical(BoxEdges.ComputeMargins(space, box.Style, _space.Direction));
    }

    // An item is never smaller than its content, unless the content can scroll.
    public bool HasAutomaticMinimum(LayoutBox box)
    {
        var style = box.Style.Box;
        var contentStyle = LayoutFieldset.FindContentBox(box)!.Style.Box;
        var overflow = _flex.IsHorizontal
            ? contentStyle.OverflowX
            : contentStyle.OverflowY;
        var minimum = _flex.IsHorizontal
            ? style.MinWidth
            : style.MinHeight;
        return !_flex.IsWebkitBox
            && !box.Containment.HasFlag(Containment.Size)
            && overflow is not (CssValueKeyword.Auto or CssValueKeyword.Scroll or CssValueKeyword.Hidden)
            && minimum.HasAuto;
    }

    // The measurement of the content is slow, and only counts if the item becomes smaller than its
    // base size.
    private bool CanShrink(LayoutBox box, FlexItemMeasurer measurer, LayoutUnit baseSize, bool isAlone)
    {
        var minimum = _flex.IsHorizontal
            ? box.Style.Box.MinWidth
            : box.Style.Box.MinHeight;
        var styledSize = measurer.FindStyledMainSize();
        if (!minimum.IsAuto || styledSize > baseSize)
        {
            return true;
        }

        if (_flex.GetShrink(box.Style) == 0)
        {
            return false;
        }

        var mainSize = ComputeMainSize(LayoutUnit.Indefinite);
        if (mainSize == LayoutUnit.Maximum || (!_flex.HasSeveralLines && !isAlone))
        {
            return true;
        }

        var margins = ComputePhysicalMargins(box, measurer.BasisSpace);
        var marginSum = _flex.IsHorizontal
            ? margins.HorizontalSum
            : margins.VerticalSum;
        return styledSize + marginSum > mainSize;
    }

    // This space only serves to compute lengths.
    private ConstraintSpace CreateBasisSpace(LayoutBox box)
    {
        var builder = new ConstraintSpaceBuilder(_style, box.Style, _box.Tree, true)
        {
            AvailableSize = _childAvailableSize,
            PercentageSize = _percentageSize,
        };
        return builder.Build();
    }

    // The space for the smallest and the largest width of an item
    private ConstraintSpace CreateMeasureSpace(LayoutBox box, CssValueKeyword alignment)
    {
        var builder = new ConstraintSpaceBuilder(_style, box.Style, _box.Tree, true, true)
        {
            AvailableBlockSize = _childAvailableSize.Block,
            PercentageBlockSize = _percentageSize.Block,
        };
        if (!_flex.IsColumn && !_flex.HasSeveralLines && alignment is CssValueKeyword.Stretch)
        {
            builder.BlockAutoBehavior = AutoSizeBehavior.StretchExplicit;
        }

        return builder.Build();
    }
}
