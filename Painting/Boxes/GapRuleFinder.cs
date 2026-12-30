// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Styles;
using HyperText.Style.Values;

namespace HyperText.Painting.Boxes;

// Finds the places of the rules between the columns or the rows of a box. A rule goes from one crossing to another one. See
// https://drafts.csswg.org/css-gaps-1/#determine-pairs-of-gap-decoration-endpoints.
internal sealed class GapRuleFinder
{
    private readonly BoxFragment _box;
    private readonly GapGeometry _gaps;
    private readonly GridAxis _axis;
    private readonly GapRuleStyle _style;

    // The rules in the other direction
    private readonly GapRuleStyle _crossingStyle;

    // The crossings of the current gap
    private readonly List<GapCrossing> _crossings = [];
    private readonly List<GapRule> _rules = [];

    private GapRuleFinder(BoxFragment box, GapGeometry gaps, GridAxis axis)
    {
        _box = box;
        _gaps = gaps;
        _axis = axis;
        _style = new GapRuleStyle(box, axis, gaps);
        _crossingStyle = new GapRuleStyle(box, axis.Opposite, gaps);
    }

    public static List<GapRule> Find(BoxFragment box, GapGeometry gaps, GridAxis axis)
    {
        var finder = new GapRuleFinder(box, gaps, axis);
        for (var i = 0; i < gaps.GetCount(axis); i++)
        {
            if (gaps.CanHaveRule(axis, i))
            {
                finder.AddRules(i);
            }
        }

        return finder._rules;
    }

    // An area in the box that contains all rules
    public static PhysicalRect FindBounds(BoxFragment box, GapGeometry gaps)
    {
        var columns = new GapRuleStyle(box, GridAxis.Columns, gaps);
        var rows = new GapRuleStyle(box, GridAxis.Rows, gaps);
        var inlineOutset = (columns.FindLargestWidth() / 2) + rows.FindLargestOutset(gaps.GetCrossingSize(GridAxis.Rows));
        var blockOutset = (rows.FindLargestWidth() / 2) + columns.FindLargestOutset(gaps.GetCrossingSize(GridAxis.Columns));
        var content = gaps.Content;
        var rect = new LogicalRect(
            new LogicalOffset(content.Offset.Inline - inlineOutset, content.Offset.Block - blockOutset),
            new LogicalSize(content.Size.Inline + (inlineOutset * 2), content.Size.Block + (blockOutset * 2)));
        return box.Style.Direction.ToPhysical(rect, box.Size);
    }

    private static bool IsVisible(GapState state, CssValueKeyword visibility)
    {
        return visibility switch
        {
            CssValueKeyword.All => true,
            CssValueKeyword.Around => state is not GapState.Empty,
            CssValueKeyword.Between => (state & GapState.Empty) is GapState.None,
            _ => throw new ArgumentOutOfRangeException(nameof(visibility), visibility, "The visibility is not defined."),
        };
    }

    private void AddRules(int gap)
    {
        var index = _gaps.GetValueIndex(_axis, gap);
        var width = _style.GetWidth(index);
        var lineStyle = _style.GetLineStyle(index);
        var color = _style.GetColor(index);
        if (width.IsZero || lineStyle is CssValueKeyword.None or CssValueKeyword.Hidden || color.IsTransparent)
        {
            return;
        }

        _crossings.Clear();
        _gaps.FindCrossings(_axis, gap, _crossings);
        var last = _crossings.Count - 1;
        var start = 0;
        while (true)
        {
            while (start < last && !CanStart(_crossings[start]))
            {
                start++;
            }

            if (start == last)
            {
                return;
            }

            var end = start + 1;
            while (end < last && Continues(gap, end))
            {
                end++;
            }

            var rect = CreateRect(gap, start, end, width);
            _rules.Add(new GapRule(rect, FindSide(), lineStyle, color));
            start = end;
        }
    }

    private bool CanStart(GapCrossing crossing)
    {
        // The other rule ends at the start of a window, and the next one starts at its end.
        if (crossing.Window is not GapWindow.None)
        {
            return crossing.Window is GapWindow.End;
        }

        return IsVisible(crossing.State, _style.Visibility) && (_style.Break is CssValueKeyword.None || crossing.State is not GapState.Blocked);
    }

