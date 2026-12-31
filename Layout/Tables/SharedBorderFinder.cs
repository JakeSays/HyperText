// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Borders;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Finds the places of the borders that the cells of a table share, with the property
// "border-collapse".
internal sealed class SharedBorderFinder
{
    private readonly BoxFragment _table;
    private readonly PhysicalOffset _offset;
    private readonly TableParts _parts;
    private readonly TableBorders _borders;
    private readonly List<PlacedRule> _result = [];

    private SharedBorderFinder(BoxFragment table, PhysicalOffset offset, TableParts parts, TableBorders borders)
    {
        _table = table;
        _offset = offset;
        _parts = parts;
        _borders = borders;
    }

    // The borders on this page in the order of drawing. The offset is that of the table.
    public static List<PlacedRule> Find(BoxFragment table, PhysicalOffset offset)
    {
        if (table.Table is not { SharedBorders: { EdgesPerRow: > 0 } borders } parts)
        {
            return [];
        }

        var finder = new SharedBorderFinder(table, offset, parts, borders);
        finder.AddSections();
        return finder._result;
    }

    private void AddSections()
    {
        // As in Chrome, the borders do not follow sticky rows and sections.
        var sections = new List<FragmentLink>();
        foreach (var child in _table.OriginalChildren)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                sections.Add(child);
            }
        }

        // The border between two sections belongs to the first one.
        int? finishedRow = null;
        var allSections = ((LayoutTable)_table.Node).Grid.Sections;
        var sectionIndex = 0;
        var startRow = 0;
        for (var i = 0; i < sections.Count; i++)
        {
            while (allSections[sectionIndex] != sections[i].Fragment.Node)
            {
                startRow += allSections[sectionIndex].Children.Count;
                sectionIndex++;
            }

            var rows = new SectionRows(sections[i].Fragment, startRow);
            if (rows.Offsets.Count == 0)
            {
                continue;
            }

            AddSection(sections[i], rows, i == 0, i == sections.Count - 1, finishedRow);
            finishedRow = rows.IsEndBroken
                ? null
                : rows.Start + rows.Offsets.Count - 1;
        }
    }

    // The last argument is the row whose upper border already belongs to the previous section.
    private void AddSection(FragmentLink section, SectionRows rows, bool isFirstSection, bool isLastSection, int? finishedRow)
    {
        var direction = _table.Style.Direction;

        // If the table continues, both pages show a half of the border between the rows.
        var totalRowCount = _borders.EdgeCount / _borders.EdgesPerRow;
        var hasRowsBefore = isFirstSection && rows.Start > 0;
        var hasRowsAfter = isLastSection && rows.Start + rows.Offsets.Count < totalRowCount;
        for (var index = rows.Start * _borders.EdgesPerRow; index < _borders.EdgeCount; index++)
        {
            var edge = new SharedEdge(_borders, index);
            var row = edge.Row - rows.Start;
            if (row >= rows.Offsets.Count)
            {
                break;
            }

            var lastRow = edge.IsInline
                ? row
                : row + 1;
            if (!edge.IsVisible || lastRow >= rows.Offsets.Count || FindColumnOffset(edge.Column) is not { } columnOffset)
            {
                continue;
            }

            var isStart = row == 0;
            var isEnd = lastRow == rows.Offsets.Count - 1;
            var hasBrokenStart = isStart && rows.IsStartBroken;
            var hasBrokenEnd = isEnd && rows.IsEndBroken;
            var isAtPageStart = isStart && hasRowsBefore;
            var isAtPageEnd = isEnd && hasRowsAfter;
            edge.FindJoints(isAtPageStart, isAtPageEnd, out var start, out var end);
            var half = edge.Width / 2;
            LogicalRect rect;
            if (edge.IsInline)
            {
                if (edge.Row == finishedRow || hasBrokenStart || hasBrokenEnd || FindColumnOffset(edge.Column + 1) is not { } columnEnd)
                {
                    continue;
                }

                var inlineStart = columnOffset + GetDistance(start, start.Size.Inline, true);
                var inlineEnd = columnEnd + GetDistance(end, end.Size.Inline, false);
                var blockStart = isAtPageStart
                    ? rows.Offsets[row]
                    : rows.Offsets[row] - half;
                var blockSize = isAtPageStart || isAtPageEnd
                    ? half
                    : edge.Width;
                rect = new LogicalRect(new LogicalOffset(inlineStart, blockStart), new LogicalSize(inlineEnd - inlineStart, blockSize));
            }
            else
            {
                // In the middle of a row, no other border meets this one.
                var blockStart = hasBrokenStart
                    ? rows.Offsets[row]
                    : rows.Offsets[row] + GetDistance(start, start.Size.Block, true);
                var blockEnd = hasBrokenEnd
                    ? rows.Offsets[row + 1]
                    : rows.Offsets[row + 1] + GetDistance(end, end.Size.Block, false);
                rect = new LogicalRect(new LogicalOffset(columnOffset - half, blockStart), new LogicalSize(edge.Width, blockEnd - blockStart));
            }

            var area = PaintRect.Snap(direction.ToPhysical(rect, section.Fragment.Size).Move(_offset + section.Offset));
            var side = edge.IsInline == direction.IsHorizontal
                ? BoxSide.Top
                : BoxSide.Left;
            _result.Add(new PlacedRule(area, side, edge.LineStyle, edge.Edge.Color));
        }
    }

    // A border that covers the place where it meets others is longer by half of their width, and
    // any other one is shorter.
    private static LayoutUnit GetDistance(SharedJoint joint, LayoutUnit size, bool isStart)
    {
        return joint.IsCovered == isStart
            ? -(size / 2)
            : size / 2;
    }

    // The start of a column, or the end of the last one
    private LayoutUnit? FindColumnOffset(int column)
    {
        var columns = _parts.Columns;
        if (column < columns.Length)
        {
            return columns[column].Offset;
        }

        if (columns.IsEmpty)
        {
            return column == 0
                ? LayoutUnit.Zero
                : null;
        }

        return column == columns.Length
            ? columns[^1].Offset + columns[^1].Size
            : null;
    }
}
