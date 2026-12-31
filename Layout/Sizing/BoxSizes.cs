// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Sizing;

// Computes the size of a box from its style, its content and the space for it.
internal static class BoxSizes
{
    // The size as far as it does not depend on the layout of the content. The width is not known if
    // it is just about the minimum and the maximum width of the content. A resumed box started on
    // an earlier page.
    public static BoxGeometry ComputeInitialGeometry(ConstraintSpace space, LayoutBox box, bool isIntrinsic = false, bool isResumed = false)
    {
        var border = BoxEdges.ComputeBorders(space, box);
        var padding = box.Kind is LayoutBoxKind.TableSection or LayoutBoxKind.TableRow
            ? default
            : BoxEdges.ComputePadding(space, box.Style);
        var borderPadding = border + padding;
        if (box is LayoutReplaced replaced)
        {
            var mode = isIntrinsic
                ? ReplacedSizeMode.IgnoresInlineSizes
                : ReplacedSizeMode.Normal;
            return new BoxGeometry(ReplacedSizes.Compute(replaced, space, borderPadding, mode), border, padding);
        }

        var inlineSize = isIntrinsic
            ? LayoutUnit.Indefinite
            : ComputeInlineSize(space, box, borderPadding);
        var scrollbarRoom = FindScrollbarRoom(space, box, borderPadding, inlineSize);
        var defaultSize = isResumed
            ? LayoutUnit.Indefinite
            : FindDefaultBlockSize(space, box, borderPadding + scrollbarRoom);
        var blockSize = ComputeInitialBlockSize(space, box, borderPadding, defaultSize, inlineSize);
        return new BoxGeometry(new LogicalSize(inlineSize, blockSize), border, padding, scrollbarRoom);
    }

    public static LayoutUnit ComputeInlineSize(ConstraintSpace space, LayoutBox box, BoxStrut borderPadding)
    {
        if (space.IsFixedInlineSize || space.IsAnonymous)
        {
            return space.AvailableSize.Inline;
        }

        return box is LayoutTable table
            ? table.ComputeInlineSize(space, borderPadding)
            : ComputeInlineSize(space, box, borderPadding, kind => box.ComputeMinMaxSizes(space.Direction, kind, space));
    }

    public static LayoutUnit ComputeInlineSize(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        Func<ContentSizeKind, MinMaxSizesResult> measure)
    {
        var style = box.Style;
        var width = style.LogicalWidth;
        var usesAspectRatio = style.LogicalAspectRatio is not null
            && !(style.LogicalHeight.HasAuto && space.BlockAutoBehavior is not AutoSizeBehavior.StretchExplicit)
            && !ComputeBlockSize(space, box, borderPadding, LayoutUnit.Indefinite, LayoutUnit.Indefinite).IsIndefinite;
        var autoKeyword = FindAutoInlineSize(space, usesAspectRatio);
        var dependsOnContent = SizeKeywords.IsContent(SizeKeywords.Find(width)) || (width.HasAuto && SizeKeywords.IsContent(autoKeyword));
        SizeKeyword? minimumKeyword = usesAspectRatio && dependsOnContent && !style.IsScrollableInline
            ? SizeKeyword.MinIntrinsic
            : null;
        var resolver = new InlineSizeResolver(space, style, borderPadding, measure);
        var size = resolver.ResolveMain(width, autoKeyword);
        return ComputeMinMaxInlineSizes(space, box, borderPadding, minimumKeyword, measure).Clamp(size);
    }

    // The width of a table, whose content already has its minimum and maximum width.
    public static LayoutUnit ComputeTableInlineSize(ConstraintSpace space, LayoutBox box, BoxStrut borderPadding, MinMaxSizes contentSizes)
    {
        return ComputeInlineSize(space, box, borderPadding, Measure);

        MinMaxSizesResult Measure(ContentSizeKind kind)
        {
            if (kind is ContentSizeKind.Content && box.Style.LogicalAspectRatio is { } ratio)
            {
                var blockSize = ComputeBlockSize(space, box, borderPadding, LayoutUnit.Indefinite, LayoutUnit.Indefinite);
                if (!blockSize.IsIndefinite)
                {
                    var inlineSize = AspectRatioSizes.GetInlineSize(borderPadding, ratio, box.Style.IsBorderBoxForAspectRatio, blockSize);
                    return new MinMaxSizesResult(new MinMaxSizes(inlineSize));
                }
            }

            return new MinMaxSizesResult(contentSizes);
        }
    }