    // Whether a rule goes on after a crossing.
    private bool Continues(int gap, int crossingIndex)
    {
        var crossing = _crossings[crossingIndex];
        if (!IsVisible(crossing.State, _style.Visibility))
        {
            return false;
        }

        switch (_style.Break)
        {
            case CssValueKeyword.None:
                return true;
            case CssValueKeyword.Normal:
                return crossing.State is not GapState.Blocked;
            case CssValueKeyword.Intersection:
                if (crossing.Window is not GapWindow.None)
                {
                    return crossing.Window is GapWindow.End;
                }

                // Between two items that cover the other gap, nothing crosses the rule.
                return crossing.State is not GapState.Blocked
                    && _gaps.GetState(_axis.Opposite, crossingIndex - 1, gap) is GapState.Blocked
                    && _gaps.GetState(_axis.Opposite, crossingIndex - 1, gap + 1) is GapState.Blocked;
            default:
                throw new InvalidOperationException($"The value '{_style.Break}' for the end of a rule is not defined.");
        }
    }

    private PhysicalRect CreateRect(int gap, int start, int end, LayoutUnit width)
    {
        var startCrossing = _crossings[start];
        var endCrossing = _crossings[end];
        var startCap = IsCap(gap, start);
        var endCap = IsCap(gap, end);
        var startValue = startCap
            ? _style.CapStart
            : _style.JunctionStart;
        var endValue = endCap
            ? _style.CapEnd
            : _style.JunctionEnd;
        var startInset = GetInset(startValue, startCrossing, startCap);
        var endInset = GetInset(endValue, endCrossing, endCap);
        var ruleStart = startCrossing.Offset + (startCrossing.Size / 2) + startInset;
        var ruleSize = endCrossing.Offset - ruleStart - ((endCrossing.Size / 2) + endInset);
        var acrossStart = _gaps.GetCenter(_axis, gap) - (width / 2);
        var rect = _axis is GridAxis.Columns
            ? new LogicalRect(new LogicalOffset(acrossStart, ruleStart), new LogicalSize(width, ruleSize))
            : new LogicalRect(new LogicalOffset(ruleStart, acrossStart), new LogicalSize(ruleSize, width));
        return _box.Style.Direction.ToPhysical(rect, _box.Size);
    }

    // Whether a rule ends at the edge of the content, or at a crossing where the rule in the other direction is missing.
    private bool IsCap(int gap, int crossingIndex)
    {
        if (_crossings[crossingIndex].IsEdge)
        {
            return true;
        }

        return _style.Visibility is CssValueKeyword.Between
            && !HasCrossingRule(crossingIndex - 1, gap)
            && !HasCrossingRule(crossingIndex - 1, gap + 1);
    }

    private bool HasCrossingRule(int crossingGap, int part)
    {
        var state = _gaps.GetState(_axis.Opposite, crossingGap, part);
        return state is not GapState.Blocked && IsVisible(state, _crossingStyle.Visibility);
    }

    // The distance between the end of a rule and the gap that crosses it. With "overlap-join", the rule ends at the far side of the
    // rule in that gap.
    private LayoutUnit GetInset(StyleLength inset, GapCrossing crossing, bool isCap)
    {
        if (!inset.IsKeyword)
        {
            return inset.ToLayoutUnit(crossing.PercentageBase);
        }

        if (isCap)
        {
            return LayoutUnit.Zero;
        }

        var crossingWidth = crossing.CrossingGap is { } gap
            ? _crossingStyle.GetCrossingWidth(gap)
            : LayoutUnit.Zero;
        return -(crossing.PercentageBase / 2) - (crossingWidth / 2);
    }

    // The start of the columns or of the rows
    private BoxSide FindSide()
    {
        var direction = _box.Style.Direction;
        var isReversed = _axis is GridAxis.Columns
            ? direction.HasReversedLines
            : direction.HasReversedBlocks;
        if (direction.IsHorizontal == _axis is GridAxis.Columns)
        {
            return isReversed
                ? BoxSide.Right
                : BoxSide.Left;
        }

        return isReversed
            ? BoxSide.Bottom
            : BoxSide.Top;
    }
}
