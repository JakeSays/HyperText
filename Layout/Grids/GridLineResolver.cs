// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// Finds the lines that the style of an item refers to. A subgrid also knows the names of the lines
// in the grid around it.
internal sealed class GridLineResolver
{
    private readonly GridStyle _style;
    private readonly ParentGrid? _parent;
    private readonly Dictionary<string, LineSet> _columnLines = new(StringComparer.Ordinal);
    private readonly Dictionary<string, LineSet> _rowLines = new(StringComparer.Ordinal);

    // How often the tracks in "repeat(auto-fill, …)" repeat
    public int ColumnRepetitions { get; }

    public int RowRepetitions { get; }

    public GridLineResolver(GridStyle style, int columnRepetitions, int rowRepetitions, ParentGrid? parent = null)
    {
        _style = style;
        _parent = parent;
        ColumnRepetitions = columnRepetitions;
        RowRepetitions = rowRepetitions;
    }

    public int GetRepetitions(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? ColumnRepetitions
            : RowRepetitions;
    }

    // The number of tracks that the grid inherits from the grid around it, or null if it has its
    // own ones
    public int? FindSubgridSize(GridAxis axis)
    {
        return _parent?.FindSpan(axis)?.Size;
    }

    // The number of tracks in the style. Items outside of them create more.
    public int GetExplicitTrackCount(GridAxis axis)
    {
        if (FindSubgridSize(axis) is { } size)
        {
            return size;
        }

        var tracks = _style.GetTracks(axis);
        var count = (long)tracks.FixedTrackCount;
        if (tracks is { IsSubgrid: false, AutomaticRepeater: { } repeater })
        {
            count += (long)repeater.TrackCount * GetRepetitions(axis);
        }

        var areaCount = _style.Areas?.GetTrackCount(axis) ?? 0;
        return (int)long.Min(long.Max(count, areaCount), GridSpan.MaximumTrackCount);
    }

    // The lines around an item. The span is automatic if the style leaves the place to the grid.
    public GridSpan Resolve(ComputedStyle item, GridAxis axis)
    {
        var startValue = axis is GridAxis.Columns
            ? item.Flex.GridColumnStart
            : item.Flex.GridRowStart;
        var endValue = axis is GridAxis.Columns
            ? item.Flex.GridColumnEnd
            : item.Flex.GridRowEnd;
        var start = GridLine.Create(startValue);
        var end = GridLine.Create(endValue);
        if (start.IsSpan && end.IsSpan)
        {
            end = GridLine.Automatic;
        }

        // If the opposite side lacks a line, the search for the name in a span does not have a
        // start.
        if (start.IsAutomatic && end is { IsSpan: true, Name: not null })
        {
            end = GridLine.SingleTrack;
        }

        if (end.IsAutomatic && start is { IsSpan: true, Name: not null })
        {
            start = GridLine.SingleTrack;
        }

        if (start.DependsOnOppositeEdge && end.DependsOnOppositeEdge)
        {
            var size = 1;
            if (start.IsSpan)
            {
                size = start.Number;
            }
            else if (end.IsSpan)
            {
                size = end.Number;
            }

            return GridSpan.CreateAutomatic(size);
        }

        if (start.DependsOnOppositeEdge)
        {
            var endLine = FindLine(end, axis, false);
            return GridSpan.CreateRelative(FindLineBefore(start, axis, endLine), endLine);
        }

        var startLine = FindLine(start, axis, true);
        if (end.DependsOnOppositeEdge)
        {
            return GridSpan.CreateRelative(startLine, FindLineAfter(end, axis, startLine));
        }

        var lastLine = FindLine(end, axis, false);
        return lastLine < startLine
            ? GridSpan.CreateRelative(lastLine, startLine)
            : GridSpan.CreateRelative(startLine, lastLine);
    }

    // Finds the nth line that is not before another one. All lines after the last one of the grid
    // count as if they had the name.
    private static int FindNext(LineSet lines, int start, int count, int lastLine)
    {
        var line = int.Max(start, 0);
        var remaining = count;
        while (lines.FindNext(line) is { } next && next <= lastLine)
        {
            remaining--;
            if (remaining == 0)
            {
                return next;
            }

            line = next + 1;
        }

        return int.Max(line, lastLine + 1) + remaining - 1;
    }

    private static int FindPrevious(LineSet lines, int end, int count, int lastLine)
    {
        var line = int.Min(end, lastLine);
        var remaining = count;
        while (lines.FindPrevious(line) is { } previous && previous >= 0)
        {
            remaining--;
            if (remaining == 0)
            {
                return previous;
            }

            line = previous - 1;
        }

        return int.Min(line, -1) - remaining + 1;
    }

    private int FindLine(GridLine line, GridAxis axis, bool isStart)
    {
        var lastLine = GetExplicitTrackCount(axis);
        if (line.Name is not { } name)
        {
            return line.Number > 0
                ? line.Number - 1
                : lastLine + line.Number + 1;
        }

        if (line.Kind is GridLineKind.Name)
        {
            // The name of an area comes first, or that of a line with this suffix.
            var suffix = isStart
                ? GridTemplateAreas.StartSuffix
                : GridTemplateAreas.EndSuffix;
            return FindLines(name + suffix, axis).FindNext(0)
                ?? FindLines(name, axis).FindNext(0)
                ?? lastLine + 1;
        }

        var lines = FindLines(name, axis);
        return line.Number > 0
            ? FindNext(lines, 0, line.Number, lastLine)
            : FindPrevious(lines, lastLine, -line.Number, lastLine);
    }

