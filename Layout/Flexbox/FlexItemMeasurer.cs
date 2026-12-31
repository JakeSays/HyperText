// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Flexbox;

// Computes the size of one item along the line of a flexbox: the one that the style demands, and
// its limits. The lines of the item can run along those of the flexbox or across them, so either
// the width or the height of the item counts. All sizes contain the border and the padding.
internal sealed class FlexItemMeasurer
{
    private readonly LayoutBox _box;
    private readonly FlexStyle _flex;
    private readonly ComputedStyle _container;
    private readonly ConstraintSpace _layoutSpace;
    private readonly BoxStrut _borderPadding;
    private readonly bool _isInline;
    private readonly Scrollbars _scrollbars;
    private readonly int _scrollbarChangeCount;
    private LayoutUnit? _styledSize;
    private bool _dependsOnContent;
    private bool _usesInlineSizes;

    // The space for lengths. It does not contain any decision about the size of the item.
    public ConstraintSpace BasisSpace { get; }

    // Whether the base size depends on the content. This is only known after the computation of the
    // base size.
    public bool HasContentBasis { get; private set; }

    public LayoutUnit MainBorderPadding => _isInline
        ? _borderPadding.InlineSum
        : _borderPadding.BlockSum;

    // Whether the sizes are wrong now, because scroll bars in the item have appeared or disappeared
    // after the start of the measurement.
    public bool HasNewScrollbars => _box.Scrollbars != _scrollbars || (_usesInlineSizes && _box.ScrollbarChangeCount != _scrollbarChangeCount);

    // Whether the width of the item and its aspect ratio define its height.
    public bool HasBlockSizeFromRatio => !_isInline
        && _box is not LayoutReplaced
        && _box.Style.LogicalAspectRatio is not null
        && !FindInlineSize().IsIndefinite;

    public FlexItemMeasurer(LayoutBox box, FlexStyle flex, ComputedStyle container, ConstraintSpace basisSpace, ConstraintSpace layoutSpace)
    {
        _box = box;
        _flex = flex;
        _container = container;
        BasisSpace = basisSpace;
        _layoutSpace = layoutSpace;
        _borderPadding = BoxEdges.ComputeBorders(basisSpace, box) + BoxEdges.ComputePadding(basisSpace, box.Style);
        _isInline = box.Style.Direction.IsHorizontal == flex.IsHorizontal;
        _scrollbars = box.Scrollbars;
        _scrollbarChangeCount = box.ScrollbarChangeCount;
    }

    // The size before the distribution of the free space
    public LayoutUnit ComputeBaseSize()
    {
        var basis = _box.Style.Flex.FlexBasis;
        _dependsOnContent = false;
        LayoutUnit? autoSize = null;
        if (basis.HasAuto)
        {
            // The word "auto" stands for the width or the height, which can also be "auto".
            var isShrinking = _flex.IsWebkitBox
                && (_container.Flex.WebkitBoxOrient is CssValueKeyword.Horizontal || _container.Flex.WebkitBoxAlign is not CssValueKeyword.Stretch);
            var keyword = isShrinking
                ? SizeKeyword.FitContent
                : SizeKeyword.MaxContent;
            autoSize = ResolveMain(GetMainLength(), keyword, null);
        }

        var size = ResolveMain(basis, null, autoSize);
        HasContentBasis = _dependsOnContent;
        if (!_isInline && !_dependsOnContent && _box is LayoutTable table)
        {
            // The height in the style of a table does not contain its captions.
            size += table.ComputeCaptionBlockSize(_layoutSpace);
        }

        return size;
    }

    // The width or height in the style, or else the largest possible size
    public LayoutUnit FindStyledMainSize()
    {
        if (_styledSize is { } knownSize)
        {
            return knownSize;
        }

        var length = GetMainLength();
        var size = LayoutUnit.Indefinite;
        if (!length.HasAuto)
        {
            size = _isInline
                ? new InlineSizeResolver(BasisSpace, _box.Style, _borderPadding, MeasureInline).ResolveMain(length, null)
                : new BlockSizeResolver(BasisSpace, _box.Style, _borderPadding, new BlockContentSize(MeasureBlock)).ResolveMain(length, null);
        }

        _styledSize = size.IsIndefinite
            ? LayoutUnit.Maximum
            : size;
        return _styledSize.Value;
    }

