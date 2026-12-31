// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// The places of all rows or of all columns. In a subgrid, they are a part of the tracks of the grid
// around it.
internal class GridTracks : IEquatable<GridTracks>
{
    // Stands for a set before the first one.
    private const int NoSet = -1;

    private readonly List<LayoutUnit> _offsets = [];
    private readonly List<int> _trackCounts = [];

    // The number of the last set before each offset whose size is not known yet. The list is empty
    // after all sizes are known.
    private readonly List<int> _lastIndefiniteSets = [];

    // What the subgrids up to this one need at their edges: margins, borders, paddings and larger
    // gaps
    private LayoutUnit _startMargin;
    private LayoutUnit _endMargin;
    private LayoutUnit _gapDifference;

    public GridAxis Axis { get; }

    public ImmutableArray<TrackRange> Ranges { get; private set; }

    public LayoutUnit Gap { get; protected set; }

    // All traits of all tracks
    public TrackTraits Traits { get; private set; }

    // The number of the last line
    public int EndLine => Ranges.IsEmpty
        ? 0
        : Ranges[^1].End;

    public int SetCount => Ranges.IsEmpty
        ? 0
        : Ranges[^1].EndSet;

    // Whether the size of a set is not known yet.
    public bool HasIndefiniteSet => _lastIndefiniteSets is [.., > NoSet];

    // The place of the first track
    public LayoutUnit StartOffset => _offsets[0];

    public GridTracks(GridAxis axis, ImmutableArray<TrackRange> ranges)
    {
        Axis = axis;
        Ranges = ranges;
    }

    // Copies the current places, because those of a grid that is still looking for its sizes
    // change.
    public GridTracks Copy()
    {
        if (this is not GridSizingTracks)
        {
            return this;
        }

        return Clone();
    }

    // The same tracks after a break on paper changed the size of a set. Everything from this set
    // moves, or only the set itself, which becomes larger or smaller then.
    public GridTracks Move(int firstSet, LayoutUnit distance, bool isSingleSet)
    {
        var copy = Clone();
        var end = isSingleSet
            ? firstSet + 1
            : _offsets.Count;
        for (var i = firstSet; i < end; i++)
        {
            copy._offsets[i] += distance;
        }

        return copy;
    }

    private GridTracks Clone()
    {
        var copy = new GridTracks(Axis, Ranges)
        {
            Gap = Gap,
            Traits = Traits,
        };
        copy._offsets.AddRange(_offsets);
        copy._trackCounts.AddRange(_trackCounts);
        copy._lastIndefiniteSets.AddRange(_lastIndefiniteSets);
        copy._startMargin = _startMargin;
        copy._endMargin = _endMargin;
        copy._gapDifference = _gapDifference;
        return copy;
    }

    public bool HasTraits(TrackTraits traits)
    {
        return (Traits & traits) is not TrackTraits.None;
    }

    public LayoutUnit GetSetOffset(int set)
    {
        return _offsets[set];
    }

    public int GetSetTrackCount(int set)
    {
        return _trackCounts[set + 1];
    }

    // The part of the margins of subgrids that belongs to the first track of an item
    public LayoutUnit GetStartMargin(int set = 0)
    {
        return set == 0
            ? _startMargin
            : _gapDifference / 2;
    }

    // The same for the last track. The argument is the number of the set after the item.
    public LayoutUnit GetEndMargin(int set)
    {
        return set < _offsets.Count - 1
            ? _gapDifference / 2
            : _endMargin;
    }

    public LayoutUnit GetEndMargin()
    {
        return _endMargin;
    }

    // The size of all tracks together with the gaps between them. It is indefinite if one of them
    // is not known.
    public LayoutUnit GetSize()
    {
        return GetSize(new SetSpan(0, SetCount));
    }

    public LayoutUnit GetSize(SetSpan span)
    {
        if (span.Start == span.End)
        {
            return LayoutUnit.Zero;
        }

        // If all sizes before the end are known, the number is lower than that of every set.
        if (_lastIndefiniteSets.Count > 0 && _lastIndefiniteSets[span.End] >= span.Start)
        {
            return LayoutUnit.Indefinite;
        }

        // A margin that is larger than the tracks can lead to a negative result.
        return (_offsets[span.End] - Gap - _offsets[span.Start]).ClampNegativeToZero();
    }

    // Finds the range that contains the track after a line.
    public int FindRange(int line)
    {
        var lower = 0;
        var upper = Ranges.Length;
        while (lower < upper)
        {
            var center = (lower + upper) / 2;
            var range = Ranges[center];
            if (line < range.Start)
            {
                upper = center;
            }
            else if (line < range.End)
            {
                return center;
            }
            else
            {
                lower = center + 1;
            }
        }

        return lower;
    }

