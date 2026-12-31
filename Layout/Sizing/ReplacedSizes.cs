// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Sizing;

// Computes the size of an image, a drawing or another box whose content has a size of its own.
internal static class ReplacedSizes
{
    private const int DefaultWidth = 300;
    private const int DefaultHeight = 150;

    public static LogicalSize Compute(
        LayoutReplaced box,
        ConstraintSpace space,
        BoxStrut borderPadding,
        ReplacedSizeMode mode = ReplacedSizeMode.Normal)
    {
        var style = box.Style;
        if (box.Tree.ImageSize is { } imageSize && box.Source == box.Tree.Document.DocumentElement)
        {
            // The page with the image decides about its size, not the file.
            var size = style.Direction.ToLogical(imageSize);
            return new LogicalSize(size.Inline + borderPadding.InlineSum, size.Block + borderPadding.BlockSum);
        }

        var isBorderBox = style.IsBorderBoxForAspectRatio;
        var ratio = box.FindAspectRatio();
        var naturalSize = FindNaturalSize(box, borderPadding, isBorderBox, ratio);

        // The height comes first, because the width can depend on it.
        var blockLimits = new MinMaxSizes(LayoutUnit.Zero, LayoutUnit.Maximum);
        LayoutUnit? blockSize = null;
        if (mode is not ReplacedSizeMode.IgnoresBlockSizes)
        {
            // In old documents, percentages of the limits relate to the available height.
            var limitBase = box.Tree.IsQuirksMode && !box.IsAbsolute
                ? space.AvailableSize.Block
                : space.PercentageSize.Block;
            var content = new BlockContentSize(MeasureBlockSize);
            var limitResolver = new BlockSizeResolver(space, style, borderPadding, content, null, limitBase);
            var minimum = limitResolver.ResolveMinimum();
            blockLimits = new MinMaxSizes(minimum, LayoutUnit.Max(minimum, limitResolver.ResolveMaximum()));
            if (space.IsFixedBlockSize)
            {
                blockSize = space.AvailableSize.Block;
            }
            else
            {
                var autoKeyword = space.IsBlockStretched
                    ? SizeKeyword.Stretch
                    : SizeKeyword.FitContent;
                var resolver = new BlockSizeResolver(space, style, borderPadding, content);
                var size = resolver.ResolveMain(style.LogicalHeight, autoKeyword);
                if (!size.IsIndefinite)
                {
                    blockSize = blockLimits.Clamp(size);
                }
            }
        }

        var transferredLimits = ratio is { } knownRatio
            ? AspectRatioSizes.GetInlineSizes(borderPadding, knownRatio, isBorderBox, blockLimits)
            : new MinMaxSizes(LayoutUnit.Zero, LayoutUnit.Maximum);
        var inlineLimits = transferredLimits;
        LayoutUnit? inlineSize = null;
        var inlineResolver = new InlineSizeResolver(space, style, borderPadding, MeasureInlineSizes);
        if (mode is not ReplacedSizeMode.IgnoresInlineSizes)
        {
            var minimum = inlineResolver.ResolveMinimum();
            inlineLimits = new MinMaxSizes(minimum, LayoutUnit.Max(minimum, inlineResolver.ResolveMaximum()));
            if (space.IsFixedInlineSize)
            {
                inlineSize = space.AvailableSize.Inline;
            }
            else
            {
                var autoKeyword = space.IsInlineStretched
                    ? SizeKeyword.Stretch
                    : SizeKeyword.FitContent;
                var size = inlineResolver.ResolveMain(style.LogicalWidth, autoKeyword);
                if (!size.IsIndefinite)
                {
                    inlineSize = inlineLimits.Clamp(size);
                }
            }

            if (inlineSize is null)
            {
                inlineLimits.Minimum = LayoutUnit.Max(inlineLimits.Minimum, LayoutUnit.Min(transferredLimits.Minimum, inlineLimits.Maximum));
                inlineLimits.Maximum = LayoutUnit.Min(inlineLimits.Maximum, transferredLimits.Maximum);
            }
        }

        // A box that only has a ratio uses the available space.
        if (naturalSize is null && inlineSize is null && blockSize is null)
        {
            inlineSize = inlineLimits.Clamp(GetStretchedSize());
        }

        if (inlineSize is { } knownInlineSize)
        {
            if (blockSize is null)
            {
                var size = ratio is { } blockRatio
                    ? AspectRatioSizes.GetBlockSize(borderPadding, blockRatio, isBorderBox, knownInlineSize)
                    : naturalSize!.Value.Block;
                blockSize = blockLimits.Clamp(size);
            }

            return new LogicalSize(knownInlineSize, blockSize.Value);
        }

        if (blockSize is { } knownBlockSize)
        {
            var size = ratio is { } inlineRatio
                ? AspectRatioSizes.GetInlineSize(borderPadding, inlineRatio, isBorderBox, knownBlockSize)
                : naturalSize!.Value.Inline;
            return new LogicalSize(inlineLimits.Clamp(size), knownBlockSize);
        }

        return new LogicalSize(inlineLimits.Clamp(naturalSize!.Value.Inline), blockLimits.Clamp(naturalSize.Value.Block));

        // The height of the content. If there is a ratio, this is the height that fits to the
        // width.
        LayoutUnit MeasureBlockSize(ContentSizeKind kind)
        {
            if (ratio is null)
            {
                return naturalSize!.Value.Block;
            }

            return mode is ReplacedSizeMode.Normal
                ? Compute(box, space, borderPadding, ReplacedSizeMode.IgnoresBlockSizes).Block
                : naturalSize?.Block ?? LayoutUnit.Indefinite;
        }

        MinMaxSizesResult MeasureInlineSizes(ContentSizeKind kind)
        {
            LayoutUnit size;
            if (ratio is null)
            {
                size = naturalSize!.Value.Inline;
            }
            else if (blockSize is { } currentBlockSize)
            {
                size = AspectRatioSizes.GetInlineSize(borderPadding, ratio.Value, isBorderBox, currentBlockSize);
            }
            else if (naturalSize is null)
            {
                size = LayoutUnit.Indefinite;
            }
            else
            {
                size = mode is ReplacedSizeMode.Normal
                    ? Compute(box, space, borderPadding, ReplacedSizeMode.IgnoresInlineSizes).Inline
                    : naturalSize.Value.Inline;
            }

            return new MinMaxSizesResult(new MinMaxSizes(size));
        }

        LayoutUnit GetStretchedSize()
        {
            if (!space.AvailableSize.Inline.IsIndefinite)
            {
                return inlineResolver.ResolveMain(SizeKeyword.Stretch);
            }

            return style.LogicalWidth.HasPercentage
                ? GetDefaultSize(box).Inline + borderPadding.InlineSum
                : borderPadding.InlineSum;
        }
    }

