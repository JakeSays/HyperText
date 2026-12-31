// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Blocks;

// Finds the place where an absolute box would be if it was not absolute.
internal static class StaticPositions
{
    // The start of a line that would contain the box
    public static LayoutUnit GetLineOffset(ComputedStyle style, FlowOffset origin, ExclusionSpace exclusionSpace, LayoutUnit availableSize)
    {
        var isRightToLeft = style.Direction.IsRightToLeft;
        var opportunity = exclusionSpace.FindOpportunity(origin, availableSize, isRightToLeft, LayoutUnit.Zero).Rect;
        var lineOffset = BoxEdges.GetLineOffset(style.Text.TextAlign, isRightToLeft, opportunity.InlineSize);
        var offset = isRightToLeft
            ? availableSize - (opportunity.LineEnd - origin.Line) + opportunity.InlineSize - lineOffset
            : opportunity.LineStart - origin.Line + lineOffset;
        var indent = style.TextIndent;
        return indent.IsHanging
            ? offset
            : offset + indent.Length.ToLayoutUnit(availableSize);
    }

    // Which side of the box is at the position. The container is null if its alignment does not
    // count.
    public static StaticEdge FindInlineEdge(ComputedStyle style, ComputedStyle? container, CssWritingDirection direction, bool isSwapped = false)
    {
        var position = style.ResolveJustifySelf(container, CssValueKeyword.Start).Position;
        var edge = position switch
        {
            CssValueKeyword.End or CssValueKeyword.FlowEnd or CssValueKeyword.Last or CssValueKeyword.Right => StaticEdge.End,
            CssValueKeyword.Center => StaticEdge.Center,
            CssValueKeyword.Baseline or
            CssValueKeyword.FlowStart or
            CssValueKeyword.Left or
            CssValueKeyword.Start or
            CssValueKeyword.Stretch => StaticEdge.Start,
            CssValueKeyword.SelfStart => FindOwnEdge(style, direction, LogicalSides.InlineEnd, StaticEdge.Start, StaticEdge.End),
            CssValueKeyword.SelfEnd => FindOwnEdge(style, direction, LogicalSides.InlineEnd, StaticEdge.End, StaticEdge.Start),
            _ => throw new InvalidOperationException($"The position '{position}' is not defined."),
        };
        if (!isSwapped || position is CssValueKeyword.SelfStart or CssValueKeyword.SelfEnd)
        {
            return edge;
        }

        return edge switch
        {
            StaticEdge.Start => StaticEdge.End,
            StaticEdge.Center => StaticEdge.Center,
            StaticEdge.End => StaticEdge.Start,
            _ => throw new InvalidOperationException("The edge is not defined."),
        };
    }

    public static StaticEdge FindBlockEdge(ComputedStyle style, ComputedStyle? container, CssWritingDirection direction)
    {
        var position = style.ResolveAlignSelf(container, CssValueKeyword.Start).Position;
        return position switch
        {
            CssValueKeyword.End or CssValueKeyword.FlowEnd or CssValueKeyword.Last => StaticEdge.End,
            CssValueKeyword.Center => StaticEdge.Center,
            CssValueKeyword.Baseline or CssValueKeyword.FlowStart or CssValueKeyword.Start or CssValueKeyword.Stretch => StaticEdge.Start,
            CssValueKeyword.SelfStart => FindOwnEdge(style, direction, LogicalSides.BlockEnd, StaticEdge.Start, StaticEdge.End),
            CssValueKeyword.SelfEnd => FindOwnEdge(style, direction, LogicalSides.BlockEnd, StaticEdge.End, StaticEdge.Start),
            _ => throw new InvalidOperationException($"The position '{position}' is not defined."),
        };
    }

    // The words "self-start" and "self-end" relate to the direction of the box itself.
    private static StaticEdge FindOwnEdge(
        ComputedStyle style,
        CssWritingDirection direction,
        LogicalSides endSide,
        StaticEdge edge,
        StaticEdge oppositeEdge)
    {
        var sides = style.Direction.ToLogical(LogicalSides.InlineStart | LogicalSides.BlockStart, direction);
        return sides.HasFlag(endSide)
            ? oppositeEdge
            : edge;
    }
}
