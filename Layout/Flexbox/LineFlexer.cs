// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// Distributes the free space of a line to its items, or removes the missing space from them. The
// size of each item has limits, so this can need several rounds.
internal sealed class LineFlexer
{
    private readonly List<FlexItem> _items;
    private readonly LayoutUnit _size;
    private readonly LayoutUnit _gap;
    private readonly bool _isGrowing;
    private readonly LayoutUnit _initialFreeSpace;
    private LayoutUnit _freeSpace;
    private double _factorSum;

    private LineFlexer(FlexLine line, LayoutUnit size, LayoutUnit gap)
    {
        _items = line.Items;
        _size = size;
        _gap = gap;
        _isGrowing = line.HypotheticalSize < size;
        Freeze(IsInflexible);
        _initialFreeSpace = _freeSpace;
    }

    public static void Run(FlexLine line, LayoutUnit size, LayoutUnit gap)
    {
        // Each round freezes at least one more item, so the end is certain.
        var flexer = new LineFlexer(line, size, gap);
        var needsAnotherRound = true;
        while (needsAnotherRound)
        {
            needsAnotherRound = flexer.Distribute();
        }
    }

    private bool IsInflexible(FlexItem item)
    {
        if (GetFactor(item) == 0)
        {
            return true;
        }

        return _isGrowing
            ? item.BaseSize > item.HypotheticalSize
            : item.BaseSize < item.HypotheticalSize;
    }

    private float GetFactor(FlexItem item)
    {
        return _isGrowing
            ? item.Grow
            : item.Shrink;
    }

    private void Freeze(Predicate<FlexItem> isFrozen)
    {
        // The sum starts again each time, because the result of a subtraction would not be exact.
        _factorSum = 0;
        double weightedSum = 0;
        _freeSpace = _size;
        foreach (var item in _items)
        {
            if (item.State is FlexItemState.Frozen || isFrozen(item))
            {
                item.State = FlexItemState.Frozen;
                _freeSpace -= item.FlexedMarginBoxSize + _gap;
                continue;
            }

            item.State = FlexItemState.Flexible;
            item.FlexedSize = item.HypotheticalSize;
            double factor = GetFactor(item);
            _factorSum += factor;
            if (_isGrowing)
            {
                item.FreeSpaceFraction = factor / _factorSum;
            }
            else
            {
                // A large item becomes smaller by more pixels than a small one.
                var weightedFactor = factor * item.BaseSize.ToDouble();
                weightedSum += weightedFactor;
                item.FreeSpaceFraction = weightedFactor / weightedSum;
            }

            _freeSpace -= item.BaseMarginBoxSize + _gap;
        }

        _freeSpace += _gap;
    }

    // Returns true if another round is necessary.
    private bool Distribute()
    {
        // Factors with a sum below one only use a part of the free space.
        if (_factorSum is > 0 and < 1)
        {
            var part = LayoutUnit.FromPixels(_initialFreeSpace.ToDouble() * _factorSum);
            if (part.ToAbsolute() < _freeSpace.ToAbsolute())
            {
                _freeSpace = part;
            }
        }

        var hasFreeSpace = _isGrowing
            ? _freeSpace > LayoutUnit.Zero
            : _freeSpace < LayoutUnit.Zero;
        if (!hasFreeSpace)
        {
            return false;
        }

        // Each item gets its share of the space that is still left, so nothing gets lost by
        // rounding.
        var violationSum = LayoutUnit.Zero;
        for (var i = _items.Count; i >= 1; i--)
        {
            var item = _items[i - 1];
            if (item.State is FlexItemState.Frozen)
            {
                continue;
            }

            var share = FindShare(item.FreeSpaceFraction);
            _freeSpace -= share;
            var size = item.BaseSize + share;
            item.FlexedSize = item.Limits.Clamp(size);
            var violation = item.FlexedSize - size;
            if (!violation.IsZero)
            {
                item.State = violation < LayoutUnit.Zero
                    ? FlexItemState.AboveMaximum
                    : FlexItemState.BelowMinimum;
            }

            violationSum += violation;
        }

        if (violationSum.IsZero)
        {
            return false;
        }

        var frozenState = violationSum < LayoutUnit.Zero
            ? FlexItemState.AboveMaximum
            : FlexItemState.BelowMinimum;
        Freeze(item => item.State == frozenState);
        return true;
    }

    private LayoutUnit FindShare(double fraction)
    {
        if (fraction == 1)
        {
            return _freeSpace;
        }

        var share = _freeSpace.ToDouble() * fraction;
        return double.IsFinite(share)
            ? LayoutUnit.FromRawValue((long)Math.Round(share * LayoutUnit.PartsPerPixel, MidpointRounding.AwayFromZero))
            : LayoutUnit.Zero;
    }
}