    // The place where an absolute box starts, if its style contains this line
    public LayoutUnit GetLineStart(int line)
    {
        if (Ranges.IsEmpty)
        {
            return _offsets[0];
        }

        return line == EndLine
            ? GetTrackEnd(line)
            : GetTrackStart(line);
    }

    // The same for the place where such a box ends. The gap before the line does not belong to the
    // box.
    public LayoutUnit GetLineEnd(int line)
    {
        if (Ranges.IsEmpty)
        {
            return _offsets[0];
        }

        return line == 0
            ? GetTrackStart(line)
            : GetTrackEnd(line);
    }

    // Creates the tracks for a subgrid. The margin, border and padding are those of the subgrid, in
    // the direction of its own axis.
    public GridTracks CreateSubgridTracks(
        int firstRange,
        int lastRange,
        LayoutUnit gap,
        BoxStrut margin,
        BoxStrut borderPadding,
        GridAxis axis,
        bool isReversed)
    {
        var result = new GridTracks(axis, CreateSubgridRanges(firstRange, lastRange, isReversed, out var traits))
        {
            Traits = traits,
            Gap = gap,
        };
        var sets = new SetSpan(Ranges[firstRange].FirstSet, Ranges[lastRange].EndSet);
        var gapDifference = gap - Gap;
        var startMargin = axis.GetStart(margin);
        var startInset = axis.GetStart(borderPadding);
        var endInset = axis.GetEnd(margin) + axis.GetEnd(borderPadding);
        var parentStartMargin = GetStartMargin(sets.Start);
        var parentEndMargin = GetEndMargin(sets.End);
        var outerStartMargin = isReversed
            ? parentEndMargin
            : parentStartMargin;
        var outerEndMargin = isReversed
            ? parentStartMargin
            : parentEndMargin;
        result._gapDifference = gapDifference + _gapDifference;
        result._startMargin = startMargin + startInset + outerStartMargin;
        result._endMargin = endInset + outerEndMargin;
        result.AddSubgridOffsets(this, sets, isReversed, startMargin, startInset, endInset, gapDifference);
        result.AddSubgridSizes(this, sets, isReversed);
        return result;
    }

    // The baselines in the tracks of the grid around a subgrid, as they are in the subgrid. The
    // arguments are those of the method above.
    public TrackBaselines CreateSubgridBaselines(
        TrackBaselines baselines,
        int firstRange,
        int lastRange,
        LayoutUnit gap,
        BoxStrut margin,
        BoxStrut borderPadding,
        GridAxis axis,
        bool isReversed)
    {
        var firstSet = Ranges[firstRange].FirstSet;
        var endSet = Ranges[lastRange].EndSet;
        var gapDifference = gap - Gap;
        var startInset = axis.GetStart(margin) + axis.GetStart(borderPadding);
        var endInset = axis.GetEnd(margin) + axis.GetEnd(borderPadding);
        var count = endSet - firstSet;
        var result = new TrackBaselines(count);
        for (var i = 0; i < count; i++)
        {
            var startDistance = i == 0
                ? startInset
                : gapDifference / 2;
            var endDistance = i == count - 1
                ? endInset
                : gapDifference / 2;
            if (isReversed)
            {
                // The groups change places, because their sides do.
                var set = endSet - i - 1;
                result.Copy(baselines, set, i, endDistance, startDistance, true);
            }
            else
            {
                result.Copy(baselines, firstSet + i, i, startDistance, endDistance, false);
            }
        }

        return result;
    }

