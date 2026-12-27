// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;

namespace Std.Html.Layout.Flexbox;

// Finds the smallest and the largest width of a flexbox.
internal sealed partial class FlexLayoutAlgorithm
{
    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        if (BoxSizes.FindContentIndependentSizes(_box, _borderPadding) is { } sizes)
        {
            return sizes;
        }

        if (!_flex.IsColumn)
        {
            return MeasureRow();
        }

        return _flex.HasSeveralLines
            ? MeasureColumns()
            : MeasureColumn();
    }

    private MinMaxSizesResult MeasureColumn()
    {
        var sizes = default(MinMaxSizes);
        var dependsOnBlockConstraints = false;
        foreach (var child in FindChildren())
        {
            if (child.IsAbsolute)
            {
                continue;
            }

            var space = CreateMeasureSpace(child, _flex.ResolveAlignSelf(child.Style));
            var result = BoxSizes.ComputeContribution(_style, child, space);
            var margins = BoxEdges.ComputeMargins(space, child.Style, _space.Direction).InlineSum;
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
            sizes.Encompass(new MinMaxSizes(result.Sizes.Minimum + margins, result.Sizes.Maximum + margins));
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return Finish(sizes, dependsOnBlockConstraints);
    }

    // The number of columns depends on the height, so this needs a layout. Each item is as wide as its content.
    private MinMaxSizesResult MeasureColumns()
    {
        var lines = CreateLines(CreateItems(FlexPhase.MeasureColumns), FlexPhase.MeasureColumns);
        var sizes = new MinMaxSizes(_largestMinimumContribution, LayoutUnit.Zero);
        foreach (var line in lines)
        {
            sizes.Maximum += line.CrossSize;
        }

        if (lines.Count > 0)
        {
            sizes.Maximum += _lineGap * (lines.Count - 1);
        }

        sizes.Add(_borderPadding.InlineSum);
        return new MinMaxSizesResult(sizes, true);
    }

    private MinMaxSizesResult MeasureRow()
    {
        var items = CreateItems(FlexPhase.MeasureRow);
        var lines = _flex.BalancedLineCount is null
            ? FlexLineBreaker.Break(items, LayoutUnit.Maximum, _itemGap, false)
            : BreakLines(items, LayoutUnit.Maximum);
        var sizes = default(MinMaxSizes);
        var largestMinimum = LayoutUnit.Zero;
        var dependsOnBlockConstraints = false;
        foreach (var line in lines)
        {
            var lineSizes = default(MinMaxSizes);
            foreach (var item in line.Items)
            {
                var space = CreateMeasureSpace(item.Box, item.Alignment);
                var contribution = BoxSizes.ComputeContribution(_style, item.Box, space);
                dependsOnBlockConstraints |= contribution.DependsOnBlockConstraints;
                var margins = item.Margins.MainSum;
                largestMinimum = LayoutUnit.Max(largestMinimum, contribution.Sizes.Minimum + margins);
                var minimum = _flex.HasSeveralLines
                    ? LayoutUnit.Zero
                    : FindFinalContribution(item, contribution.Sizes.Minimum);
                var maximum = FindFinalContribution(item, contribution.Sizes.Maximum);
                lineSizes.Minimum += minimum + margins;
                lineSizes.Maximum += maximum + margins;
            }

            if (line.Items.Count > 0)
            {
                lineSizes.Add(_itemGap * (line.Items.Count - 1));
            }

            sizes.Encompass(lineSizes);
        }

        // At the smallest width, each item has a line of its own.
        if (_flex.HasSeveralLines)
        {
            sizes.Minimum = largestMinimum;
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return Finish(sizes, dependsOnBlockConstraints);
    }

    // An item that can neither grow nor shrink always has its own size, however large its content is.
    private static LayoutUnit FindFinalContribution(FlexItem item, LayoutUnit contribution)
    {
        var baseSize = item.BaseBorderBoxSize;
        var isRigid = (contribution > baseSize && item.Grow == 0) || (contribution < baseSize && item.Shrink == 0);
        return isRigid && !item.HasContentBasis
            ? item.HypotheticalBorderBoxSize
            : contribution;
    }

    // Negative margins must not lead to a negative size.
    private MinMaxSizesResult Finish(MinMaxSizes sizes, bool dependsOnBlockConstraints)
    {
        sizes.Encompass(LayoutUnit.Zero);
        sizes.Add(_borderPadding.InlineSum);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);
    }
}
