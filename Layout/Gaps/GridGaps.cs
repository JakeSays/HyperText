// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;

namespace Std.Html.Layout.Gaps;

// The gaps between the tracks of a grid. Their places are only calculated when something needs them, because a grid can have millions of
// tracks.
internal sealed class GridGaps : GapGeometry
{
    private readonly GridSubtree _grid;
    private readonly int _columnCount;
    private readonly int _rowCount;
    private GridGapLines? _columnGaps;
    private GridGapLines? _rowGaps;

    // For each cell, the line at which the last of its items ends, or zero if the cell is empty
    private int[]? _columnEnds;
    private int[]? _rowEnds;

    public override LogicalRect Content
    {
        get
        {
            var columns = _grid.Tracks.GetTracks(GridAxis.Columns);
            var rows = _grid.Tracks.GetTracks(GridAxis.Rows);
            return new LogicalRect(new LogicalOffset(columns.StartOffset, rows.StartOffset), new LogicalSize(columns.GetSize(), rows.GetSize()));
        }
    }

    public override CssValueKeyword NormalVisibility => CssValueKeyword.All;

    public override long CellCount
    {
        get
        {
            var count = (long)_columnCount * _rowCount;
            foreach (var area in _grid.Placement.Areas)
            {
                count += (long)area.Columns.Size * area.Rows.Size;
            }

            return count;
        }
    }

    public GridGaps(GridSubtree grid)
    {
        _grid = grid;
        _columnCount = grid.Tracks.GetTracks(GridAxis.Columns).EndLine;
        _rowCount = grid.Tracks.GetTracks(GridAxis.Rows).EndLine;
    }

    public override int GetCount(GridAxis axis)
    {
        return GetGaps(axis).Count;
    }

    public override LayoutUnit GetCenter(GridAxis axis, int gap)
    {
        return GetGaps(axis).GetCenter(gap);
    }

    public override LayoutUnit GetCrossingSize(GridAxis axis)
    {
        return _grid.Tracks.GetTracks(axis.Opposite).Gap;
    }

    public override int GetValueIndex(GridAxis axis, int gap)
    {
        return gap;
    }

    // As in Chromium, a collapsed track counts as a part, although there is not a gap beside it.
    public override GapState GetState(GridAxis axis, int gap, int part)
    {
        var partCount = axis is GridAxis.Columns
            ? _rowCount
            : _columnCount;
        if (part >= partCount)
        {
            return GapState.None;
        }

        var line = GetGaps(axis).GetLine(gap);
        var endBefore = GetEnd(axis, line - 1, part);
        if (endBefore > line)
        {
            return GapState.Blocked;
        }

        var state = GapState.None;
        if (endBefore == 0)
        {
            state |= GapState.EmptyBefore;
        }

        if (GetEnd(axis, line, part) == 0)
        {
            state |= GapState.EmptyAfter;
        }

        return state;
    }

    // Every gap crosses all of those in the other direction.
    public override void FindCrossings(GridAxis axis, int gap, List<GapCrossing> crossings)
    {
        var others = GetGaps(axis.Opposite);
        crossings.Add(GapCrossing.CreateEdge(others.Start, GetState(axis, gap, 0)));
        for (var i = 0; i < others.Count; i++)
        {
            crossings.Add(GapCrossing.Create(others.GetCenter(i), others.Size, i, GetState(axis, gap, i + 1)));
        }

        crossings.Add(GapCrossing.CreateEdge(others.End));
    }

    private GridGapLines GetGaps(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnGaps ??= new GridGapLines(_grid.Tracks.GetTracks(GridAxis.Columns))
            : _rowGaps ??= new GridGapLines(_grid.Tracks.GetTracks(GridAxis.Rows));
    }

    // The end of the last item in a cell. The numbers are that of a track in the direction of the axis, and that of one across it.
    private int GetEnd(GridAxis axis, int track, int crossingTrack)
    {
        if (axis is GridAxis.Columns)
        {
            _columnEnds ??= FindEnds(GridAxis.Columns);
            return _columnEnds[(crossingTrack * _columnCount) + track];
        }

        _rowEnds ??= FindEnds(GridAxis.Rows);
        return _rowEnds[(track * _columnCount) + crossingTrack];
    }

    private int[] FindEnds(GridAxis axis)
    {
        var ends = new int[_columnCount * _rowCount];
        foreach (var area in _grid.Placement.Areas)
        {
            var end = area.GetSpan(axis).End;
            for (var row = area.Rows.Start; row < area.Rows.End; row++)
            {
                for (var column = area.Columns.Start; column < area.Columns.End; column++)
                {
                    var index = (row * _columnCount) + column;
                    ends[index] = int.Max(ends[index], end);
                }
            }
        }

        return ends;
    }
}
