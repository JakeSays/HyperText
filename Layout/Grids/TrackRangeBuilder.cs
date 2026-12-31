// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;

namespace HyperText.Layout.Grids;

// Divides the tracks of a grid at the edges of all items and of all parts of the list in the style.
internal sealed class TrackRangeBuilder
{
    private readonly ImmutableArray<TrackRepeater> _repeaters;
    private readonly TrackRepeater _automaticTracks;
    private readonly int _repetitions;

    // How many tracks are before the first one of the style
    private readonly int _offset;
    private readonly List<int> _starts = [];
    private readonly List<int> _ends = [];

    public TrackRangeBuilder(GridStyle style, GridAxis axis, int repetitions, int offset)
    {
        // The word "subgrid" only has an effect inside of another grid.
        var tracks = style.GetTracks(axis);
        _repeaters = tracks.IsSubgrid
            ? []
            : tracks.Repeaters;
        _automaticTracks = style.GetAutomaticTracks(axis);
        _repetitions = repetitions;
        _offset = offset;
        var line = offset;
        foreach (var repeater in _repeaters)
        {
            var count = GetTrackCount(repeater);
            if (count > 0)
            {
                Add(line, line + count);
                line += count;
            }
        }

        // The areas can have more rows or columns than the list of the tracks.
        var areaEnd = offset + (style.Areas?.GetTrackCount(axis) ?? 0);
        if (line < areaEnd)
        {
            Add(line, areaEnd);
        }
    }

    public void Add(GridSpan span)
    {
        Add(span.Start, span.End);
    }

    public ImmutableArray<TrackRange> Build()
    {
        _starts.Sort();
        _ends.Sort();
        var ranges = ImmutableArray.CreateBuilder<TrackRange>();
        var startIndex = 0;
        var endIndex = 0;
        var openCount = 0;
        var line = 0;
        var set = 0;

        // The current part of the list. Before the first one and after the last one, the grid
        // creates its own tracks.
        int? repeaterIndex = null;
        var repeaterStart = _offset;
        int? nextRepeaterStart = _repeaters.IsEmpty
            ? null
            : _offset;
        while (true)
        {
            while (startIndex < _starts.Count && line >= _starts[startIndex])
            {
                startIndex++;
                openCount++;
            }

            while (endIndex < _ends.Count && line >= _ends[endIndex])
            {
                endIndex++;
                openCount--;
            }

            if (endIndex >= _ends.Count)
            {
                return ranges.DrainToImmutable();
            }

            while (line == nextRepeaterStart)
            {
                repeaterStart = line;
                repeaterIndex = repeaterIndex is { } index
                    ? index + 1
                    : 0;
                if (repeaterIndex == _repeaters.Length)
                {
                    repeaterIndex = null;
                    nextRepeaterStart = null;
                    break;
                }

                nextRepeaterStart += GetTrackCount(_repeaters[repeaterIndex.Value]);
            }

            var end = startIndex < _starts.Count
                ? int.Min(_starts[startIndex], _ends[endIndex])
                : _ends[endIndex];
            var range = CreateRange(line, end - line, set, repeaterIndex, repeaterStart, openCount);
            ranges.Add(range);
            line = end;
            set += range.SetCount;
        }
    }

    private TrackRange CreateRange(int line, int trackCount, int set, int? repeaterIndex, int repeaterStart, int openCount)
    {
        if (repeaterIndex is { } index)
        {
            var repeater = _repeaters[index];
            var size = repeater.TrackCount;
            var offset = (line - repeaterStart) % size;

            // Only the list itself contains these tracks, so nothing is in them.
            return repeater.Kind is TrackRepeatKind.AutoFit && openCount == 1
                ? new TrackRange(line, trackCount, set, 0, index, offset, TrackTraits.Collapsed)
                : new TrackRange(line, trackCount, set, int.Min(size, trackCount), index, offset, TrackTraits.None);
        }

        // The sizes also repeat before the first track of the style, and the last of them is next
        // to it.
        var automaticSize = _automaticTracks.TrackCount;
        var automaticOffset = (line + automaticSize - (repeaterStart % automaticSize)) % automaticSize;
        return new TrackRange(line, trackCount, set, int.Min(automaticSize, trackCount), 0, automaticOffset, TrackTraits.Implicit);
    }

    private int GetTrackCount(TrackRepeater repeater)
    {
        return repeater.TrackCount * repeater.GetCount(_repetitions);
    }

    private void Add(int start, int end)
    {
        _starts.Add(start);
        _ends.Add(end);
    }
}
