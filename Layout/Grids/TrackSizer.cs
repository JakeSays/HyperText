// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Css;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// Finds the sizes of the rows or of the columns. See
// https://drafts.csswg.org/css-grid-2/#algo-track-sizing.
internal sealed class TrackSizer
{
    // Two shares of the free space with a smaller difference count as equal.
    private const float Epsilon = 1.1920929e-07f;

    private readonly GridStyle _style;
    private readonly GridSizingTracks _tracks;
    private readonly List<GridItem> _items;
    private readonly LayoutUnit _availableSize;
    private readonly LayoutUnit _minimumSize;
    private readonly SizingConstraint _constraint;

    // The size of an item with its margins, which can need a layout of the item
    private readonly Func<ContributionKind, GridItem, LayoutUnit> _measure;

    private TrackSizer(
        GridStyle style,
        GridSizingTracks tracks,
        List<GridItem> items,
        LogicalSize availableSize,
        LogicalSize minimumSize,
        SizingConstraint constraint,
        Func<ContributionKind, GridItem, LayoutUnit> measure)
    {
        _style = style;
        _tracks = tracks;
        _items = items;
        _availableSize = tracks.Axis.GetSize(availableSize);
        _minimumSize = tracks.Axis.GetSize(minimumSize);
        _constraint = constraint;
        _measure = measure;
    }

    public static void Run(
        GridStyle style,
        GridSizingTracks tracks,
        List<GridItem> items,
        LogicalSize availableSize,
        LogicalSize minimumSize,
        SizingConstraint constraint,
        Func<ContributionKind, GridItem, LayoutUnit> measure)
    {
        new TrackSizer(style, tracks, items, availableSize, minimumSize, constraint, measure).Run();
    }

    private static bool AreEqual(float first, float second)
    {
        return float.Abs(first - second) < Epsilon;
    }

    // How much a set can still grow, or indefinite if it does not have a limit
    private static LayoutUnit FindGrowthPotential(TrackSet set, ContributionKind kind, bool ignoresGrowable = false)
    {
        if (kind is ContributionKind.FreeSpace)
        {
            return set.GrowthLimit - set.BaseSize;
        }

        if (!kind.IsForMaximum)
        {
            return set.GrowthLimit.IsIndefinite
                ? LayoutUnit.Indefinite
                : set.GrowthLimit - (set.BaseSize + set.ItemIncrease);
        }

        if (!ignoresGrowable && !set.GrowthLimit.IsIndefinite && !set.IsInfinitelyGrowable)
        {
            return LayoutUnit.Zero;
        }

        return set.ContentLimit.IsIndefinite
            ? LayoutUnit.Indefinite
            : (set.ContentLimit - set.DefiniteGrowthLimit - set.ItemIncrease).ClampNegativeToZero();
    }

    private static int CompareGrowthPotential(LayoutUnit first, LayoutUnit second)
    {
        if (first.IsIndefinite || second.IsIndefinite)
        {
            return first.IsIndefinite.CompareTo(second.IsIndefinite);
        }

        return first.CompareTo(second);
    }

