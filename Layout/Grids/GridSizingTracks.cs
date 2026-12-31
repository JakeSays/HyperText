// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Grids;

// The rows or columns of a grid while it looks for their sizes.
internal sealed class GridSizingTracks : GridTracks
{
    private readonly List<TrackSet> _sets = [];
    private readonly int _visibleTrackCount;

    public List<TrackSet> Sets => _sets;

    public GridSizingTracks(GridAxis axis, ImmutableArray<TrackRange> ranges)
        : base(axis, ranges)
    {
        foreach (var range in ranges)
        {
            if (!range.IsCollapsed)
            {
                _visibleTrackCount += range.TrackCount;
            }
        }
    }

    // The gap in the style. The word "normal" leads to that of the grid around a subgrid.
    public static LayoutUnit ResolveGap(GridStyle style, LogicalSize availableSize, GridAxis axis, LayoutUnit parentGap = default)
    {
        var gap = style.GetGap(axis);
        return gap.IsKeyword
            ? parentGap
            : gap.ToLayoutUnit(axis.GetSize(availableSize).ClampIndefiniteToZero());
    }

    // The size of all tracks with their gaps
    public LayoutUnit GetTotalSize()
    {
        if (_sets.Count == 0)
        {
            return LayoutUnit.Zero;
        }

        var size = LayoutUnit.Zero;
        foreach (var set in _sets)
        {
            size += set.BaseSize + (Gap * set.TrackCount);
        }

        return size - Gap;
    }

    // Starts over with the sizes in the style.
    public void CreateSets(GridStyle style, LogicalSize availableSize)
    {
        Gap = ResolveGap(style, availableSize, Axis);
        _sets.Clear();
        var size = Axis.GetSize(availableSize);
        var ranges = ImmutableArray.CreateBuilder<TrackRange>(Ranges.Length);
        foreach (var range in Ranges)
        {
            var newRange = range.IsCollapsed
                ? range
                : range.SetTraits(CreateSets(range, style, size));
            ranges.Add(newRange);
        }

        SetTraits(ranges.MoveToImmutable());
    }

    // Defines the places of the tracks whose size is known before that of the content. A subgrid
    // needs them.
    public void PlaceDefiniteSets()
    {
        StartSets(LayoutUnit.Zero, true);
        foreach (var set in _sets)
        {
            LayoutUnit? size = set.Size.IsDefinite
                ? set.BaseSize + (Gap * set.TrackCount)
                : null;
            AddSet(set.TrackCount, size);
        }
    }

    // Defines the places for the case that all tracks have their largest size.
    public void PlaceInitialSets(LayoutUnit offset)
    {
        StartSets(offset, true);
        foreach (var set in _sets)
        {
            LayoutUnit? size = set.GrowthLimit.IsIndefinite
                ? null
                : set.GrowthLimit + (Gap * set.TrackCount);
            AddSet(set.TrackCount, size);
        }
    }

    // Defines the final places. If the container is larger than its tracks, the alignment decides
    // about the free space.
    public void PlaceSets(GridStyle style, LogicalSize availableSize, BoxStrut borderPadding)
    {
        var offset = Axis.GetStart(borderPadding);
        var size = Axis.GetSize(availableSize);
        if (!size.IsIndefinite)
        {
            offset += Align(style.GetContentAlignment(Axis), size, style.Style.Direction.IsRightToLeft);
        }

        StartSets(offset, false);
        foreach (var set in _sets)
        {
            AddSet(set.TrackCount, set.BaseSize + (Gap * set.TrackCount));
        }
    }

    // Empty tracks do not have a limit so far.
    public void LimitGrowth()
    {
        foreach (var set in _sets)
        {
            set.SetGrowthLimit(set.DefiniteGrowthLimit);
        }
    }

