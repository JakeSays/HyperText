// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// A child of a flexbox during the layout. The "main" size is along the line, and the "cross" size
// the other one.
internal sealed class FlexItem
{
    private readonly FlexItemMeasurer _measurer;
    private readonly LayoutUnit _borderPadding;

    public LayoutBox Box { get; }

    public float Grow { get; }

    public float Shrink { get; }

    // The size before the distribution of the free space. It does not contain the border and the
    // padding.
    public LayoutUnit BaseSize { get; }

    // The base size within the limits of the style
    public LayoutUnit HypotheticalSize { get; }

    public MinMaxSizes Limits { get; }

    // The largest width of the content. Only the measurement of a flexbox with several columns
    // needs it.
    public LayoutUnit? MaximumContribution { get; }

    // Automatic margins are zero.
    public FlexEdges Margins { get; }

    public int AutoMarginCount { get; }

    // One of the words of "align-self"
    public CssValueKeyword Alignment { get; }

    // The direction of the lines for the comparison of baselines
    public CssWritingDirection BaselineDirection { get; }

    // Items whose baselines count from the other side of the line are a group of their own.
    public bool IsInMajorBaselineGroup { get; }

    // Whether percentages in the item do not have a height to relate to.
    public bool IsInitialBlockSizeIndefinite { get; }

    // Whether the base size depends on the content.
    public bool HasContentBasis { get; }

    // Whether the sizes are wrong now, because of scroll bars that were not there before.
    public bool HasNewScrollbars => _measurer.HasNewScrollbars;

    // The share of the free space that remains for this item and those before it.
    public double FreeSpaceFraction { get; set; }

    public FlexItemState State { get; set; }

    public LayoutUnit FlexedSize { get; set; }

    public bool HasBaselineAlignment => Alignment is CssValueKeyword.Baseline or CssValueKeyword.Last;

    public LayoutUnit HypotheticalMarginBoxSize => HypotheticalSize + _borderPadding + Margins.MainSum;

    public LayoutUnit BaseMarginBoxSize => BaseSize + _borderPadding + Margins.MainSum;

    public LayoutUnit BaseBorderBoxSize => BaseSize + _borderPadding;

    public LayoutUnit HypotheticalBorderBoxSize => HypotheticalSize + _borderPadding;

    public LayoutUnit FlexedBorderBoxSize => FlexedSize + _borderPadding;

    public LayoutUnit FlexedMarginBoxSize => FlexedSize + _borderPadding + Margins.MainSum;

    public FlexItem(
        LayoutBox box,
        FlexStyle style,
        CssValueKeyword alignment,
        FlexItemMeasurer measurer,
        LayoutUnit baseSize,
        MinMaxSizes limits,
        FlexEdges margins,
        LayoutUnit? maximumContribution,
        bool isInitialBlockSizeIndefinite,
        CssWritingDirection containerDirection)
    {
        _measurer = measurer;
        Box = box;
        Grow = style.GetGrow(box.Style);
        Shrink = style.GetShrink(box.Style);
        BaseSize = baseSize;
        Limits = limits;
        HypotheticalSize = limits.Clamp(baseSize);
        FlexedSize = HypotheticalSize;
        _borderPadding = measurer.MainBorderPadding;
        Margins = margins;
        MaximumContribution = maximumContribution;
        Alignment = alignment;
        IsInitialBlockSizeIndefinite = isInitialBlockSizeIndefinite;
        HasContentBasis = measurer.HasContentBasis;
        AutoMarginCount = CountAutoMargins(box, style.IsHorizontal);
        var baselineMode = Baselines.FindWritingMode(containerDirection, box.Style.Text.WritingMode, !style.IsColumn);
        BaselineDirection = new CssWritingDirection(baselineMode, false);
        IsInMajorBaselineGroup = (Baselines.IsInMajorGroup(containerDirection, baselineMode, !style.IsColumn)
            != (alignment is CssValueKeyword.Last))
            != style.IsWrapReversed;
    }

    private static int CountAutoMargins(LayoutBox box, bool isHorizontal)
    {
        var edge = box.Style.Edge;
        var start = isHorizontal
            ? edge.MarginLeft
            : edge.MarginTop;
        var end = isHorizontal
            ? edge.MarginRight
            : edge.MarginBottom;
        var count = 0;
        if (start.IsAuto)
        {
            count++;
        }

        if (end.IsAuto)
        {
            count++;
        }

        return count;
    }
}