    // Distributes the space among the sets, up to their limits. After that, the sets of the second
    // list grow beyond their limits.
    private static void DistributeEqually(
        LayoutUnit space,
        ContributionKind kind,
        List<TrackSet> sets,
        List<TrackSet>? setsBeyondLimit)
    {
        var trackCount = 0L;
        foreach (var set in sets)
        {
            set.ItemIncrease = LayoutUnit.Zero;
            if (!FindGrowthPotential(set, kind).IsZero)
            {
                trackCount += set.TrackCount;
            }
        }

        // The sets with the smallest limits come first, because they leave a part of their share to
        // the others.
        if (trackCount > 0 || kind.IsForMaximum)
        {
            var isSameList = setsBeyondLimit == sets;
            var comparer = Comparer<LayoutUnit>.Create(CompareGrowthPotential);
            sets = [.. sets.OrderBy(set => FindGrowthPotential(set, kind, true), comparer)];
            if (isSameList)
            {
                setsBeyondLimit = sets;
            }
        }

        foreach (var set in sets)
        {
            if (trackCount == 0)
            {
                break;
            }

            set.ItemIncrease = SubtractShare(set, FindGrowthPotential(set, kind));
        }

        if (setsBeyondLimit is null || space.IsZero)
        {
            return;
        }

        trackCount = 0;
        foreach (var set in setsBeyondLimit)
        {
            if (!FindPotentialBeyondLimit(set).IsZero)
            {
                trackCount += set.TrackCount;
            }
        }

        foreach (var set in setsBeyondLimit)
        {
            if (trackCount == 0)
            {
                break;
            }

            set.ItemIncrease += SubtractShare(set, FindPotentialBeyondLimit(set));
        }

        LayoutUnit FindPotentialBeyondLimit(TrackSet set)
        {
            return kind.IsForMaximum
                ? FindGrowthPotential(set, kind, true)
                : LayoutUnit.Indefinite;
        }

        LayoutUnit SubtractShare(TrackSet set, LayoutUnit potential)
        {
            if (potential.IsZero)
            {
                return LayoutUnit.Zero;
            }

            // The last set gets everything that remains because of the rounding.
            var share = set.TrackCount == trackCount
                ? space
                : LayoutUnit.FromRawValue((long)space.RawValue * set.TrackCount / trackCount);
            if (!potential.IsIndefinite)
            {
                share = LayoutUnit.Min(share, potential);
            }

            trackCount -= set.TrackCount;
            space -= share;
            return share;
        }
    }

    // Distributes the space among the sets according to their share of the free space. They do not
    // have a limit.
    private static void DistributeByShare(LayoutUnit space, float shareSum, List<TrackSet> sets)
    {
        foreach (var set in sets)
        {
            var setShare = float.Min(set.Share, shareSum);
            var size = AreEqual(setShare, shareSum)
                ? space
                : LayoutUnit.FromRawValue(long.CreateSaturating(space.RawValue * setShare / shareSum));
            if (AreEqual(shareSum, 0))
            {
                size = LayoutUnit.Zero;
            }

            set.ItemIncrease = size;
            shareSum -= setShare;
            space -= size;
        }
    }

    private static void Grow(TrackSet set, ContributionKind kind)
    {
        set.IsInfinitelyGrowable = false;
        if (set.PlannedIncrease.IsIndefinite)
        {
            return;
        }

        if (!kind.IsForMaximum)
        {
            set.SetBaseSize(set.BaseSize + set.PlannedIncrease);
            return;
        }

        // A track that did not have a limit so far can grow again in the next step.
        set.IsInfinitelyGrowable = kind is ContributionKind.IntrinsicMaximum && set.GrowthLimit.IsIndefinite;
        set.SetGrowthLimit(set.DefiniteGrowthLimit + set.PlannedIncrease);
    }

    private void Run()
    {
        if (_tracks.HasTraits(TrackTraits.Intrinsic))
        {
            ResolveIntrinsicSizes();
        }

        _tracks.LimitGrowth();
        MaximizeTracks();
        if (_tracks.HasTraits(TrackTraits.Flexible))
        {
            ExpandFlexibleTracks();
        }

        StretchAutomaticTracks();
    }

    // The items with the fewest tracks come first, and those in flexible tracks last.
    private void ResolveIntrinsicSizes()
    {
        var axis = _tracks.Axis;
        var items = new List<GridItem>();
        foreach (var item in _items)
        {
            var itemAxis = item.GetAxis(axis);
            if (itemAxis.IsConsideredForSizing && itemAxis.HasTraits(TrackTraits.Intrinsic))
            {
                items.Add(item);
            }
        }

        items = [.. items.OrderBy(GetGroup)];
        var start = 0;
        while (start < items.Count)
        {
            var group = GetGroup(items[start]);
            var end = start + 1;
            while (end < items.Count && GetGroup(items[end]) == group)
            {
                end++;
            }

            var isFlexible = group == int.MaxValue;
            var members = items.GetRange(start, end - start);
            Accommodate(members, ContributionKind.IntrinsicMinimum, isFlexible);
            Accommodate(members, ContributionKind.ContentMinimum, isFlexible);
            Accommodate(members, ContributionKind.MaxContentMinimum, isFlexible);
            if (!isFlexible)
            {
                Accommodate(members, ContributionKind.IntrinsicMaximum, false);
                Accommodate(members, ContributionKind.MaxContentMaximum, false);
            }

            start = end;
        }

        int GetGroup(GridItem item)
        {
            var itemAxis = item.GetAxis(axis);
            return itemAxis.HasTraits(TrackTraits.Flexible)
                ? int.MaxValue
                : itemAxis.Span.Size;
        }
    }