    private static TrackTraits FindTraits(TrackSize size)
    {
        var traits = TrackTraits.None;
        if (size.IsMinimumAutomatic)
        {
            traits |= TrackTraits.AutomaticMinimum;
        }

        if (size.IsMinimumFixed)
        {
            traits |= TrackTraits.FixedMinimum;
        }

        if (size.IsMaximumFixed)
        {
            traits |= TrackTraits.FixedMaximum;
        }

        if (size.Share is not null)
        {
            traits |= TrackTraits.Flexible | TrackTraits.DependsOnAvailableSize;
        }

        if (size.IsMinimumIntrinsic || size.IsMaximumIntrinsic)
        {
            traits |= TrackTraits.Intrinsic;
        }

        if (!size.IsDefinite)
        {
            traits |= TrackTraits.Indefinite;
        }

        return traits;
    }

    private TrackTraits CreateSets(TrackRange range, GridStyle style, LayoutUnit availableSize)
    {
        var traits = range.Traits & TrackTraits.Implicit;
        var repeater = range.IsImplicit
            ? style.GetAutomaticTracks(Axis)
            : style.GetTracks(Axis).Repeaters[range.RepeaterIndex!.Value];
        for (var i = 0; i < range.SetCount; i++)
        {
            var trackCount = range.TrackCount / repeater.TrackCount;
            if (i < range.TrackCount % repeater.TrackCount)
            {
                trackCount++;
            }

            var size = repeater.Sizes[(range.RepeaterOffset + i) % repeater.TrackCount];
            if (size.HasPercentage)
            {
                traits |= TrackTraits.DependsOnAvailableSize;
            }

            var set = new TrackSet(trackCount, size, availableSize);
            traits |= FindTraits(set.Size);
            _sets.Add(set);
        }

        return traits;
    }

    // Distributes the free space, which can also make the gaps larger. The result is the distance
    // of the first track.
    private LayoutUnit Align(BoxAlignment alignment, LayoutUnit availableSize, bool isRightToLeft)
    {
        var freeSpace = availableSize - GetTotalSize();
        if (alignment.Overflow is CssValueKeyword.Safe)
        {
            freeSpace = freeSpace.ClampNegativeToZero();
        }

        switch (alignment.Position)
        {
            case CssValueKeyword.SpaceBetween:
                if (_visibleTrackCount >= 2 && freeSpace >= LayoutUnit.Zero)
                {
                    Gap += freeSpace / (_visibleTrackCount - 1);
                }

                return LayoutUnit.Zero;
            case CssValueKeyword.SpaceAround:
                if (freeSpace < LayoutUnit.Zero)
                {
                    return LayoutUnit.Zero;
                }

                if (_visibleTrackCount == 0)
                {
                    return freeSpace / 2;
                }

                var trackSpace = freeSpace / _visibleTrackCount;
                Gap += trackSpace;
                return trackSpace / 2;
            case CssValueKeyword.SpaceEvenly:
                if (freeSpace < LayoutUnit.Zero)
                {
                    return LayoutUnit.Zero;
                }

                var evenSpace = freeSpace / (_visibleTrackCount + 1);
                Gap += evenSpace;
                return evenSpace;
            case CssValueKeyword.Center:
                return freeSpace / 2;
            case CssValueKeyword.End:
            case CssValueKeyword.FlowEnd:
                return freeSpace;
            case CssValueKeyword.Left:
                return isRightToLeft
                    ? freeSpace
                    : LayoutUnit.Zero;
            case CssValueKeyword.Right:
                return isRightToLeft
                    ? LayoutUnit.Zero
                    : freeSpace;
            case CssValueKeyword.Start:
            case CssValueKeyword.FlowStart:
            case CssValueKeyword.Normal:
            case CssValueKeyword.Stretch:
            case CssValueKeyword.Baseline:
            case CssValueKeyword.Last:
                return LayoutUnit.Zero;
            default:
                throw new ArgumentException($"The position '{alignment.Position}' is not defined.", nameof(alignment));
        }
    }
}
