// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;

namespace Std.Html.Layout.Gaps;

// The gaps between the rows of a grid, or between its columns
internal sealed class GridGapLines
{
    // The numbers of the lines at which the gaps are
    private readonly List<int> _lines = [];
    private readonly List<LayoutUnit> _centers = [];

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
                }

                hasTrack = true;
            }
        }

        if (hasTrack)
        {
            Start = positions[0];
            End = positions[^1];
        }
    }

    public int GetLine(int gap)
    {
        return _lines[gap];
    }

    public LayoutUnit GetCenter(int gap)
    {
        return _centers[gap];
    }

    // The start of each track, and the end of the last one. If a set does not divide equally, the remainder gets lost.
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