    // Makes the tracks large enough for a group of items.
    private void Accommodate(List<GridItem> items, ContributionKind kind, bool isFlexible)
    {
        foreach (var set in _tracks.Sets)
        {
            set.PlannedIncrease = LayoutUnit.Indefinite;
        }

        var growingSets = new List<TrackSet>();
        var setsBeyondLimit = new List<TrackSet>();
        foreach (var item in items)
        {
            growingSets.Clear();
            setsBeyondLimit.Clear();
            var itemAxis = item.GetAxis(_tracks.Axis);
            var shareSum = 0f;
            var size = _tracks.Gap * (itemAxis.Span.Size - 1);
            for (var i = itemAxis.Sets.Start; i < itemAxis.Sets.End; i++)
            {
                var set = _tracks.Sets[i];
                size += kind.IsForMaximum
                    ? set.DefiniteGrowthLimit
                    : set.BaseSize;
                if ((isFlexible && set.Size.Share is null) || !kind.AppliesTo(set.Size))
                {
                    continue;
                }

                if (set.PlannedIncrease.IsIndefinite)
                {
                    set.PlannedIncrease = LayoutUnit.Zero;
                }

                if (isFlexible)
                {
                    shareSum = float.Min(shareSum + set.Share, float.MaxValue);
                }

                growingSets.Add(set);
                if (kind.CanExceedLimit(set.Size))
                {
                    setsBeyondLimit.Add(set);
                }
            }

            if (growingSets.Count == 0)
            {
                continue;
            }

            var extraSpace = (_measure(kind, item) - size).ClampNegativeToZero();
            if (extraSpace.IsZero)
            {
                continue;
            }

            if (isFlexible && !AreEqual(shareSum, 0))
            {
                DistributeByShare(extraSpace, shareSum, growingSets);
            }
            else
            {
                var setsForRest = setsBeyondLimit.Count == 0
                    ? growingSets
                    : setsBeyondLimit;
                DistributeEqually(extraSpace, kind, growingSets, setsForRest);
            }

            foreach (var set in growingSets)
            {
                set.PlannedIncrease = LayoutUnit.Max(set.PlannedIncrease, set.ItemIncrease);
            }
        }

        foreach (var set in _tracks.Sets)
        {
            Grow(set, kind);
        }
    }

    // Distributes the free space until all tracks are as large as their limits.
    private void MaximizeTracks()
    {
        var space = FindFreeSpace();
        if (space.IsZero)
        {
            return;
        }

        if (space.IsIndefinite)
        {
            foreach (var set in _tracks.Sets)
            {
                set.SetBaseSize(set.GrowthLimit);
            }

            return;
        }

        DistributeEqually(space, ContributionKind.FreeSpace, _tracks.Sets, null);
        foreach (var set in _tracks.Sets)
        {
            set.SetBaseSize(set.BaseSize + set.ItemIncrease);
        }
    }

    // Tracks with "auto" fill the container if nothing else uses the free space.
    private void StretchAutomaticTracks()
    {
        var alignment = _style.GetContentAlignment(_tracks.Axis);
        if (!alignment.IsNormal && alignment.Position is not CssValueKeyword.Stretch)
        {
            return;
        }

        var sets = new List<TrackSet>();
        foreach (var set in _tracks.Sets)
        {
            if (set.Size is { IsMaximumAutomatic: true, ContentLimit: null })
            {
                sets.Add(set);
            }
        }

        if (sets.Count == 0)
        {
            return;
        }

        var space = FindFreeSpace();
        if (space.IsIndefinite)
        {
            space = _minimumSize - _tracks.GetTotalSize();
        }

        if (space <= LayoutUnit.Zero)
        {
            return;
        }

        DistributeEqually(space, ContributionKind.FreeSpace, sets, sets);
        foreach (var set in sets)
        {
            set.SetBaseSize(set.BaseSize + set.ItemIncrease);
        }
    }