    public static MinMaxSizes ComputeMinMaxInlineSizes(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        SizeKeyword? autoMinimum,
        Func<ContentSizeKind, MinMaxSizesResult> measure,
        bool ignoresTransferredSizes = false,
        FitContentMode mode = FitContentMode.Normal,
        LayoutUnit? availableSize = null,
        LayoutUnit? autoMinimumSize = null)
    {
        var style = box.Style;
        var resolver = new InlineSizeResolver(space, style, borderPadding, measure, autoMinimumSize);
        var sizes = new MinMaxSizes(
            resolver.ResolveMinimum(autoMinimum, mode, availableSize),
            resolver.ResolveMaximum(mode, availableSize));
        if ((autoMinimum is not null || autoMinimumSize is not null) && style.LogicalMinWidth.HasAuto)
        {
            sizes.Minimum = LayoutUnit.Min(sizes.Minimum, sizes.Maximum);
        }

        // The limits of the height also limit the width.
        if (!ignoresTransferredSizes
            && style.LogicalWidth.HasAuto
            && space.InlineAutoBehavior is not AutoSizeBehavior.StretchExplicit
            && style.LogicalAspectRatio is not null)
        {
            var transferredSizes = ComputeTransferredInlineSizes(space, box, borderPadding);
            sizes.Minimum = LayoutUnit.Max(sizes.Minimum, LayoutUnit.Min(transferredSizes.Minimum, sizes.Maximum));
            sizes.Maximum = LayoutUnit.Min(sizes.Maximum, transferredSizes.Maximum);
        }

        // A table is never smaller than its content.
        if (box.Kind is LayoutBoxKind.Table)
        {
            sizes.Encompass(measure(ContentSizeKind.Intrinsic).Sizes.Minimum);
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return sizes;
    }

    public static MinMaxSizes ComputeTransferredInlineSizes(ConstraintSpace space, LayoutBox box, BoxStrut borderPadding)
    {
        return AspectRatioSizes.GetInlineSizes(
            borderPadding,
            box.Style.LogicalAspectRatio!.Value,
            box.Style.IsBorderBoxForAspectRatio,
            ComputeInitialMinMaxBlockSizes(space, box, borderPadding));
    }

    // The limits of the height before the layout of the content
    public static MinMaxSizes ComputeInitialMinMaxBlockSizes(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        LayoutUnit? availableSize = null)
    {
        var resolver = new BlockSizeResolver(space, box.Style, borderPadding, availableSize);
        var minimum = resolver.ResolveMinimum();
        return new MinMaxSizes(minimum, LayoutUnit.Max(resolver.ResolveMaximum(), minimum));
    }

    public static MinMaxSizes ComputeMinMaxBlockSizes(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        SizeKeyword? autoMinimum,
        BlockContentSize content,
        LayoutUnit? availableSize = null,
        LayoutUnit? autoMinimumSize = null)
    {
        var resolver = new BlockSizeResolver(space, box.Style, borderPadding, content, availableSize, autoSize: autoMinimumSize);
        var sizes = new MinMaxSizes(resolver.ResolveMinimum(autoMinimum), resolver.ResolveMaximum());
        if ((autoMinimum is not null || autoMinimumSize is not null) && box.Style.LogicalMinHeight.HasAuto)
        {
            sizes.Minimum = LayoutUnit.Min(sizes.Minimum, sizes.Maximum);
        }

        if (box.Kind is LayoutBoxKind.Table)
        {
            sizes.Encompass(content.Measure(ContentSizeKind.Intrinsic));
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Maximum, sizes.Minimum);
        return sizes;
    }

    // The height for the content while it is laid out. An unknown one stays so until all content
    // has its place.
    public static LayoutUnit ComputeInitialBlockSize(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        LayoutUnit intrinsicSize,
        LayoutUnit inlineSize,
        LayoutUnit? availableSize = null)
    {
        return space.IsInitialBlockSizeIndefinite
            ? intrinsicSize
            : ComputeBlockSize(space, box, borderPadding, intrinsicSize, inlineSize, availableSize);
    }

    // The height of a box whose content has the given height.
    public static LayoutUnit ComputeBlockSize(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        LayoutUnit intrinsicSize,
        LayoutUnit inlineSize,
        LayoutUnit? availableSize = null)
    {
        if (space.IsFixedBlockSize)
        {
            var size = availableSize ?? space.AvailableSize.Block;
            return space.EncompassesIntrinsicSize
                ? LayoutUnit.Max(intrinsicSize, size)
                : size;
        }

        if (space.IsAnonymous || (space.IsTableCell && !intrinsicSize.IsIndefinite))
        {
            return intrinsicSize;
        }

        return ComputeStyledBlockSize(space, box, borderPadding, intrinsicSize, inlineSize, availableSize);
    }

    // The height as the style defines it
    public static LayoutUnit ComputeStyledBlockSize(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut borderPadding,
        LayoutUnit intrinsicSize,
        LayoutUnit inlineSize,
        LayoutUnit? availableSize = null)
    {
        var style = box.Style;

        // While a table is being measured, a scroll container only counts with its smallest height.
        if (space.IsRestrictedTableCellChild)
        {
            return new BlockSizeResolver(space, style, borderPadding, availableSize).ResolveMinimum();
        }

        var height = style.LogicalHeight;
        var ratio = style.LogicalAspectRatio;
        var usesAspectRatio = ratio is not null && !inlineSize.IsIndefinite;
        var autoKeyword = FindAutoBlockSize(space, usesAspectRatio);
        var dependsOnContent = SizeKeywords.IsContent(SizeKeywords.Find(height)) || (height.HasAuto && SizeKeywords.IsContent(autoKeyword));
        SizeKeyword? minimumKeyword = usesAspectRatio && dependsOnContent && !intrinsicSize.IsIndefinite && !style.IsScrollableBlock
            ? SizeKeyword.MinIntrinsic
            : null;
        var contentSize = usesAspectRatio
            ? AspectRatioSizes.GetBlockSize(borderPadding, ratio!.Value, style.IsBorderBoxForAspectRatio, inlineSize)
            : intrinsicSize;
        var content = new BlockContentSize(contentSize, intrinsicSize);
        var resolver = new BlockSizeResolver(space, style, borderPadding, content, availableSize);
        var size = resolver.ResolveMain(height, autoKeyword);
        if (size.IsIndefinite)
        {
            return size;
        }

        var sizes = ComputeMinMaxBlockSizes(space, box, borderPadding, minimumKeyword, content, availableSize);

        // The content of an item in a flexbox can push it apart when the page ends within it.
        if (space.EncompassesIntrinsicSize && !intrinsicSize.IsIndefinite)
        {
            sizes.Encompass(LayoutUnit.Min(intrinsicSize, sizes.Maximum));
        }

        return sizes.Clamp(size);
    }

    // The smallest and the largest width that a child needs from its container.
    public static MinMaxSizesResult ComputeContribution(
        ComputedStyle containerStyle,
        LayoutBox child,
        ConstraintSpace space,
        LayoutUnit floatLeftSize = default,
        LayoutUnit floatRightSize = default)
    {
        var isParallel = containerStyle.Direction.IsParallelTo(child.Style.Direction);
        if (isParallel && child is LayoutReplaced replaced)
        {
            return ComputeReplacedContribution(replaced, space);
        }

        return ComputeContribution(
            containerStyle.Direction,
            child,
            space,
            kind => child.ComputeMinMaxSizes(containerStyle.Direction, kind, space, floatLeftSize, floatRightSize));
    }

    // The same for a box of which the container is not known, such as an absolute one.
    public static MinMaxSizesResult ComputeOwnContribution(LayoutBox box, ConstraintSpace space)
    {
        return ComputeContribution(box.Style, box, space);
    }

    public static MinMaxSizesResult ComputeOwnContribution(
        LayoutBox box,
        ConstraintSpace space,
        Func<ContentSizeKind, MinMaxSizesResult> measure)
    {
        return box is LayoutReplaced replaced
            ? ComputeReplacedContribution(replaced, space)
            : ComputeContribution(box.Style.Direction, box, space, measure);
    }

    // The available space for the content of a box
    public static LogicalSize ComputeChildAvailableSize(ConstraintSpace space, LayoutBox box, BoxGeometry geometry)
    {
        var size = geometry.BorderBoxSize.Shrink(geometry.Edges);
        if (space.IsAnonymous)
        {
            // On a printed page, a header can be above the content.
            size.Block = space.Fragmentainer is { Kind: FragmentainerKind.Column }
                ? space.AvailableSize.Block
                : space.PercentageSize.Block;
        }
        else if (box.IsAnonymousBlock && size.Block.IsIndefinite)
        {
            size.Block = space.AvailableSize.Block;
        }

        return size;
    }

    // The sizes that percentages in a box relate to
    public static LogicalSize ComputeChildPercentageSize(ConstraintSpace space, LayoutBox box, LogicalSize childAvailableSize)
    {
        if (space.IsAnonymous || box.IsAnonymousBlock)
        {
            return new LogicalSize(childAvailableSize.Inline, space.PercentageSize.Block);
        }

        return space.IsTableCellChild
            ? childAvailableSize
            : AdjustPercentageSize(box, childAvailableSize, space.PercentageSize.Block);
    }

    // The same for images. In a table cell with a fixed height, their percentages relate to it.
    public static LogicalSize ComputeReplacedChildPercentageSize(
        ConstraintSpace space,
        LayoutBox box,
        LogicalSize childAvailableSize,
        BoxGeometry geometry)
    {
        if (space.IsAnonymous || box.IsAnonymousBlock)
        {
            return new LogicalSize(childAvailableSize.Inline, space.ReplacedChildPercentageBlockSize);
        }

        if (space.IsTableCellChild)
        {
            return childAvailableSize;
        }

        if (space.IsTableCell && box.Style.LogicalHeight.IsPixels)
        {
            var size = ComputeStyledBlockSize(space, box, geometry.BorderPadding, LayoutUnit.Indefinite, LayoutUnit.Indefinite);
            return new LogicalSize(childAvailableSize.Inline, (size - geometry.Edges.BlockSum).ClampNegativeToZero());
        }

        return AdjustPercentageSize(box, childAvailableSize, space.ReplacedChildPercentageBlockSize);
    }

    // The height that the content needs, with the exceptions for some boxes.
    public static LayoutUnit AdjustIntrinsicBlockSize(
        ConstraintSpace space,
        LayoutBox box,
        BoxStrut edges,
        LayoutUnit intrinsicSize,
        LayoutUnit? bodyMarginSum = null,
        bool isResumed = false)
    {
        var defaultSize = FindContentIndependentBlockSize(box, edges, true);
        if (!defaultSize.IsIndefinite)
        {
            return defaultSize;
        }

        // In old documents, the page fills the window.
        if (!isResumed && box.FillsWindow && box.Style.LogicalHeight.IsAuto && !space.AvailableSize.Block.IsIndefinite)
        {
            var margins = bodyMarginSum ?? BoxEdges.ComputeOwnMargins(space, box.Style).BlockSum;
            return LayoutUnit.Max(intrinsicSize, (space.AvailableSize.Block - margins).ClampNegativeToZero());
        }

        return intrinsicSize;
    }

    // The height of a box such as a text field, which does not depend on its content. For all
    // others, it is indefinite.
    public static LayoutUnit FindContentIndependentBlockSize(LayoutBox box, BoxStrut edges, bool hasChildSizes)
    {
        var size = box.FindStyledContentBlockSize();
        if (size.IsIndefinite)
        {
            size = box.FindDefaultContentBlockSize(hasChildSizes);
        }

        // The rows of a grid count even if they are empty.
        if (size.IsIndefinite && box.Kind is not LayoutBoxKind.Grid && box.Containment.HasFlag(Containment.BlockSize))
        {
            size = LayoutUnit.Zero;
        }

        return size.IsIndefinite
            ? size
            : size + edges.BlockSum - FindIncludedScrollbars(box).BlockSum;
    }

    // The default size of a text area already contains the room for its scroll bars, whether they
    // are there or not. A list has less room for its lines instead.
    private static BoxStrut FindIncludedScrollbars(LayoutBox box)
    {
        return box is LayoutBlock { Traits: TextAreaTraits or ListBoxTraits }
            ? box.Style.Direction.ToLogical(ScrollbarRules.FindRoom(box))
            : default;
    }

    // The minimum and maximum width of a box such as a text field or an empty box. For all others,
    // the result is null.
    public static MinMaxSizesResult? FindContentIndependentSizes(LayoutBox box, BoxStrut edges)
    {
        var size = box.FindStyledContentInlineSize();
        if (size.IsIndefinite)
        {
            size = box.FindDefaultContentInlineSize();
        }

        if (!size.IsIndefinite)
        {
            return new MinMaxSizesResult(new MinMaxSizes(size + edges.InlineSum - FindIncludedScrollbars(box).InlineSum));
        }

        // The columns of a grid and the gaps between other columns count even if all of them are
        // empty.
        var ignoresContent = box.Containment.HasFlag(Containment.InlineSize) && box is not LayoutBlock { Kind: LayoutBoxKind.Grid } and not LayoutBlock { ColumnContent: not null };
        return ignoresContent || box.Children.Count == 0
            ? new MinMaxSizesResult(new MinMaxSizes(edges.InlineSum))
            : null;
    }

    private static MinMaxSizesResult ComputeContribution(
        CssWritingDirection containerDirection,
        LayoutBox child,
        ConstraintSpace space,
        Func<ContentSizeKind, MinMaxSizesResult> measure)
    {
        var style = child.Style;
        var borderPadding = BoxEdges.ComputeBorders(space, child) + BoxEdges.ComputePadding(space, style);
        if (!containerDirection.IsParallelTo(style.Direction))
        {
            var blockSize = ComputeBlockSize(space, child, borderPadding, LayoutUnit.Indefinite, LayoutUnit.Indefinite);
            var dependsOnContent = blockSize.IsIndefinite
                || style.LogicalMinHeight.HasContent
                || style.LogicalMaxHeight.HasContent
                || child.Kind is LayoutBoxKind.Table;
            return dependsOnContent
                ? measure(ContentSizeKind.Content)
                : new MinMaxSizesResult(new MinMaxSizes(blockSize));
        }

        var dependsOnBlockConstraints = false;
        var hasAppliedAspectRatio = false;
        var width = style.LogicalWidth;
        var resolver = new InlineSizeResolver(space, style, borderPadding, Measure);
        var size = resolver.ResolveMain(width, SizeKeyword.FitContent);
        var sizes = size.IsIndefinite
            ? Measure(ContentSizeKind.Content).Sizes
            : new MinMaxSizes(size);
        if (width.IsSizeCalculation && (width.HasAuto || width.HasFitContent || width.HasStretch))
        {
            sizes.Minimum = resolver.ResolveMain(width, SizeKeyword.MinContent, true);
            sizes.Maximum = resolver.ResolveMain(width, SizeKeyword.MaxContent, true);
        }

        SizeKeyword? minimumKeyword = hasAppliedAspectRatio && !style.IsScrollableInline
            ? SizeKeyword.MinIntrinsic
            : null;
        if (style.LogicalMinWidth.HasFitContent || style.LogicalMaxWidth.HasFitContent)
        {
            sizes.Minimum = ComputeLimits(FitContentMode.MinimumContribution).Clamp(sizes.Minimum);
            sizes.Maximum = ComputeLimits(FitContentMode.MaximumContribution).Clamp(sizes.Maximum);
        }
        else
        {
            var limits = ComputeLimits(FitContentMode.Normal);
            sizes.Constrain(limits.Maximum);
            sizes.Encompass(limits.Minimum);
        }

        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);

        MinMaxSizes ComputeLimits(FitContentMode mode)
        {
            return ComputeMinMaxInlineSizes(space, child, borderPadding, minimumKeyword, Measure, false, mode);
        }

        MinMaxSizesResult Measure(ContentSizeKind kind)
        {
            var result = measure(kind);
            dependsOnBlockConstraints |= result.DependsOnBlockConstraints;
            hasAppliedAspectRatio |= result.HasAppliedAspectRatio;
            return result;
        }
    }

