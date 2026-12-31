// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Grids;

// Finds the places of all items in a grid. See
// https://drafts.csswg.org/css-grid/#auto-placement-algo.
internal sealed class ItemPlacer
{
    private const int CancellationInterval = 256;

    private readonly GridLineResolver _lines;
    private readonly GridAxis _majorAxis;
    private readonly GridAxis _minorAxis;
    private readonly bool _isDense;
    private readonly GridArea[] _areas;
    private readonly LinkedList<PlacedArea> _placedAreas = [];
    private int _columnOffset;
    private int _rowOffset;

    // The last line for the search. Items that need more space move it.
    private int _minorEnd;

    private ItemPlacer(GridStyle style, GridLineResolver lines, int itemCount)
    {
        _lines = lines;
        _majorAxis = style.MajorAxis;
        _minorAxis = _majorAxis.Opposite;
        _isDense = style.IsDense;
        _areas = new GridArea[itemCount];
    }

    public static GridPlacement Place(
        GridStyle style,
        GridLineResolver lines,
        List<LayoutBox> items,
        CancellationToken cancellationToken)
    {
        var placer = new ItemPlacer(style, lines, items.Count);
        placer.Place(items, cancellationToken);
        return new GridPlacement(lines, ImmutableArray.Create(placer._areas), placer._columnOffset, placer._rowOffset);
    }

    private void Place(List<LayoutBox> items, CancellationToken cancellationToken)
    {
        ResolveLines(items);
        var lockedItems = new List<int>();
        var freeItems = new List<int>();
        PlaceDefiniteItems(lockedItems, freeItems);
        if (lockedItems.Count > 0 || freeItems.Count > 0)
        {
            PlaceItemsInRows(lockedItems, cancellationToken);
            FitIntoSubgrid(GridAxis.Columns);
            FitIntoSubgrid(GridAxis.Rows);
            PlaceFreeItems(freeItems, cancellationToken);
        }

        FitIntoSubgrid(GridAxis.Columns);
        FitIntoSubgrid(GridAxis.Rows);
    }

    private void ResolveLines(List<LayoutBox> items)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var columns = _lines.Resolve(items[i].Style, GridAxis.Columns);
            var rows = _lines.Resolve(items[i].Style, GridAxis.Rows);
            _areas[i] = new GridArea(columns, rows);

            // An item before the first track of the style creates more tracks there.
            if (columns.IsRelative)
            {
                _columnOffset = int.Max(_columnOffset, -columns.Start);
            }