    // The size for content that does not have one
    public static LogicalSize GetDefaultSize(LayoutReplaced box)
    {
        var size = new PhysicalSize(
            LayoutUnit.FromPixels(DefaultWidth).Scale(box.Style.EffectiveZoom),
            LayoutUnit.FromPixels(DefaultHeight).Scale(box.Style.EffectiveZoom));
        return box.Style.Direction.ToLogical(size);
    }

    // The size of the content, including borders and paddings. A missing size results from the
    // ratio. The result is null if there is only a ratio.
    private static LogicalSize? FindNaturalSize(LayoutReplaced box, BoxStrut borderPadding, bool isBorderBox, LogicalSize? ratio)
    {
        var inlineSize = box.NaturalInlineSize + borderPadding.InlineSum;
        var blockSize = box.NaturalBlockSize + borderPadding.BlockSum;
        if (ratio is not { } knownRatio)
        {
            var defaultSize = GetDefaultSize(box);
            return new LogicalSize(
                inlineSize ?? (defaultSize.Inline + borderPadding.InlineSum),
                blockSize ?? (defaultSize.Block + borderPadding.BlockSum));
        }

        if (inlineSize is null && blockSize is { } knownBlockSize)
        {
            inlineSize = AspectRatioSizes.GetInlineSize(borderPadding, knownRatio, isBorderBox, knownBlockSize);
        }

        // The ratio of the style can differ from that of the content, so the height always results
        // from the width.
        return inlineSize is { } knownInlineSize
            ? new LogicalSize(knownInlineSize, AspectRatioSizes.GetBlockSize(borderPadding, knownRatio, isBorderBox, knownInlineSize))
            : null;
    }
}