    private static MinMaxSizesResult ComputeReplacedContribution(LayoutReplaced child, ConstraintSpace space)
    {
        var style = child.Style;
        var borderPadding = BoxEdges.ComputeBorders(space, child) + BoxEdges.ComputePadding(space, style);
        var inlineSize = ReplacedSizes.Compute(child, space, borderPadding).Inline;
        var sizes = new MinMaxSizes(inlineSize);

        // An image with a width in percent can become as narrow as its container.
        if (style.LogicalWidth.HasPercentage || style.LogicalMaxWidth.HasPercentage)
        {
            var resolver = new InlineSizeResolver(space, style, borderPadding, _ => new MinMaxSizesResult(new MinMaxSizes(inlineSize)));
            sizes.Minimum = resolver.ResolveMinimum();
        }

        var dependsOnBlockConstraints = style.LogicalHeight.HasPercentageOrStretch
            || style.LogicalMinHeight.HasPercentageOrStretch
            || style.LogicalMaxHeight.HasPercentageOrStretch
            || (style.LogicalHeight.HasAuto && space.IsBlockStretched);
        return new MinMaxSizesResult(sizes, dependsOnBlockConstraints);
    }

    private static SizeKeyword FindAutoInlineSize(ConstraintSpace space, bool usesAspectRatio)
    {
        if (space.AvailableSize.Inline.IsIndefinite)
        {
            return SizeKeyword.MinContent;
        }

        return space.InlineAutoBehavior switch
        {
            AutoSizeBehavior.StretchExplicit => SizeKeyword.Stretch,
            AutoSizeBehavior.StretchImplicit when !usesAspectRatio => SizeKeyword.Stretch,
            AutoSizeBehavior.StretchImplicit or AutoSizeBehavior.FitContent => SizeKeyword.FitContent,
            _ => throw new InvalidOperationException("The behavior is not defined."),
        };
    }

