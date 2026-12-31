// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// An item of a flexbox on paper, with its place and size as if pages did not exist.
internal sealed class FlexPartItem
{
    public LayoutBox Box { get; }

    public LogicalOffset Offset { get; }

    public CssValueKeyword Alignment { get; }

    public bool IsInitialBlockSizeIndefinite { get; }

    public bool HasContentBasis { get; }

    public bool HasPercentageDescendant { get; }

    // The size along the line. With "box-decoration-break: clone", an item in a column grows with
    // each page.
    public LayoutUnit MainSize { get; set; }

    // The margin after the item, or zero after the end of the item
    public LayoutUnit MarginBlockEnd { get; set; }

    // The height that is left for the next pages. It is negative if the item became higher because
    // of a break.
    public LayoutUnit RemainingBlockSize { get; set; }

    public FlexPartItem(FlexItem item, LogicalOffset offset, LayoutUnit marginBlockEnd, LayoutUnit blockSize, bool hasPercentageDescendant)
    {
        Box = item.Box;
        Offset = offset;
        Alignment = item.Alignment;
        IsInitialBlockSizeIndefinite = item.IsInitialBlockSizeIndefinite;
        HasContentBasis = item.HasContentBasis;
        HasPercentageDescendant = hasPercentageDescendant;
        MainSize = item.FlexedBorderBoxSize;
        MarginBlockEnd = marginBlockEnd;
        RemainingBlockSize = blockSize;
    }

    private FlexPartItem(FlexPartItem other)
    {
        Box = other.Box;
        Offset = other.Offset;
        Alignment = other.Alignment;
        IsInitialBlockSizeIndefinite = other.IsInitialBlockSizeIndefinite;
        HasContentBasis = other.HasContentBasis;
        HasPercentageDescendant = other.HasPercentageDescendant;
        MainSize = other.MainSize;
        MarginBlockEnd = other.MarginBlockEnd;
        RemainingBlockSize = other.RemainingBlockSize;
    }

    public FlexPartItem Clone()
    {
        return new FlexPartItem(this);
    }
}