    // The smallest size with "min-width: auto": that of the content, or of the style if this one is
    // smaller.
    public LayoutUnit ComputeAutomaticMinimum()
    {
        var size = FindContentMinimum(ContentSizeKind.Content);
        if (_box is not LayoutReplaced && _box.Style.LogicalAspectRatio is not null)
        {
            size = LayoutUnit.Max(size, FindContentMinimum(ContentSizeKind.Intrinsic));
        }

        return LayoutUnit.Min(FindStyledMainSize(), size);
    }

    // The limits minus the border and the padding
    public MinMaxSizes ComputeLimits(LayoutUnit? automaticMinimum)
    {
        var sizes = _isInline
            ? BoxSizes.ComputeMinMaxInlineSizes(BasisSpace, _box, _borderPadding, null, MeasureInline, true, autoMinimumSize: automaticMinimum)
            : BoxSizes.ComputeMinMaxBlockSizes(BasisSpace, _box, _borderPadding, null, new BlockContentSize(MeasureBlock), autoMinimumSize: automaticMinimum);
        return new MinMaxSizes(sizes.Minimum - MainBorderPadding, sizes.Maximum - MainBorderPadding);
    }

    private StyleLength GetMainLength()
    {
        return _flex.IsHorizontal
            ? _box.Style.Box.Width
            : _box.Style.Box.Height;
    }

    private LayoutUnit ResolveMain(StyleLength length, SizeKeyword? autoKeyword, LayoutUnit? autoSize)
    {
        if (!_isInline)
        {
            var content = new BlockContentSize(MeasureBlockContent);
            return new BlockSizeResolver(BasisSpace, _box.Style, _borderPadding, content, autoSize: autoSize).ResolveMain(length, autoKeyword);
        }

        var size = new InlineSizeResolver(BasisSpace, _box.Style, _borderPadding, MeasureInlineContent, autoSize).ResolveMain(length, autoKeyword);

        // This is a percentage of an unknown size, for example.
        return size.IsIndefinite
            ? MeasureInlineContent(ContentSizeKind.Content).Sizes.Maximum
            : size;

        MinMaxSizesResult MeasureInlineContent(ContentSizeKind kind)
        {
            _dependsOnContent = true;
            return MeasureInline(kind);
        }

        LayoutUnit MeasureBlockContent(ContentSizeKind kind)
        {
            _dependsOnContent = true;
            return MeasureBlock(kind);
        }
    }

    private LayoutUnit FindContentMinimum(ContentSizeKind kind)
    {
        return _isInline
            ? MeasureInline(kind).Sizes.Minimum
            : MeasureBlock(kind);
    }

    private MinMaxSizesResult MeasureInline(ContentSizeKind kind)
    {
        _usesInlineSizes = true;
        return _box.ComputeMinMaxSizes(_box.Style.Direction, kind, _layoutSpace);
    }

    private LayoutUnit FindInlineSize()
    {
        return BoxSizes.ComputeInitialGeometry(_layoutSpace, _box).BorderBoxSize.Inline;
    }

    private LayoutUnit MeasureBlock(ContentSizeKind kind)
    {
        if (_box is LayoutReplaced replaced)
        {
            return ReplacedSizes.Compute(replaced, _layoutSpace, _borderPadding, ReplacedSizeMode.IgnoresBlockSizes).Block;
        }

        var ratio = _box.Style.LogicalAspectRatio;
        var isBorderBox = _box.Style.IsBorderBoxForAspectRatio;
        if (ratio is not null && kind is ContentSizeKind.Content)
        {
            var inlineSize = FindInlineSize();
            if (!inlineSize.IsIndefinite)
            {
                return AspectRatioSizes.GetBlockSize(_borderPadding, ratio.Value, isBorderBox, inlineSize);
            }
        }

        // The result of the layout stays in the box, so further calls are fast.
        var scrollbarRoom = _box.Style.Direction.ToLogical(ScrollbarRules.FindRoom(_box));
        var size = BoxSizes.FindContentIndependentBlockSize(_box, _borderPadding + scrollbarRoom, false);
        if (size.IsIndefinite)
        {
            size = _box.Layout(_layoutSpace).IntrinsicBlockSize;
        }

        if (ratio is null)
        {
            return size;
        }

        var inlineLimits = BoxSizes.ComputeMinMaxInlineSizes(BasisSpace, _box, _borderPadding, null, MeasureInline, true);
        return AspectRatioSizes.GetBlockSizes(_borderPadding, ratio.Value, isBorderBox, inlineLimits).Clamp(size);
    }
}
