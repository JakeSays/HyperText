// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Layout.Flexbox;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;

namespace Std.Html.Layout.Gaps;

// The gaps between the lines of a flexbox, and those between the items of each line. The latter do not line up.
internal sealed class FlexGaps : GapGeometry
{
    private readonly GridAxis _lineAxis;
    private readonly bool _isReversed;
    private readonly bool _isWrapReversed;
    private readonly ImmutableArray<FlexGapLine> _lines;

    // The number of the first gap in each line
    private readonly ImmutableArray<int> _firstGaps;

    // The line of each gap between two items
    private readonly ImmutableArray<int> _gapLines;
    private readonly LayoutUnit _lineGap;
    private readonly LayoutUnit _start;
    private readonly LayoutUnit _end;

    public override LogicalRect Content
    {
        get
        {
            var lineStart = _lines[0].Start;
            var linesSize = _lines[^1].End - lineStart;
            return _lineAxis is GridAxis.Columns
                ? new LogicalRect(new LogicalOffset(lineStart, _start), new LogicalSize(linesSize, _end - _start))
                : new LogicalRect(new LogicalOffset(_start, lineStart), new LogicalSize(_end - _start, linesSize));
        }
    }

    public override CssValueKeyword NormalVisibility => CssValueKeyword.Between;

    public override long CellCount => _gapLines.Length + _lines.Length;

    // The lines have the order of the screen. The first size is that of the gap between two lines, and the others are the edges of the content
    // in the direction of the items.
    public FlexGaps(FlexStyle style, List<FlexGapLine> lines, LayoutUnit lineGap, LayoutUnit contentStart, LayoutUnit contentEnd)
    {
        _lineAxis = style.IsColumn
            ? GridAxis.Columns
            : GridAxis.Rows;
        _isReversed = style.IsReversed;
        _isWrapReversed = style.IsWrapReversed;
        _lines = [.. lines];
        _lineGap = lineGap;
        _start = LayoutUnit.Min(contentStart, lines[0].FirstOffset);
        _end = contentEnd;
        var firstGaps = ImmutableArray.CreateBuilder<int>(lines.Count);
        var gapLines = ImmutableArray.CreateBuilder<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            firstGaps.Add(gapLines.Count);
            for (var k = 0; k < lines[i].GapCount; k++)
            {
                gapLines.Add(i);
            }

            // As in Chromium, only the last line with a gap counts. In a column, the content always ends at the edge of the box.
            if (!style.IsColumn && (lines[i].GapCount > 0 || i < lines.Count - 1))
            {
                _end = lines[i].GapCount == 0
                    ? contentEnd
                    : LayoutUnit.Max(contentEnd, lines[i].GetCenter(lines[i].GapCount - 1));
            }
        }

        _firstGaps = firstGaps.MoveToImmutable();
        _gapLines = gapLines.DrainToImmutable();
    }

    public override int GetCount(GridAxis axis)
    {
        return axis == _lineAxis
            ? _lines.Length - 1
            : _gapLines.Length;
    }

    public override LayoutUnit GetCenter(GridAxis axis, int gap)
    {
        if (axis == _lineAxis)
        {
            return _lines[gap].End + (_lineGap / 2);
        }

        var line = _gapLines[gap];
        return _lines[line].GetCenter(gap - _firstGaps[line]);
    }

    public override LayoutUnit GetCrossingSize(GridAxis axis)
    {
        if (axis != _lineAxis)
        {
            return _lineGap;
        }

        var size = LayoutUnit.Zero;
        foreach (var line in _lines)
        {
            size = LayoutUnit.Max(size, line.GapSize);
        }

        return size;
    }

    public override int GetValueIndex(GridAxis axis, int gap)
    {
        if (axis == _lineAxis)
        {
            return _isWrapReversed
                ? _lines.Length - 2 - gap
                : gap;
        }

        var line = _gapLines[gap];
        var count = _lines[line].GapCount;
        var index = gap - _firstGaps[line];
        if (_isReversed)
        {
            index = count - 1 - index;
        }

        return _isWrapReversed
            ? _gapLines.Length - _firstGaps[line] - count + index
            : _firstGaps[line] + index;
    }

    // A flexbox does not have empty cells, and its items cannot cover a gap.
    public override GapState GetState(GridAxis axis, int gap, int part)
    {
        return GapState.None;
    }

    public override void FindCrossings(GridAxis axis, int gap, List<GapCrossing> crossings)
    {
        if (axis == _lineAxis)
        {
            crossings.Add(GapCrossing.CreateEdge(_start));
            AddItemGaps(_lines[gap], _lines[gap + 1], crossings);
            crossings.Add(GapCrossing.CreateEdge(_end));
            return;
        }

        // A gap between two items ends at the gaps beside its line.
        var index = _gapLines[gap];
        var line = _lines[index];
        crossings.Add(index == 0
            ? GapCrossing.CreateEdge(line.Start)
            : GapCrossing.Create(line.Start - (_lineGap / 2), _lineGap, index - 1));
        crossings.Add(index == _lines.Length - 1
            ? GapCrossing.CreateEdge(line.End)
            : GapCrossing.Create(GetCenter(_lineAxis, index), _lineGap, index));
    }

    // Adds the gaps between the items on both sides of a gap between two lines.
    private static void AddItemGaps(FlexGapLine before, FlexGapLine after, List<GapCrossing> crossings)
    {
        var beforeIndex = 0;
        var afterIndex = 0;
        var groupCount = 0;
        var first = default(GapCrossing);
        var last = default(GapCrossing);
        while (beforeIndex < before.GapCount || afterIndex < after.GapCount)
        {
            var beforeCenter = beforeIndex < before.GapCount
                ? before.GetCenter(beforeIndex)
                : LayoutUnit.Maximum;
            var afterCenter = afterIndex < after.GapCount
                ? after.GetCenter(afterIndex)
                : LayoutUnit.Maximum;
            var isBefore = beforeIndex < before.GapCount && beforeCenter <= afterCenter;
            if (afterIndex < after.GapCount && afterCenter <= beforeCenter)
            {
                afterIndex++;
            }

            if (isBefore)
            {
                beforeIndex++;
            }

            var current = isBefore
                ? GapCrossing.Create(beforeCenter, before.GapSize, null)
                : GapCrossing.Create(afterCenter, after.GapSize, null);
            if (groupCount > 0 && current.Offset - last.Offset < (last.Size + current.Size) / 2)
            {
                groupCount++;
            }
            else
            {
                AddGroup();
                groupCount = 1;
                first = current;
            }

            last = current;
        }

        AddGroup();

        // Gaps that overlap become a window.
        void AddGroup()
        {
            if (groupCount == 1)
            {
                crossings.Add(first);
            }
            else if (groupCount > 1)
            {
                var size = last.Offset + (last.Size / 2) - (first.Offset - (first.Size / 2));
                crossings.Add(GapCrossing.CreateWindow(first.Offset, first.Size, GapWindow.Start, size));
                crossings.Add(GapCrossing.CreateWindow(last.Offset, last.Size, GapWindow.End, size));
            }
        }
    }
}
