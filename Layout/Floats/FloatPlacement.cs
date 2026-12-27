// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;

namespace Std.Html.Layout.Floats;

// Lays out a floating box and finds the first place that is large enough for it.
internal static class FloatPlacement
{
    // The size of the box including its margins, without a place
    public static LayoutUnit MeasureInlineSize(
        LayoutBox box,
        LayoutBox container,
        CssWritingDirection direction,
        LogicalSize availableSize,
        LogicalSize percentageSize)
    {
        var result = Layout(box, container, availableSize, percentageSize);
        var margins = BoxEdges.ComputeMargins(box.Style, percentageSize.Inline, direction);
        return (result.Fragment.GetSize(direction).Inline + margins.InlineSum).ClampNegativeToZero();
    }

    // The origin is the position of the content that precedes the box. The exclusion space then also contains the box.
    public static PlacedFloat Place(
        LayoutBox box,
        LayoutBox container,
        CssWritingDirection direction,
        FlowOffset origin,
        LogicalSize availableSize,
        LogicalSize percentageSize,
        ref ExclusionSpace exclusionSpace)
    {
        var result = Layout(box, container, availableSize, percentageSize);
        var margins = BoxEdges.ComputeMargins(box.Style, percentageSize.Inline, direction);
        var size = result.Fragment.GetSize(direction);

        // A floating box is never higher than an earlier one.
        var isRightToLeft = direction.IsRightToLeft;
        origin.Block = LayoutUnit.Max(origin.Block, exclusionSpace.LastFloatStart);
        origin = origin.MoveBelow(exclusionSpace.GetClearance(box.Style.GetClearSides(isRightToLeft)));
        var outerSize = size.Inline + margins.InlineSum;
        var opportunity = exclusionSpace.FindOpportunity(origin, availableSize.Inline, isRightToLeft, outerSize);
        var side = box.Style.GetFloatSide(isRightToLeft);
        var start = opportunity.Start;
        if (side is FloatSide.Right)
        {
            start.Line += opportunity.InlineSize - outerSize;
        }

        var end = new FlowOffset(
            start.Line + outerSize.ClampNegativeToZero(),
            start.Block + (size.Block + margins.BlockSum).ClampNegativeToZero());
        exclusionSpace = exclusionSpace.Add(new ExclusionArea(new FlowRect(start, end), side));
        var offset = new FlowOffset(start.Line + margins.GetLineLeft(isRightToLeft), start.Block + margins.BlockStart);
        return new PlacedFloat(result, offset);
    }

    private static LayoutResult Layout(LayoutBox box, LayoutBox container, LogicalSize availableSize, LogicalSize percentageSize)
    {
        var builder = new ConstraintSpaceBuilder(container.Style, box.Style, box.Tree, true)
        {
            AvailableSize = availableSize,
            PercentageSize = percentageSize,
        };
        return box.Layout(builder.Build());
    }
}