    private static SizeKeyword FindAutoBlockSize(ConstraintSpace space, bool usesAspectRatio)
    {
        if (space.AvailableSize.Block.IsIndefinite)
        {
            return SizeKeyword.FitContent;
        }

        return space.BlockAutoBehavior switch
        {
            AutoSizeBehavior.StretchExplicit => SizeKeyword.Stretch,
            AutoSizeBehavior.StretchImplicit when !usesAspectRatio => SizeKeyword.Stretch,
            AutoSizeBehavior.StretchImplicit or AutoSizeBehavior.FitContent => SizeKeyword.FitContent,
            _ => throw new InvalidOperationException("The behavior is not defined."),
        };
    }

    // The room for the current scroll bars. In a narrow box, they are as wide as the content at
    // most.
    public static BoxStrut FindScrollbarRoom(ConstraintSpace space, LayoutBox box, BoxStrut borderPadding, LayoutUnit inlineSize)
    {
        if (space.IsAnonymous || !box.IsScrollContainer)
        {
            return default;
        }

        var room = space.Direction.ToLogical(ScrollbarRules.FindRoom(box));
        if (inlineSize.IsIndefinite || room.InlineSum.IsZero)
        {
            return room;
        }

        var contentSize = inlineSize - borderPadding.InlineSum;
        if (room.InlineSum <= contentSize)
        {
            return room;
        }

        if (!room.InlineStart.IsZero && !room.InlineEnd.IsZero)
        {
            room.InlineStart = contentSize / 2;
            room.InlineEnd = contentSize - room.InlineStart;
        }
        else if (!room.InlineEnd.IsZero)
        {
            room.InlineEnd = contentSize;
        }
        else
        {
            room.InlineStart = contentSize;
        }

        return room;
    }

    // In old documents, percentages in the page relate to the window although the height of the
    // page depends on its content.
    private static LayoutUnit FindDefaultBlockSize(ConstraintSpace space, LayoutBox box, BoxStrut edges)
    {
        if (!box.FillsWindow)
        {
            return LayoutUnit.Indefinite;
        }

        var size = space.AvailableSize.Block - BoxEdges.ComputeOwnMargins(space, box.Style).BlockSum;
        return LayoutUnit.Max(size.ClampNegativeToZero(), edges.BlockSum);
    }

    private static LogicalSize AdjustPercentageSize(LayoutBox box, LogicalSize size, LayoutUnit parentBlockSize)
    {
        if (size.Block.IsIndefinite && box.UsesParentPercentageBlockSize)
        {
            size.Block = parentBlockSize;
        }

        return size;
    }
}
