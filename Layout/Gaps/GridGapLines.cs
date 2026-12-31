// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;

namespace HyperText.Layout.Gaps;

// The gaps between the rows of a grid, or between its columns
internal sealed class GridGapLines
{
    // The numbers of the lines at which the gaps are
    private readonly List<int> _lines = [];
    private readonly List<LayoutUnit> _centers = [];

    // The set of tracks before each gap
    private readonly List<int> _setsBefore = [];

    // The edges of the content. Both are zero if all tracks are collapsed.
    public LayoutUnit Start { get; }

    public LayoutUnit End { get; }

    public LayoutUnit Size { get; }

    public int Count => _lines.Count;

    public GridGapLines(GridTracks tracks)
    {
        Size = tracks.Gap;
        var positions = FindPositions(tracks);
        var hasTrack = false;
        var previousSet = 0;
        foreach (var range in tracks.Ranges)
        {
            if (range.IsCollapsed)
            {
                continue;
            }

            for (var line = range.Start; line < range.End; line++)
            {
                if (hasTrack)
                {
                    _lines.Add(line);
                    _centers.Add(LayoutUnit.FromPixels(positions[line].ToSingle() - (Size.ToSingle() / 2)));
                    _setsBefore.Add(previousSet);
                }

                hasTrack = true;
                previousSet = range.FirstSet + ((line - range.Start) % range.SetCount);
            }
        }

        if (hasTrack)
        {
            Start = positions[0];
            End = positions[^1];
        }
    }

    // Some of the gaps between rows, which are on the same page
    public GridGapLines(GridGapLines source, int firstGap, List<LayoutUnit> centers, LayoutUnit start, LayoutUnit end)
    {
        Size = source.Size;
        Start = start;
        End = end;
        _centers = centers;
        _lines = source._lines.GetRange(firstGap, centers.Count);
        _setsBefore = source._setsBefore.GetRange(firstGap, centers.Count);
    }

    public int GetLine(int gap)
    {
        return _lines[gap];
    }

    public int GetSetBefore(int gap)
    {
        return _setsBefore[gap];
    }

    public LayoutUnit GetCenter(int gap)
    {
        return _centers[gap];
    }

    // The start of each track, and the end of the last one. If a set does not divide equally, the
    // remainder gets lost.
    private static List<LayoutUnit> FindPositions(GridTracks tracks)
    {
        var position = tracks.StartOffset;
        var positions = new List<LayoutUnit>(tracks.EndLine + 1) { position };
        var lastGap = LayoutUnit.Zero;
        var sizes = new List<LayoutUnit>();
        foreach (var range in tracks.Ranges)
        {
            sizes.Clear();
            for (var set = range.FirstSet; set < range.EndSet; set++)
            {
                var trackCount = tracks.GetSetTrackCount(set);
                var size = tracks.GetSetOffset(set + 1) - tracks.GetSetOffset(set) - (tracks.Gap * trackCount);
                sizes.Add(size.ClampNegativeToZero() / trackCount);
            }

            lastGap = sizes.Count == 0
                ? LayoutUnit.Zero
                : tracks.Gap;
            for (var i = 0; i < range.TrackCount; i++)
            {
                if (sizes.Count > 0)
                {
                    position += sizes[i % sizes.Count] + lastGap;
                }

                positions.Add(position);
            }
        }

        positions[^1] -= lastGap;
        return positions;
    }
}
