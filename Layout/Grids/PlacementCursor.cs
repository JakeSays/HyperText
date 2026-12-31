// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;

namespace HyperText.Layout.Grids;

// Moves through a grid until a free place is large enough for an item. The areas in the way are in
// the order of their start, so the cursor passes each of them only once.
internal sealed class PlacementCursor
{
    private readonly LinkedList<PlacedArea> _areas;

    // The areas in the current row, and the one that ends first on top
    private readonly PriorityQueue<PlacedArea, GridPosition> _overlappingAreas = new();
    private LinkedListNode<PlacedArea>? _nextArea;
    private GridPosition _position;
    private bool _canSkipToNextEnd = true;

    public int MajorLine => _position.MajorLine;

    public int MinorLine => _position.MinorLine;

    public PlacementCursor(LinkedList<PlacedArea> areas)
    {
        _areas = areas;
        _nextArea = areas.First;
    }

    // Finds the next place that is large enough. All sizes are numbers of tracks.
    public void MoveToFreePlace(int majorSize, int minorSize, int minorEnd, CursorLimit limit)
    {
        var canMoveMinorLine = limit is not CursorLimit.KeepMinorLine;
        var lastStart = limit is CursorLimit.KeepMajorLine
            ? minorEnd
            : minorEnd - minorSize;
        if (_position.MinorLine > lastStart)
        {
            MoveToNextMajorLine(canMoveMinorLine);
        }

        while (true)
        {
            UpdateOverlappingAreas();
            var nextMinorLine = _position.MinorLine;
            foreach (var (area, _) in _overlappingAreas.UnorderedItems)
            {
                if (nextMinorLine < area.End.MinorLine && area.Start.MinorLine < nextMinorLine + minorSize)
                {
                    nextMinorLine = area.End.MinorLine;
                    if (NeedsNextMajorLine(nextMinorLine))
                    {
                        break;
                    }
                }
            }

            if (!FitsAt(nextMinorLine))
            {
                continue;
            }

            for (var node = _nextArea; node is not null; node = node.Next)
            {
                var area = node.Value;
                if (area.Start.MajorLine >= _position.MajorLine + majorSize)
                {
                    // The areas are sorted, so all others start even later.
                    break;
                }

                if (nextMinorLine < area.End.MinorLine
                    && _position.MajorLine < area.End.MajorLine
                    && area.Start.MinorLine < nextMinorLine + minorSize)
                {
                    nextMinorLine = area.End.MinorLine;
                    if (NeedsNextMajorLine(nextMinorLine))
                    {
                        break;
                    }
                }
            }

            if (FitsAt(nextMinorLine))
            {
                return;
            }
        }

        bool NeedsNextMajorLine(int minorLine)
        {
            return minorLine > lastStart || (!canMoveMinorLine && minorLine != _position.MinorLine);
        }

        bool FitsAt(int minorLine)
        {
            if (NeedsNextMajorLine(minorLine))
            {
                MoveToNextMajorLine(canMoveMinorLine);
                return false;
            }

            if (_position.MinorLine == minorLine)
            {
                return true;
            }

            MoveToMinorLine(minorLine);
            return false;
        }
    }

    public void MoveToMajorLine(int line)
    {
        _position = new GridPosition(line, _position.MinorLine);
    }

    // The cursor never moves back, so a line before it means that of the next row.
    public void MoveToMinorLine(int line)
    {
        var majorLine = line < _position.MinorLine
            ? _position.MajorLine + 1
            : _position.MajorLine;
        _position = new GridPosition(majorLine, line);
    }

    // Adds the area of the item that found its place here.
    public void Insert(PlacedArea area)
    {
        _nextArea = _nextArea is null
            ? _areas.AddLast(area)
            : _areas.AddBefore(_nextArea, area);
        MoveToMinorLine(area.End.MinorLine);
        UpdateOverlappingAreas();
    }

    private void UpdateOverlappingAreas()
    {
        while (_overlappingAreas.TryPeek(out var area, out _) && _position >= area.LastOverlap)
        {
            if (_position.MajorLine == area.LastOverlap.MajorLine)
            {
                _canSkipToNextEnd = false;
            }

            _overlappingAreas.Dequeue();
        }

        while (_nextArea is { Value: var next } && next.Start <= _position)
        {
            if (_position.MajorLine <= next.LastOverlap.MajorLine)
            {
                _canSkipToNextEnd = false;
            }

            if (_position < next.LastOverlap)
            {
                _overlappingAreas.Enqueue(next, next.End);
            }

            _nextArea = _nextArea.Next;
        }
    }

    private void MoveToNextMajorLine(bool resetsMinorLine)
    {
        // Nothing can become free before the first of the areas in the way ends.
        var line = _canSkipToNextEnd && _overlappingAreas.Count > 0
            ? _overlappingAreas.Peek().End.MajorLine
            : _position.MajorLine + 1;
        var minorLine = resetsMinorLine
            ? 0
            : _position.MinorLine;
        _position = new GridPosition(line, minorLine);
        _canSkipToNextEnd = true;
    }
}
