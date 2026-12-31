// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Sizing;

// Finds one size of a box from the other one and the aspect ratio. All sizes include borders and
// paddings, but the ratio only does with "box-sizing: border-box".
internal static class AspectRatioSizes
{
    public static LayoutUnit GetInlineSize(BoxStrut borderPadding, LogicalSize ratio, bool isBorderBox, LayoutUnit blockSize)
    {
        return isBorderBox
            ? LayoutUnit.Max(borderPadding.InlineSum, blockSize.Scale(ratio.Inline, ratio.Block))
            : (blockSize - borderPadding.BlockSum).Scale(ratio.Inline, ratio.Block) + borderPadding.InlineSum;
    }

    public static LayoutUnit GetBlockSize(BoxStrut borderPadding, LogicalSize ratio, bool isBorderBox, LayoutUnit inlineSize)
    {
        return isBorderBox
            ? LayoutUnit.Max(borderPadding.BlockSum, inlineSize.Scale(ratio.Block, ratio.Inline))
            : (inlineSize - borderPadding.InlineSum).Scale(ratio.Block, ratio.Inline) + borderPadding.BlockSum;
    }

    // The limits of the width that result from those of the height
    public static MinMaxSizes GetInlineSizes(BoxStrut borderPadding, LogicalSize ratio, bool isBorderBox, MinMaxSizes blockSizes)
    {
        var sizes = new MinMaxSizes(LayoutUnit.Zero, LayoutUnit.Maximum);
        if (blockSizes.Minimum > LayoutUnit.Zero)
        {
            sizes.Minimum = GetInlineSize(borderPadding, ratio, isBorderBox, blockSizes.Minimum);
        }

        if (blockSizes.Maximum != LayoutUnit.Maximum)
        {
            sizes.Maximum = GetInlineSize(borderPadding, ratio, isBorderBox, blockSizes.Maximum);
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return sizes;
    }

    public static MinMaxSizes GetBlockSizes(BoxStrut borderPadding, LogicalSize ratio, bool isBorderBox, MinMaxSizes inlineSizes)
    {
        var sizes = new MinMaxSizes(LayoutUnit.Zero, LayoutUnit.Maximum);
        if (inlineSizes.Minimum > LayoutUnit.Zero)
        {
            sizes.Minimum = GetBlockSize(borderPadding, ratio, isBorderBox, inlineSizes.Minimum);
        }

        if (inlineSizes.Maximum != LayoutUnit.Maximum)
        {
            sizes.Maximum = GetBlockSize(borderPadding, ratio, isBorderBox, inlineSizes.Maximum);
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return sizes;
    }
}
