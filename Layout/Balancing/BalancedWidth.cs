// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;

namespace HyperText.Layout.Balancing;

// Finds the smallest width with which a paragraph still has the same number of lines. The lines
// then have about the same length. This is the way for content that the other algorithm does not
// support, such as a line that is too long for the available width.
internal sealed class BalancedWidth
{
    private readonly InlineContent _content;
    private readonly ConstraintSpace _space;

    // The result of the last attempt
    private int _lineCount;
    private LayoutUnit _sum;
    private LineContinuation? _next;

    private BalancedWidth(InlineContent content, ConstraintSpace space)
    {
        _content = content;
        _space = space;
    }

    // Returns null if the paragraph has a single line or too many of them, or if this is not
    // possible.
    public static LayoutUnit? Find(InlineContent content, ConstraintSpace space, LayoutUnit availableWidth)
    {
        return new BalancedWidth(content, space).Find(availableWidth);
    }

    private LayoutUnit? Find(LayoutUnit availableWidth)
    {
        const int MaximumLineCount = LineBalancer.MaximumBalancedLineCount;
        if (_space.RemainingLines is > 0 and <= MaximumLineCount and var remainingLines)
        {
            if (remainingLines == 1 || CreateLines(availableWidth, remainingLines, null) is null)
            {
                return null;
            }
        }
        else if (EstimateLineCount(availableWidth) > MaximumLineCount * 2 || CreateLines(availableWidth, MaximumLineCount, null) is not true)
        {
            return null;
        }

        var lineCount = _lineCount;
        var end = _next;
        if (lineCount <= 1)
        {
            return null;
        }

        // Usually, no width below the average one is enough.
        const float Tolerance = 0.8f;
        var lower = LayoutUnit.Round((_sum / lineCount).ToSingle() * Tolerance);
        var upper = availableWidth;
        var precision = LayoutUnit.Ceiling(_content.Block.Style.EffectiveZoom);
        while (lower + precision < upper)
        {
            var middle = (upper + lower) / 2;
            if (CreateLines(middle, lineCount, end) is true)
            {
                upper = middle;
            }
            else
            {
                lower = middle;
            }
        }

        return upper;
    }

    // A long text would need much time, so the search does not even start.
    private int EstimateLineCount(LayoutUnit availableWidth)
    {
        var spaceWidth = _content.Fonts.GetMetrics(_content.Block.Style).SpaceWidth;
        if (spaceWidth <= 0)
        {
            return 0;
        }

        var characterCount = float.ConvertToInteger<int>(availableWidth.ToSingle() / spaceWidth);
        return characterCount <= 0
            ? int.MaxValue
            : (int)Math.Min(((long)_content.Text.Length + characterCount - 1) / characterCount, int.MaxValue);
    }

    // Returns true if the text up to the given end has at most this number of lines, or null if the
    // content is not suitable.
    private bool? CreateLines(LayoutUnit width, int maximumCount, LineContinuation? end)
    {
        _lineCount = 0;
        _sum = LayoutUnit.Zero;
        _next = null;
        while (true)
        {
            var breaker = new LineBreaker(
                _content,
                LineBreakMode.Content,
                _space,
                new LineOpportunity(width),
                LeadingFloats.None,
                _next,
                ExclusionSpace.Empty);
            var line = breaker.NextLine();
            if (!breaker.AllowsBalancing)
            {
                return null;
            }

            _next = line.Next;
            _sum += line.Width;
            _lineCount++;
            if (_next is null || (end is not null && _next.Position.IsAtOrAfter(end.Position)))
            {
                return true;
            }

            if (_lineCount == maximumCount)
            {
                return false;
            }
        }
    }
}
