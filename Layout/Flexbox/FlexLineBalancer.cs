// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// Finds the lines of a flexbox with the smallest sum of the squares of their free space, for
// "flex-wrap: balance". This is the line breaking of Knuth and Plass.
//
// The score of an item is the best result for all items up to this one, if a line ends after it.
// The search for it starts with the longest possible line, because this one has the smallest score
// of its own. It ends as soon as the score of the line alone is worse than the best result.
internal sealed class FlexLineBalancer
{
    private const ulong Infinity = ulong.MaxValue;

    private readonly ulong _gap;

    // The sum of the sizes of all items up to each one. Each contains the gap after the item.
    private readonly ulong[] _sums;
    private readonly ItemScore[] _scores;
    private ulong _lineSize;

    private FlexLineBalancer(List<FlexItem> items, LayoutUnit lineSize, LayoutUnit gap)
    {
        _gap = ToNumber(gap);
        _lineSize = ToNumber(lineSize);
        _sums = new ulong[items.Count];
        _scores = new ItemScore[items.Count];
        ulong sum = 0;
        for (var i = 0; i < _sums.Length; i++)
        {
            // The search relies on sums that never become smaller, which a negative margin could
            // cause.
            sum += ToNumber(items[i].HypotheticalMarginBoxSize.ClampNegativeToZero() + gap);
            _sums[i] = sum;
            _scores[i] = new ItemScore();
        }
    }

    // The number of items in each line
    public static List<int> FindItemCounts(List<FlexItem> items, LayoutUnit lineSize, LayoutUnit gap, int minimumLineCount)
    {
        var balancer = new FlexLineBalancer(items, lineSize, gap);
        if (balancer.CountLines(balancer._lineSize) < minimumLineCount)
        {
            balancer.EnsureLineCount(minimumLineCount);
        }

        balancer.FindLongestLines();
        balancer.FindScore(items.Count - 1, Infinity);
        var counts = new List<int>();
        int? last = items.Count - 1;
        while (last is { } index)
        {
            var previous = balancer._scores[index].BestBreak;
            counts.Add(index - (previous ?? -1));
            last = previous;
        }

        counts.Reverse();
        return counts;
    }

    private static ulong ToNumber(LayoutUnit size)
    {
        return (ulong)Math.Max(size.RawValue, 0);
    }

    // Unsigned numbers must not become smaller than zero.
    private static ulong Subtract(ulong first, ulong second)
    {
        return first > second
            ? first - second
            : 0;
    }

    private static ulong Add(ulong first, ulong second)
    {
        var sum = first + second;
        return sum < first
            ? Infinity
            : sum;
    }

    private ulong GetLength(int start, int end)
    {
        var previousSum = start == 0
            ? 0
            : _sums[start - 1];
        return Subtract(_sums[end] - previousSum, _gap);
    }

    // The earliest item with which each line can start
    private void FindLongestLines()
    {
        var start = 0;
        for (var end = 0; end < _sums.Length; end++)
        {
            while (start < end && GetLength(start, end) > _lineSize)
            {
                start++;
            }

            _scores[end].FirstStart = start;

            // A single item can be larger than the line.
            if (start == end && GetLength(start, end) > _lineSize)
            {
                start++;
            }
        }
    }

    // A result above the limit is not exact, because nobody needs it.
    private ulong FindScore(int end, ulong limit)
    {
        var score = _scores[end];
        var bestScore = Infinity;
        int? bestBreak = null;
        var start = score.FirstStart;
        if (score.IsComplete || limit <= score.Limit)
        {
            return score.BestScore;
        }

        if (score.Limit is not null)
        {
            // The search continues where it stopped the last time.
            bestScore = score.BestScore;
            bestBreak = score.BestBreak;
            start = score.NextStart;
        }

        for (; start <= end; start++)
        {
            var freeSpace = Subtract(_lineSize, GetLength(start, end));
            var lineScore = freeSpace > uint.MaxValue
                ? Infinity
                : freeSpace * freeSpace;
            if (lineScore > bestScore)
            {
                break;
            }

            if (lineScore > limit)
            {
                score.BestScore = bestScore;
                score.BestBreak = bestBreak;
                score.Limit = limit;
                score.NextStart = start;
                return bestScore;
            }

            var newLimit = bestScore == Infinity
                ? Infinity
                : bestScore - lineScore;
            var sum = start == 0
                ? lineScore
                : Add(lineScore, FindScore(start - 1, newLimit));
            if (sum <= bestScore)
            {
                bestScore = sum;
                bestBreak = start == 0
                    ? null
                    : start - 1;
            }
        }

        score.BestScore = bestScore;
        score.BestBreak = bestBreak;
        score.IsComplete = true;
        return bestScore;
    }

    // The number of lines if each one contains as many items as possible.
    private int CountLines(ulong lineSize)
    {
        var count = 1;
        var start = 0;
        for (var i = 0; i < _sums.Length; i++)
        {
            if (i > start && GetLength(start, i) > lineSize)
            {
                count++;
                start = i;
            }
        }

        return count;
    }

    // Makes the lines shorter until there are enough of them.
    private void EnsureLineCount(int minimumCount)
    {
        ulong low = 0;
        var high = Math.Min(_lineSize, Subtract(_sums[^1], _gap));
        while (low < high)
        {
            var middle = low + ((high - low) / 2);
            if (CountLines(middle) > minimumCount)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        _lineSize = high;
        if (CountLines(_lineSize) >= minimumCount)
        {
            return;
        }

        // With equal items, no length results in exactly this number. So those that just fit into
        // their line become a bit larger.
        var fittingItems = FindFittingItems();
        for (var i = fittingItems.Count; i >= 1; i--)
        {
            for (var k = fittingItems[i - 1]; k < _sums.Length; k++)
            {
                _sums[k]++;
            }

            if (CountLines(_lineSize) >= minimumCount)
            {
                return;
            }
        }
    }

    private List<int> FindFittingItems()
    {
        var indices = new List<int>();
        ulong previousSum = 0;
        var hasContent = false;
        for (var i = 0; i < _sums.Length; i++)
        {
            var size = Subtract(_sums[i] - previousSum, _gap);
            if (size == _lineSize)
            {
                indices.Add(i);
            }

            if (size > _lineSize)
            {
                previousSum = hasContent
                    ? _sums[i - 1]
                    : _sums[i];
                hasContent = false;
                continue;
            }

            hasContent = true;
        }

        return indices;
    }

    private sealed class ItemScore
    {
        public int FirstStart { get; set; }

        public ulong BestScore { get; set; } = Infinity;

        // The last item of the previous line, or null for the first line
        public int? BestBreak { get; set; }

        public bool IsComplete { get; set; }

        // The search stopped at this score, or null before the first search.
        public ulong? Limit { get; set; }

        public int NextStart { get; set; }
    }
}