    private void ExpandFlexibleTracks()
    {
        var space = FindFreeSpace();
        if (space.IsZero)
        {
            return;
        }

        var unit = space.IsIndefinite
            ? FindLargestShareUnit()
            : FindShareUnit(new SetSpan(0, _tracks.Sets.Count), _availableSize);

        // A size has 64 parts per pixel. What the rounding of one track leaves goes to the next
        // one.
        var remainder = 0f;
        foreach (var set in _tracks.Sets)
        {
            if (set.Size.Share is null)
            {
                continue;
            }

            var share = float.Clamp((unit * set.Share) + remainder, float.MinValue, float.MaxValue);
            var size = LayoutUnit.FromRawValue(long.CreateSaturating(share + Epsilon));
            if (size != LayoutUnit.Maximum && size >= set.BaseSize)
            {
                set.SetBaseSize(size);
                remainder = float.Max(share - size.RawValue, 0);
            }
        }
    }

    // The size of "1fr" in parts of a pixel, if the space is not known. The items need a certain
    // size in this case.
    private float FindLargestShareUnit()
    {
        var unit = 0f;
        foreach (var item in _items)
        {
            var itemAxis = item.GetAxis(_tracks.Axis);
            if (itemAxis.IsConsideredForSizing && itemAxis.HasTraits(TrackTraits.Flexible))
            {
                unit = float.Max(unit, FindShareUnit(itemAxis.Sets, _measure(ContributionKind.MaxContentMaximum, item)));
            }
        }

        foreach (var set in _tracks.Sets)
        {
            if (set.Size.Share is not null)
            {
                unit = float.Max(unit, set.BaseSize.RawValue / float.Max(set.Share, set.TrackCount));
            }
        }

        return unit;
    }

    // See https://drafts.csswg.org/css-grid-2/#algo-find-fr-size.
    private float FindShareUnit(SetSpan span, LayoutUnit space)
    {
        var shareSum = 0f;
        var trackCount = 0;
        var sets = new List<TrackSet>();
        for (var i = span.Start; i < span.End; i++)
        {
            var set = _tracks.Sets[i];
            if (set.Size.Share is not null && !AreEqual(set.Share, 0))
            {
                shareSum = float.Min(shareSum + set.Share, float.MaxValue);
                sets.Add(set);
            }
            else
            {
                space -= set.BaseSize;
            }

            trackCount += set.TrackCount;
        }

        space -= _tracks.Gap * (trackCount - 1);
        if (space < LayoutUnit.Zero || sets.Count == 0)
        {
            return 0;
        }

        // A track whose base size is larger than its share keeps this size. Those with the largest
        // size for each share come first.
        var comparer = Comparer<TrackSet>.Create(static (first, second) =>
            (second.BaseSize.RawValue * first.Share).CompareTo(first.BaseSize.RawValue * second.Share));
        sets = [.. sets.OrderBy(static set => set, comparer)];
        var start = 0;
        while (space > LayoutUnit.Zero && start < sets.Count)
        {
            shareSum = float.Max(shareSum, 1);
            var end = start;
            while (end < sets.Count && sets[end].Share * space.RawValue < sets[end].BaseSize.RawValue * shareSum)
            {
                end++;
            }

            if (end == start)
            {
                return space.RawValue / shareSum;
            }

            for (; start < end; start++)
            {
                shareSum -= sets[start].Share;
                space -= sets[start].BaseSize;
            }
        }

        return 0;
    }

    // The space that the tracks do not use yet. It is indefinite if the size of the grid is.
    private LayoutUnit FindFreeSpace()
    {
        // The height does not have a smallest and a largest useful size.
        var constraint = _tracks.Axis is GridAxis.Columns
            ? _constraint
            : SizingConstraint.Layout;
        return constraint switch
        {
            SizingConstraint.Layout when _availableSize.IsIndefinite => LayoutUnit.Indefinite,
            SizingConstraint.Layout => (_availableSize - _tracks.GetTotalSize()).ClampNegativeToZero(),
            SizingConstraint.MaxContent => LayoutUnit.Indefinite,
            SizingConstraint.MinContent => LayoutUnit.Zero,
            _ => throw new InvalidOperationException("The constraint is not defined."),
        };
    }
}
