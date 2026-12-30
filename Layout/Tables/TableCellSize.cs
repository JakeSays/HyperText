// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Dom;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Tables;

// How wide a cell can be.
internal readonly struct TableCellSize
{
    public LayoutUnit Minimum { get; }

    public LayoutUnit Maximum { get; }

    public float? Percentage { get; }

    // The borders and paddings, if the percentage does not contain them.
    public LayoutUnit PercentageEdges { get; }

    // Whether the style defines a width in pixels.
    public bool IsConstrained { get; }

    private TableCellSize(LayoutUnit minimum, LayoutUnit maximum, float? percentage, LayoutUnit percentageEdges, bool isConstrained)
    {
        Minimum = minimum;
        Maximum = maximum;
        Percentage = percentage;
        PercentageEdges = percentageEdges;
        IsConstrained = isConstrained;
    }

    public static TableCellSize Measure(LayoutTableCell cell, ComputedStyle tableStyle, bool isFixedLayout, BoxStrut borders)
    {
        var style = cell.Style;
        var direction = tableStyle.Direction;
        var isParallel = direction.IsParallelTo(style.Direction);
        var padding = direction.ToLogical(style.Direction.ToPhysical(BoxEdges.ComputePadding(style, LayoutUnit.Zero)));
        var edges = (borders + padding).InlineSum;
        var styledSize = TableStyledSize.Create(style, isParallel, edges);
        MinMaxSizes? contentSizes = null;
        var minimum = LayoutUnit.Zero;
        if (!isFixedLayout)
        {
            minimum = LayoutUnit.Max(MeasureContent().Minimum, styledSize.Minimum ?? LayoutUnit.Zero);
            var hasNoWrap = cell.Source is Element element && cell.PseudoElement is null && element.HasAttribute("nowrap");
            if (styledSize.Size is { } size && hasNoWrap && cell.Tree.IsQuirksMode)
            {
                minimum = LayoutUnit.Max(minimum, size);
            }
        }

        var maximum = styledSize.Size ?? MeasureContent().Maximum;
        if (styledSize.Maximum is { } limit)
        {
            maximum = LayoutUnit.Min(maximum, limit);
            minimum = LayoutUnit.Min(minimum, limit);
        }

        var percentageEdges = isFixedLayout && styledSize.Percentage is not null && !style.IsBorderBox
            ? edges
            : LayoutUnit.Zero;
        return new TableCellSize(minimum, LayoutUnit.Max(minimum, maximum), styledSize.Percentage, percentageEdges, styledSize.Size is not null);

        MinMaxSizes MeasureContent()
        {
            contentSizes ??= MeasureCell(cell, tableStyle, borders);
            return contentSizes.Value;
        }
    }

    // Finds a size for both cells, because they are in the same column.
    public TableCellSize Encompass(TableCellSize other)
    {
        var minimum = LayoutUnit.Max(Minimum, other.Minimum);
        LayoutUnit maximum;
        if (IsConstrained == other.IsConstrained)
        {
            maximum = LayoutUnit.Max(Maximum, other.Maximum);
        }
        else
        {
            // A width in the style wins against the width of the longest line.
            maximum = IsConstrained
                ? LayoutUnit.Max(Maximum, other.Minimum)
                : LayoutUnit.Max(minimum, other.Maximum);
        }

        var hasLargerPercentage = other.Percentage is not null && !(other.Percentage <= Percentage);
        var source = hasLargerPercentage
            ? other
            : this;
        return new TableCellSize(minimum, maximum, source.Percentage, source.PercentageEdges, IsConstrained || other.IsConstrained);
    }

    private static MinMaxSizes MeasureCell(LayoutTableCell cell, ComputedStyle tableStyle, BoxStrut borders)
    {
        var builder = ConstraintSpaceBuilder.CreateForCell(tableStyle, cell, true);
        builder.AvailableSize = new LogicalSize(LayoutUnit.Indefinite, LayoutUnit.Indefinite);
        var space = builder.Build();
        var ownBorders = cell.Style.Direction.ToLogical(tableStyle.Direction.ToPhysical(borders));
        space.TableCell = new TableCellConstraints(ownBorders, 0, null, false, false, false, false);
        return cell.ComputeMinMaxSizes(tableStyle.Direction, ContentSizeKind.Intrinsic, space).Sizes;
    }
}
