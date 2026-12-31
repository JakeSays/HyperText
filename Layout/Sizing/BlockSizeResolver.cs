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

// Turns the properties for the size across the lines, such as "height", into the size of a box
// including its borders and paddings.
internal readonly struct BlockSizeResolver
{
    private readonly ConstraintSpace _space;
    private readonly ComputedStyle _style;
    private readonly BoxStrut _borderPadding;

    // The size of the content, or an indefinite size before the layout of the content.
    private readonly BlockContentSize _content;
    private readonly LayoutUnit _availableSize;
    private readonly LayoutUnit _percentageBase;

    // The size with border and padding that "auto" stands for, or null if a word replaces it.
    private readonly LayoutUnit? _autoSize;

    public BlockSizeResolver(
        ConstraintSpace space,
        ComputedStyle style,
        BoxStrut borderPadding,
        BlockContentSize content,
        LayoutUnit? availableSize = null,
        LayoutUnit? percentageBase = null,
        LayoutUnit? autoSize = null)
    {
        _autoSize = autoSize;
        _space = space;
        _style = style;
        _borderPadding = borderPadding;
        _content = content;
        _availableSize = availableSize ?? space.AvailableSize.Block;
        _percentageBase = percentageBase ?? space.PercentageSize.Block;
    }

    // The sizes before the layout of the content
    public BlockSizeResolver(ConstraintSpace space, ComputedStyle style, BoxStrut borderPadding, LayoutUnit? availableSize = null)
        : this(space, style, borderPadding, new BlockContentSize(LayoutUnit.Indefinite, LayoutUnit.Indefinite), availableSize)
    {
    }

    public LayoutUnit ResolveMinimum(SizeKeyword? autoKeyword = null)
    {
        var size = Resolve(_style.LogicalMinHeight, SizeRole.Minimum, autoKeyword);
        return size.IsIndefinite
            ? _borderPadding.BlockSum
            : size;
    }

    public LayoutUnit ResolveMaximum()
    {
        var size = Resolve(_style.LogicalMaxHeight, SizeRole.Maximum, null);
        return size.IsIndefinite
            ? LayoutUnit.Maximum
            : size;
    }

    public LayoutUnit ResolveMain(StyleLength length, SizeKeyword? autoKeyword)
    {
        return Resolve(length, SizeRole.Main, autoKeyword);
    }

    private LayoutUnit Resolve(StyleLength length, SizeRole role, SizeKeyword? autoKeyword)
    {
        var keyword = SizeKeywords.Find(length);
        if (length.IsKeyword)
        {
            return ResolveKeyword(keyword!.Value, role, autoKeyword);
        }

        // A percentage of an unknown height has the same effect as the initial value of the
        // property.
        var percentageBase = _percentageBase;
        if (length.HasPercentage && percentageBase.IsIndefinite)
        {
            switch (role)
            {
                case SizeRole.Minimum:
                    percentageBase = LayoutUnit.Zero;
                    break;
                case SizeRole.Main:
                    return _content.Measure(ContentSizeKind.Content);
                case SizeRole.Maximum:
                    return LayoutUnit.Indefinite;
                default:
                    throw new ArgumentOutOfRangeException(nameof(role), role, "The role is not defined.");
            }
        }

        LayoutUnit size;
        if (length.IsSizeCalculation)
        {
            var contentSize = LayoutUnit.Zero;
            if (keyword is { } basis)
            {
                contentSize = ResolveKeyword(basis, role, autoKeyword);
                if (contentSize.IsIndefinite)
                {
                    return LayoutUnit.Indefinite;
                }

                if (!_style.IsBorderBox)
                {
                    contentSize -= _borderPadding.BlockSum;
                }
            }

            size = length.ToLayoutUnit(percentageBase, contentSize);
        }
        else
        {
            size = length.ToLayoutUnit(percentageBase);
        }

        return _style.IsBorderBox
            ? LayoutUnit.Max(_borderPadding.BlockSum, size)
            : size + _borderPadding.BlockSum;
    }

    private LayoutUnit ResolveKeyword(SizeKeyword keyword, SizeRole role, SizeKeyword? autoKeyword)
    {
        switch (keyword)
        {
            case SizeKeyword.Auto when _autoSize is { } size:
                return size;
            case SizeKeyword.Auto when autoKeyword is { } replacement and not SizeKeyword.Auto:
                return ResolveKeyword(replacement, role, null);
            case SizeKeyword.Auto when role is SizeRole.Minimum:
                return _borderPadding.BlockSum;
            case SizeKeyword.Auto:
            case SizeKeyword.None:
                return LayoutUnit.Indefinite;
            case SizeKeyword.Stretch:
                if (!_availableSize.IsIndefinite)
                {
                    return Stretch();
                }

                return role is SizeRole.Main
                    ? _content.Measure(ContentSizeKind.Content)
                    : LayoutUnit.Indefinite;
            case SizeKeyword.Content:
            case SizeKeyword.MinContent:
            case SizeKeyword.MaxContent:
            case SizeKeyword.FitContent:
                return _content.Measure(ContentSizeKind.Content);
            case SizeKeyword.MinIntrinsic:
                return _content.Measure(ContentSizeKind.Intrinsic);
            default:
                throw new ArgumentOutOfRangeException(nameof(keyword), keyword, "The word is not defined.");
        }
    }

    private LayoutUnit Stretch()
    {
        var available = _availableSize;
        var margins = BoxEdges.ComputeOwnMargins(_space, _style);
        if (!_space.IgnoredMarginsForStretch.HasFlag(LogicalSides.BlockStart))
        {
            available -= margins.BlockStart;
        }

        if (!_space.IgnoredMarginsForStretch.HasFlag(LogicalSides.BlockEnd))
        {
            available -= margins.BlockEnd;
        }

        return LayoutUnit.Max(_borderPadding.BlockSum, available);
    }
}
