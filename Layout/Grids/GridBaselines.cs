// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// Finds the baselines of a grid itself, which a line around it needs. The items that line up in the first row come first, and after them the
// first item in the order of the grid.
internal sealed class GridBaselines
{
    private readonly ComputedStyle _style;
    private readonly CssWritingDirection _direction;
    private GridArea _firstArea;
    private GridArea _lastArea;
    private LayoutUnit? _firstFallback;
    private LayoutUnit? _lastFallback;
    private LayoutUnit? _firstShared;
    private LayoutUnit? _lastShared;

    // The first and the last set of rows with an item in it
    private int _firstSet = int.MaxValue;
    private int _lastSet = -1;

    public LayoutUnit? First => _firstShared ?? _firstFallback;

    public LayoutUnit? Last => _lastShared ?? _lastFallback;

    public GridBaselines(ComputedStyle style, CssWritingDirection direction)
    {
        _style = style;
        _direction = direction;
    }

    public void Add(GridItem item, BoxFragment fragment, LayoutUnit blockOffset)
    {
        if (_firstFallback is null || StartsBefore(item.Area, _firstArea))
        {
            _firstArea = item.Area;
            _firstFallback = blockOffset + Baselines.GetBaseline(fragment, _direction, _style, false);
        }

        if (_lastFallback is null || EndsAfter(item.Area, _lastArea))
        {
            _lastArea = item.Area;
            _lastFallback = blockOffset + Baselines.GetBaseline(fragment, _direction, _style, true);
        }

        var sets = item.GetAxis(GridAxis.Rows).Sets;
        _firstSet = int.Min(_firstSet, sets.Start);
        _lastSet = int.Max(_lastSet, sets.Last);
    }

    // Has to follow after all items.
    public void AddRows(GridTrackData tracks)
    {
        if (tracks.FindBaselines(GridAxis.Rows) is not { } baselines || _lastSet < 0)
        {
            return;
        }

        var rows = tracks.GetTracks(GridAxis.Rows);
        _firstShared = FindBaseline(_firstSet, true) ?? FindBaseline(_firstSet, false);
        _lastShared = FindBaseline(_lastSet, false) ?? FindBaseline(_lastSet, true);

        LayoutUnit? FindBaseline(int set, bool isMajor)
        {
            var baseline = baselines.GetBaseline(set, isMajor);
            if (baseline == LayoutUnit.Minimum)
            {
                return null;
            }

            return isMajor
                ? rows.GetSetOffset(set) + baseline
                : rows.GetSetOffset(set) + rows.GetSize(new SetSpan(set, set + 1)) - baseline;
        }
    }

    private static bool StartsBefore(GridArea first, GridArea second)
    {
        return first.Rows.Start == second.Rows.Start
            ? first.Columns.Start < second.Columns.Start
            : first.Rows.Start < second.Rows.Start;
    }

    // Of two areas with the same end, the later one counts.
    private static bool EndsAfter(GridArea first, GridArea second)
    {
        return first.Rows.End == second.Rows.End
            ? first.Columns.End >= second.Columns.End
            : first.Rows.End > second.Rows.End;
    }
}
