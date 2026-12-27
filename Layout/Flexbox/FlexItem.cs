// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Flexbox;

// A child of a flexbox during the layout. The "main" size is the one along the line, and the "cross" size the other one.
internal sealed class FlexItem
{
    private readonly LayoutUnit _borderPadding;

    public LayoutBox Box { get; }

    public float Grow { get; }

    public float Shrink { get; }

    // The size before the distribution of the free space. It does not contain the border and the padding.
    public LayoutUnit BaseSize { get; }

    // The base size within the limits of the style
    public LayoutUnit HypotheticalSize { get; }

    public MinMaxSizes Limits { get; }

    // The largest width of the content. Only the measurement of a flexbox with several columns needs it.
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
        LayoutUnit baseSize,
        MinMaxSizes limits,
        LayoutUnit borderPadding,
        FlexEdges margins,
        LayoutUnit? maximumContribution,
        bool isInitialBlockSizeIndefinite,
        bool hasContentBasis,
        CssWritingDirection containerDirection)
    {
        Box = box;
        Grow = style.GetGrow(box.Style);
        Shrink = style.GetShrink(box.Style);
        BaseSize = baseSize;
        Limits = limits;
        HypotheticalSize = limits.Clamp(baseSize);
        FlexedSize = HypotheticalSize;
        _borderPadding = borderPadding;
        Margins = margins;
        MaximumContribution = maximumContribution;
        Alignment = alignment;
        IsInitialBlockSizeIndefinite = isInitialBlockSizeIndefinite;
        HasContentBasis = hasContentBasis;
        AutoMarginCount = CountAutoMargins(box, style.IsHorizontal);
        BaselineDirection = new CssWritingDirection(FindBaselineMode(containerDirection, box.Style.Text.WritingMode, !style.IsColumn), false);
        IsInMajorBaselineGroup = FindBaselineGroup(containerDirection, BaselineDirection.WritingMode, !style.IsColumn)
            != (alignment is CssValueKeyword.Last)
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

    // Baselines are only comparable if they run along the line of the flexbox.
    private static CssValueKeyword FindBaselineMode(CssWritingDirection container, CssValueKeyword mode, bool isRow)
    {
        var isParallel = container.IsParallelTo(new CssWritingDirection(mode, false));
        if (isRow)
        {
            return isParallel
                ? mode
                : container.WritingMode;
        }

        if (!isParallel)
        {
            return mode;
        }

        if (mode is not CssValueKeyword.HorizontalTb)
        {
            return CssValueKeyword.HorizontalTb;
        }

        return container.IsRightToLeft
            ? CssValueKeyword.VerticalRl
            : CssValueKeyword.VerticalLr;
    }

    private static bool FindBaselineGroup(CssWritingDirection container, CssValueKeyword baselineMode, bool isRow)
    {
        return isRow
            ? baselineMode == container.WritingMode
            : baselineMode is (CssValueKeyword.VerticalRl or CssValueKeyword.SidewaysRl) == container.IsRightToLeft;
    }
}
