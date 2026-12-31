// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Sizing;

// Turns the properties for the size along the lines, such as "width", into the size of a box
// including its borders and paddings.
internal readonly struct InlineSizeResolver
{
    private readonly ConstraintSpace _space;
    private readonly ComputedStyle _style;
    private readonly BoxStrut _borderPadding;

    // Measures the content of the box, which can be slow.
    private readonly Func<ContentSizeKind, MinMaxSizesResult> _measure;

    // The size with border and padding that "auto" stands for, or null if a word replaces it.
    private readonly LayoutUnit? _autoSize;

    public InlineSizeResolver(
        ConstraintSpace space,
        ComputedStyle style,
        BoxStrut borderPadding,
        Func<ContentSizeKind, MinMaxSizesResult> measure,
        LayoutUnit? autoSize = null)
    {
        _space = space;
        _style = style;
        _borderPadding = borderPadding;
        _measure = measure;
        _autoSize = autoSize;
    }

    // Another available size is for the items of a flexbox, for example.
    public LayoutUnit ResolveMinimum(
        SizeKeyword? autoKeyword = null,
        FitContentMode mode = FitContentMode.Normal,
        LayoutUnit? availableSize = null)
    {
        var size = Resolve(_style.LogicalMinWidth, SizeRole.Minimum, autoKeyword, mode, availableSize, false);
        return size.IsIndefinite
            ? _borderPadding.InlineSum
            : size;
    }

    public LayoutUnit ResolveMaximum(FitContentMode mode = FitContentMode.Normal, LayoutUnit? availableSize = null)
    {
        var size = Resolve(_style.LogicalMaxWidth, SizeRole.Maximum, null, mode, availableSize, false);
        return size.IsIndefinite
            ? LayoutUnit.Maximum
            : size;
    }

    // The result is indefinite if it depends on something that is not known yet.
    public LayoutUnit ResolveMain(
        StyleLength length,
        SizeKeyword? autoKeyword,
        bool treatsKeywordAsAuto = false,
        LayoutUnit? availableSize = null)
    {
        return Resolve(length, SizeRole.Main, autoKeyword, FitContentMode.Normal, availableSize, treatsKeywordAsAuto);
    }

    public LayoutUnit ResolveMain(SizeKeyword keyword)
    {
        return ResolveKeyword(keyword, SizeRole.Main, null, FitContentMode.Normal, null);
    }

    private LayoutUnit Resolve(
        StyleLength length,
        SizeRole role,
        SizeKeyword? autoKeyword,
        FitContentMode mode,
        LayoutUnit? availableSize,
        bool treatsKeywordAsAuto)
    {
        var keyword = SizeKeywords.Find(length);
        if (length.IsKeyword)
        {
            return ResolveKeyword(keyword!.Value, role, autoKeyword, mode, availableSize);
        }

        var percentageBase = _space.PercentageSize.Inline;
        if (length.HasPercentage && percentageBase.IsIndefinite)
        {
            if (role is not SizeRole.Minimum)
            {
                return LayoutUnit.Indefinite;
            }

            percentageBase = LayoutUnit.Zero;
        }

        LayoutUnit size;
        if (length.IsSizeCalculation)
        {
            var contentSize = LayoutUnit.Zero;
            if (keyword is { } basis)
            {
                var usedKeyword = treatsKeywordAsAuto
                    ? SizeKeyword.Auto
                    : basis;
                contentSize = ResolveKeyword(usedKeyword, role, autoKeyword, mode, availableSize);
                if (contentSize.IsIndefinite)
                {
                    return LayoutUnit.Indefinite;
                }

                if (!_style.IsBorderBox)
                {
                    contentSize -= _borderPadding.InlineSum;
                }
            }

            size = length.ToLayoutUnit(percentageBase, contentSize);
        }
        else
        {
            size = length.ToLayoutUnit(percentageBase);
        }

        return _style.IsBorderBox
            ? LayoutUnit.Max(_borderPadding.InlineSum, size)
            : size + _borderPadding.InlineSum;
    }

    private LayoutUnit ResolveKeyword(
        SizeKeyword keyword,
        SizeRole role,
        SizeKeyword? autoKeyword,
        FitContentMode mode,
        LayoutUnit? availableSize)
    {
        var available = availableSize ?? _space.AvailableSize.Inline;
        switch (keyword)
        {
            case SizeKeyword.Auto when _autoSize is { } size:
                return size;
            case SizeKeyword.Auto when autoKeyword is { } replacement and not SizeKeyword.Auto:
                return ResolveKeyword(replacement, role, null, mode, availableSize);
            case SizeKeyword.Auto when role is SizeRole.Minimum:
                return _borderPadding.InlineSum;
            case SizeKeyword.Auto:
            case SizeKeyword.None:
                return LayoutUnit.Indefinite;
            case SizeKeyword.Stretch:
                return available.IsIndefinite
                    ? available
                    : Stretch(available);
            case SizeKeyword.Content:
            case SizeKeyword.MaxContent:
                return _measure(ContentSizeKind.Content).Sizes.Maximum;
            case SizeKeyword.MinContent:
                return _measure(ContentSizeKind.Content).Sizes.Minimum;
            case SizeKeyword.MinIntrinsic:
                return _measure(ContentSizeKind.Intrinsic).Sizes.Minimum;
            case SizeKeyword.FitContent:
                return available.IsIndefinite
                    ? FitContent(role, mode)
                    : FitContent(available);
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word is not defined.");
        }
    }

    private LayoutUnit Stretch(LayoutUnit available)
    {
        var margins = BoxEdges.ComputeOwnMargins(_space, _style);
        if (!_space.IgnoredMarginsForStretch.HasFlag(LogicalSides.InlineStart))
        {
            available -= margins.InlineStart;
        }

        if (!_space.IgnoredMarginsForStretch.HasFlag(LogicalSides.InlineEnd))
        {
            available -= margins.InlineEnd;
        }

        return LayoutUnit.Max(_borderPadding.InlineSum, available);
    }

    private LayoutUnit FitContent(LayoutUnit available)
    {
        var margins = BoxEdges.ComputeOwnMargins(_space, _style);
        return _measure(ContentSizeKind.Content).Sizes.ShrinkToFit((available - margins.InlineSum).ClampNegativeToZero());
    }

    private LayoutUnit FitContent(SizeRole role, FitContentMode mode)
    {
        switch (mode)
        {
            case FitContentMode.Normal when role is SizeRole.Main:
                return LayoutUnit.Indefinite;
            case FitContentMode.Normal:
                var sizes = _measure(ContentSizeKind.Content).Sizes;
                return role is SizeRole.Minimum
                    ? sizes.Minimum
                    : sizes.Maximum;
            case FitContentMode.MinimumContribution:
                return _measure(ContentSizeKind.Content).Sizes.Minimum;
            case FitContentMode.MaximumContribution:
                return _measure(ContentSizeKind.Content).Sizes.Maximum;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode), mode, "The mode is not defined.");
        }
    }
}