    public bool Equals(GridTracks? other)
    {
        return other is not null
            && Axis == other.Axis
            && Gap == other.Gap
            && _gapDifference == other._gapDifference
            && _startMargin == other._startMargin
            && _endMargin == other._endMargin
            && Ranges.AsSpan().SequenceEqual(other.Ranges.AsSpan())
            && HasEqualItems(_offsets, other._offsets)
            && HasEqualItems(_trackCounts, other._trackCounts)
            && HasEqualItems(_lastIndefiniteSets, other._lastIndefiniteSets);
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as GridTracks);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Axis, Gap, Ranges.Length, _offsets.Count);
    }

    // Defines the traits of the ranges after the sizes of their tracks are known.
    protected void SetTraits(ImmutableArray<TrackRange> ranges)
    {
        Ranges = ranges;
        Traits = TrackTraits.None;
        foreach (var range in ranges)
        {
            Traits |= range.Traits;
        }
    }

    protected void StartSets(LayoutUnit offset, bool hasIndefiniteSets)
    {
        _offsets.Clear();
        _trackCounts.Clear();
        _lastIndefiniteSets.Clear();
        _offsets.Add(offset);
        _trackCounts.Add(0);
        if (hasIndefiniteSets)
        {
            _lastIndefiniteSets.Add(NoSet);
        }
    }

    // The size contains the gaps after all tracks of the set. It is null if it is not known,
    // although other sets can have one.
    protected void AddSet(int trackCount, LayoutUnit? size)
    {
        if (_lastIndefiniteSets.Count > 0)
        {
            var lastIndefiniteSet = size is null
                ? _offsets.Count - 1
                : _lastIndefiniteSets[^1];
            _lastIndefiniteSets.Add(lastIndefiniteSet);
        }

        _offsets.Add(_offsets[^1] + (size ?? LayoutUnit.Zero));
        _trackCounts.Add(trackCount);
    }

    private static bool HasEqualItems<TItem>(List<TItem> first, List<TItem> second)
        where TItem : IEquatable<TItem>
    {
        return CollectionsMarshal.AsSpan(first).SequenceEqual(CollectionsMarshal.AsSpan(second));
    }

    private ImmutableArray<TrackRange> CreateSubgridRanges(int firstRange, int lastRange, bool isReversed, out TrackTraits traits)
    {
        var count = lastRange - firstRange + 1;
        var ranges = ImmutableArray.CreateBuilder<TrackRange>(count);
        var line = 0;
        var set = 0;
        traits = TrackTraits.None;
        for (var i = 0; i < count; i++)
        {
            var index = isReversed
                ? lastRange - i
                : firstRange + i;
            var range = Ranges[index].Move(line, set);
            ranges.Add(range);
            line = range.End;
            set = range.EndSet;
            traits |= range.Traits;
        }

        return ranges.MoveToImmutable();
    }

    private void AddSubgridOffsets(
        GridTracks parent,
        SetSpan sets,
        bool isReversed,
        LayoutUnit startMargin,
        LayoutUnit startInset,
        LayoutUnit endInset,
        LayoutUnit gapDifference)
    {
        _offsets.Add(startInset);
        _trackCounts.Add(0);
        var count = sets.End - sets.Start;
        var origin = isReversed
            ? parent._offsets[sets.End] - startMargin
            : parent._offsets[sets.Start] + startMargin;
        for (var i = 1; i <= count; i++)
        {
            // In the opposite direction, each offset belongs to the set after it, but the number of
            // its tracks is that of the one before.
            var index = isReversed
                ? sets.End - i
                : sets.Start + i;
            var offset = isReversed
                ? origin - parent._offsets[index]
                : parent._offsets[index] - origin;
            offset += i == count
                ? gapDifference - endInset
                : gapDifference / 2;
            _offsets.Add(offset);
            var parentIndex = isReversed
                ? index + 1
                : index;
            _trackCounts.Add(parent._trackCounts[parentIndex]);
        }
    }

    private void AddSubgridSizes(GridTracks parent, SetSpan sets, bool isReversed)
    {
        if (parent._lastIndefiniteSets.Count == 0)
        {
            return;
        }

        _lastIndefiniteSets.Add(NoSet);
        for (var i = 0; i < sets.End - sets.Start; i++)
        {
            var index = isReversed
                ? sets.End - i - 1
                : sets.Start + i;

            // The number only changes after a set whose size is not known.
            var isIndefinite = parent._lastIndefiniteSets[index + 1] != parent._lastIndefiniteSets[index];
            var lastIndefiniteSet = isIndefinite
                ? i
                : _lastIndefiniteSets[^1];
            _lastIndefiniteSets.Add(lastIndefiniteSet);
        }
    }

    private LayoutUnit GetTrackStart(int line)
    {
        var range = Ranges[FindRange(line)];
        return _offsets[range.FirstSet] + GetOffsetInRange(range, line - range.Start);
    }

    private LayoutUnit GetTrackEnd(int line)
    {
        var index = FindRange(line - 1);
        var range = Ranges[index];
        var offset = line == range.End
            ? _offsets[range.EndSet]
            : _offsets[range.FirstSet] + GetOffsetInRange(range, line - range.Start);

        // The offset is that of the next track, except if all tracks so far are collapsed.
        return range.SetCount > 0 || index > 0
            ? offset - Gap
            : offset;
    }

    // The size of the first tracks of a range. The parts of a pixel that remain after the division
    // of a set go to its first tracks.
    private LayoutUnit GetOffsetInRange(TrackRange range, int trackCount)
    {
        if (range.IsCollapsed || trackCount == 0)
        {
            return LayoutUnit.Zero;
        }

        var offset = Gap * trackCount;
        for (var i = 0; i < range.SetCount; i++)
        {
            var set = range.FirstSet + i;
            var setTrackCount = GetSetTrackCount(set);
            var size = (_offsets[set + 1] - _offsets[set] - (Gap * setTrackCount)).ClampNegativeToZero();
            var (quotient, remainder) = int.DivRem(size.RawValue, setTrackCount);
            var count = trackCount / range.SetCount;
            if (trackCount % range.SetCount > i)
            {
                count++;
            }

            offset += LayoutUnit.FromRawValue(((long)count * quotient) + int.Min(count, remainder));
        }

        return offset;
    }
}