            if (rows.IsRelative)
            {
                _rowOffset = int.Max(_rowOffset, -rows.Start);
            }
        }

        _minorEnd = GetExplicitEnd(_minorAxis);
    }

    // Places all items whose row and column are in the style.
    private void PlaceDefiniteItems(List<int> lockedItems, List<int> freeItems)
    {
        var placedAreas = new List<PlacedArea>();
        for (var i = 0; i < _areas.Length; i++)
        {
            var major = MakeFinal(_areas[i].GetSpan(_majorAxis), _majorAxis);
            var minor = MakeFinal(_areas[i].GetSpan(_minorAxis), _minorAxis);
            _areas[i] = _areas[i].ReplaceSpan(_majorAxis, major).ReplaceSpan(_minorAxis, minor);
            _minorEnd = int.Max(_minorEnd, minor.End);
            if (major.IsAutomatic)
            {
                freeItems.Add(i);
            }
            else if (minor.IsAutomatic)
            {
                lockedItems.Add(i);
            }
            else
            {
                placedAreas.Add(new PlacedArea(_areas[i], _majorAxis));
            }
        }

        LimitToSubgrid();
        placedAreas.Sort(static (first, second) => first.Start.CompareTo(second.Start));
        foreach (var area in placedAreas)
        {
            _placedAreas.AddLast(area);
        }
    }

    // Finds the column of each item whose row is in the style.
    private void PlaceItemsInRows(List<int> items, CancellationToken cancellationToken)
    {
        // The end of the last item in each row. Only with the word "dense", an item can precede an
        // earlier one.
        var ends = new Dictionary<int, int>();
        for (var i = 0; i < items.Count; i++)
        {
            CheckCancellation(i, cancellationToken);
            var area = _areas[items[i]];
            var major = area.GetSpan(_majorAxis);
            var minorSize = int.Min(area.GetSpan(_minorAxis).Size, _minorEnd);
            var cursor = new PlacementCursor(_placedAreas);
            cursor.MoveToMajorLine(major.Start);
            if (!_isDense && ends.TryGetValue(major.Start, out var end))
            {
                cursor.MoveToMinorLine(end);
            }

            cursor.MoveToFreePlace(major.Size, minorSize, _minorEnd, CursorLimit.KeepMajorLine);
            var minorEnd = cursor.MinorLine + minorSize;
            ends[major.Start] = minorEnd;
            _minorEnd = int.Max(_minorEnd, minorEnd);
            LimitToSubgrid();
            _areas[items[i]] = area.ReplaceSpan(_minorAxis, GridSpan.CreateFinal(cursor.MinorLine, minorEnd));
            cursor.Insert(new PlacedArea(_areas[items[i]], _majorAxis));
        }
    }

    private void PlaceFreeItems(List<int> items, CancellationToken cancellationToken)
    {
        var cursor = new PlacementCursor(_placedAreas);
        for (var i = 0; i < items.Count; i++)
        {
            CheckCancellation(i, cancellationToken);
            var area = _areas[items[i]];
            var majorSize = area.GetSpan(_majorAxis).Size;
            var minor = area.GetSpan(_minorAxis);
            if (minor.IsAutomatic)
            {
                var minorSize = int.Min(minor.Size, _minorEnd);
                cursor.MoveToFreePlace(majorSize, minorSize, _minorEnd, CursorLimit.None);
                minor = GridSpan.CreateFinal(cursor.MinorLine, cursor.MinorLine + minorSize);
            }
            else
            {
                cursor.MoveToMinorLine(minor.Start);
                cursor.MoveToFreePlace(majorSize, minor.Size, _minorEnd, CursorLimit.KeepMinorLine);
            }

            var major = GridSpan.CreateFinal(cursor.MajorLine, cursor.MajorLine + majorSize);
            _areas[items[i]] = area.ReplaceSpan(_majorAxis, major).ReplaceSpan(_minorAxis, minor);
            cursor.Insert(new PlacedArea(_areas[items[i]], _majorAxis));
            if (_isDense)
            {
                cursor = new PlacementCursor(_placedAreas);
            }
        }
    }

    // A subgrid cannot create tracks, so items outside of it move to its edge.
    private void FitIntoSubgrid(GridAxis axis)
    {
        if (_lines.FindSubgridSize(axis) is not { } size)
        {
            return;
        }

        var offset = GetOffset(axis);
        for (var i = 0; i < _areas.Length; i++)
        {
            var span = _areas[i].GetSpan(axis);
            if (span.IsFinal)
            {
                var start = int.Clamp(span.Start - offset, 0, size - 1);
                var end = int.Clamp(span.End - offset, 1, size);
                _areas[i] = _areas[i].ReplaceSpan(axis, GridSpan.CreateFinal(start, end));
            }
        }

        if (axis is GridAxis.Columns)
        {
            _columnOffset = 0;
        }
        else
        {
            _rowOffset = 0;
        }
    }

    private void LimitToSubgrid()
    {
        if (_lines.FindSubgridSize(_minorAxis) is not null)
        {
            _minorEnd = int.Min(_minorEnd, GetExplicitEnd(_minorAxis));
        }
    }

    private GridSpan MakeFinal(GridSpan span, GridAxis axis)
    {
        return span.IsAutomatic
            ? span
            : span.Move(GetOffset(axis));
    }

    private int GetExplicitEnd(GridAxis axis)
    {
        return GetOffset(axis) + _lines.GetExplicitTrackCount(axis);
    }

    private int GetOffset(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columnOffset
            : _rowOffset;
    }

    private static void CheckCancellation(int index, CancellationToken cancellationToken)
    {
        if (index % CancellationInterval == 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
        }
    }
}
