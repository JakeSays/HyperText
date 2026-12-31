// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Pagination;

// The room that a box in the margin of a page needs along the edge of the paper. Up to three boxes
// share an edge.
internal readonly struct PageMarginSize
{
    // The box in the middle is always as far from both ends.
    private const int SideCount = 2;

    private readonly MinMaxSizes _sizes;
    private readonly LayoutUnit _marginSum;

    // Whether the style leaves the size open.
    private readonly bool _isAuto;

    private LayoutUnit Minimum => _sizes.Minimum + _marginSum;

    private LayoutUnit Maximum => _sizes.Maximum + _marginSum;

    private LayoutUnit AutoMaximum => _isAuto
        ? Maximum
        : LayoutUnit.Zero;

    // The sizes do not include the margins of the box itself.
    public PageMarginSize(MinMaxSizes sizes, LayoutUnit marginSum, bool isAuto)
    {
        _sizes = sizes;
        _marginSum = marginSum;
        _isAuto = isAuto;
    }

    // Finds the sizes of the boxes at the start, in the middle and at the end. They do not include
    // the margins of the boxes. A box that does not exist is null.
    public static ImmutableArray<LayoutUnit> Distribute(PageMarginSize? start, PageMarginSize? center, PageMarginSize? end, LayoutUnit availableSize)
    {
        var first = start ?? default;
        var middle = center ?? default;
        var last = end ?? default;
        if ((first.AutoMaximum + middle.AutoMaximum + last.AutoMaximum).IsZero)
        {
            // Empty boxes share the room evenly.
            first = first.ReplaceEmpty();
            middle = middle.ReplaceEmpty();
            last = last.ReplaceEmpty();
        }

        var firstSize = first.Maximum;
        var middleSize = middle.Maximum;
        var lastSize = last.Maximum;
        if (center is not null)
        {
            if (middle._isAuto)
            {
                // The larger one of the other two decides, or else the middle would not stay in the
                // middle.
                var sizeBesideFirst = Share(middle, first.Double(), availableSize);
                var sizeBesideLast = Share(middle, last.Double(), availableSize);
                middleSize = LayoutUnit.Min(sizeBesideFirst, sizeBesideLast);
            }

            var freeSize = availableSize - middleSize;
            if (first._isAuto)
            {
                firstSize = freeSize / SideCount;
            }

            if (last._isAuto)
            {
                lastSize = freeSize - (freeSize / SideCount);
            }
        }
        else
        {
            if (first._isAuto)
            {
                firstSize = Share(first, last, availableSize);
            }

            if (last._isAuto)
            {
                lastSize = availableSize - firstSize;
            }
        }

        return
        [
            (firstSize - first._marginSum).ClampNegativeToZero(),
            (middleSize - middle._marginSum).ClampNegativeToZero(),
            (lastSize - last._marginSum).ClampNegativeToZero(),
        ];
    }

    // The size with margins of the first box, whose size is open. The second one gets the rest.
    private static LayoutUnit Share(PageMarginSize first, PageMarginSize second, LayoutUnit availableSize)
    {
        if (!second._isAuto)
        {
            return availableSize - second.Maximum;
        }

        var maximumSum = first.Maximum + second.Maximum;
        if (availableSize > maximumSum)
        {
            return Grow(first.Maximum, availableSize - maximumSum, first.Maximum, maximumSum);
        }

        // If even the smallest sizes are too large, the boxes become smaller than their content.
        var minimumSum = first.Minimum + second.Minimum;
        var freeSize = availableSize - minimumSum;
        return freeSize > LayoutUnit.Zero
            ? Grow(first.Minimum, freeSize, first.Maximum - first.Minimum, maximumSum - minimumSum)
            : Grow(first.Minimum, freeSize, first.Minimum, minimumSum);
    }

    private static LayoutUnit Grow(LayoutUnit size, LayoutUnit freeSize, LayoutUnit factor, LayoutUnit factorSum)
    {
        return factorSum > LayoutUnit.Zero
            ? size + (freeSize * factor / factorSum)
            : size;
    }

    private PageMarginSize ReplaceEmpty()
    {
        return _isAuto
            ? new PageMarginSize(new MinMaxSizes(LayoutUnit.FromPixels(1)), LayoutUnit.Zero, true)
            : this;
    }

    private PageMarginSize Double()
    {
        return new PageMarginSize(new MinMaxSizes(_sizes.Minimum * SideCount, _sizes.Maximum * SideCount), _marginSum * SideCount, _isAuto);
    }
}