    // The start of an item whose end is known
    private int FindLineBefore(GridLine line, GridAxis axis, int end)
    {
        if (line.IsAutomatic)
        {
            return end - 1;
        }

        return line.Name is { } name
            ? FindPrevious(FindLines(name, axis), end - 1, line.Number, GetExplicitTrackCount(axis))
            : end - line.Number;
    }

    private int FindLineAfter(GridLine line, GridAxis axis, int start)
    {
        if (line.IsAutomatic)
        {
            return start + 1;
        }

        return line.Name is { } name
            ? FindNext(FindLines(name, axis), start + 1, line.Number, GetExplicitTrackCount(axis))
            : start + line.Number;
    }

    private LineSet FindLines(string name, GridAxis axis)
    {
        var knownLines = axis is GridAxis.Columns
            ? _columnLines
            : _rowLines;
        if (!knownLines.TryGetValue(name, out var lines))
        {
            lines = CollectLines(name, axis);
            knownLines.Add(name, lines);
        }

        return lines;
    }

    private LineSet CollectLines(string name, GridAxis axis)
    {
        var lines = FindTrackLines(name, axis);
        AddAreaLines(lines, name, axis);
        return lines;
    }

    // The lines with a name in "grid-template-columns" or "grid-template-rows". A subgrid also has
    // the names of the grid around it.
    private LineSet FindTrackLines(string name, GridAxis axis)
    {
        var lines = new LineSet();
        AddTrackLines(lines, name, axis);
        if (_parent?.FindSpan(axis) is { } span)
        {
            var parentLines = new LineSet();
            parentLines.Add(_parent.Lines.FindTrackLines(name, _parent.GetParentAxis(axis)), span.Start, span.End, -span.Start);
            foreach (var series in parentLines.Series)
            {
                var ownSeries = _parent.IsReversed(axis)
                    ? series.Reverse(span.Size)
                    : series;
                lines.Add(ownSeries);
            }
        }

        return lines;
    }

    private void AddTrackLines(LineSet lines, string name, GridAxis axis)
    {
        var tracks = _style.GetTracks(axis);
        if (tracks.IsSubgrid && FindSubgridSize(axis) is null)
        {
            // The word "subgrid" only has an effect inside of another grid.
            return;
        }

        var names = tracks.Names.Find(name);
        if (tracks.AutomaticRepeater is not { } repeater)
        {
            if (names is not null)
            {
                lines.Add(names, 0, GetExplicitTrackCount(axis), 0);
            }

            return;
        }

        // The names count the automatic part as a single track, but it can have more of them, or
        // none in a subgrid.
        var start = tracks.AutomaticStart;
        var repetitions = GetRepetitions(axis);
        if (names is not null)
        {
            lines.Add(names, 0, start, 0);
            lines.Add(names, start + 1, GridSpan.MaximumTrackCount, (repeater.TrackCount * repetitions) - 1);
        }

        if (repetitions == 0 || tracks.RepeatedNames.Find(name) is not { } repeatedNames)
        {
            return;
        }

        foreach (var series in repeatedNames.Series)
        {
            lines.Add(new LineSeries(start + series.First, repeater.TrackCount, repetitions));
        }
    }

    private void AddAreaLines(LineSet lines, string name, GridAxis axis)
    {
        var isStart = name.EndsWith(GridTemplateAreas.StartSuffix, StringComparison.Ordinal);
        if (!isStart && !name.EndsWith(GridTemplateAreas.EndSuffix, StringComparison.Ordinal))
        {
            return;
        }

        var suffix = isStart
            ? GridTemplateAreas.StartSuffix
            : GridTemplateAreas.EndSuffix;
        var spans = new List<GridSpan>();
        CollectAreaSpans(spans, name[..^suffix.Length], axis);
        foreach (var span in spans)
        {
            var line = isStart
                ? span.Start
                : span.End;
            lines.Add(new LineSeries(line));
        }
    }

    // Finds the rows or columns of an area. An area of the grid around a subgrid ends at the edge
    // of the subgrid.
    private void CollectAreaSpans(List<GridSpan> spans, string name, GridAxis axis)
    {
        if (_style.Areas?.Areas.TryGetValue(name, out var area) is true)
        {
            var span = area.GetSpan(axis);
            if (FindSubgridSize(axis) is { } size)
            {
                span = span.Intersect(0, size);
            }

            spans.Add(span);
        }

        if (_parent?.FindSpan(axis) is not { } outerSpan)
        {
            return;
        }

        var parentSpans = new List<GridSpan>();
        _parent.Lines.CollectAreaSpans(parentSpans, name, _parent.GetParentAxis(axis));
        foreach (var parentSpan in parentSpans)
        {
            if (parentSpan.Start >= outerSpan.End || parentSpan.End <= outerSpan.Start)
            {
                continue;
            }

            var span = parentSpan.Intersect(outerSpan.Start, outerSpan.End).Move(-outerSpan.Start);
            if (_parent.IsReversed(axis))
            {
                span = span.Reverse(outerSpan.Size);
            }

            spans.Add(span);
        }
    }
}
