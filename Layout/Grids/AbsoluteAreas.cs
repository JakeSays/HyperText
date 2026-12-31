// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Grids;

// The areas for absolute boxes that relate to a grid. Such a box can also have lines in its style,
// but it cannot create new tracks.
internal sealed class AbsoluteAreas
{
    private readonly GridSubtree _grid;

    public AbsoluteAreas(GridSubtree grid)
    {
        _grid = grid;
    }

    // The area with all tracks of the grid
    public LogicalRect GetGridArea()
    {
        var columns = _grid.Tracks.GetTracks(GridAxis.Columns);
        var rows = _grid.Tracks.GetTracks(GridAxis.Rows);
        var start = new LogicalOffset(columns.GetLineStart(0), rows.GetLineStart(0));
        var size = new LogicalSize(columns.GetLineEnd(columns.EndLine) - start.Inline, rows.GetLineEnd(rows.EndLine) - start.Block);
        return new LogicalRect(start, size);
    }

    // If the style lacks a line for an edge, the edge is that of the grid with its padding, which
    // is the second argument.
    public LogicalRect GetArea(LayoutBox box, LogicalRect paddingBox)
    {
        var flex = box.Style.Flex;
        var offset = paddingBox.Offset;
        var size = paddingBox.Size;
        FindLines(GridAxis.Columns, !GridLine.Create(flex.GridColumnStart).IsAutomatic, !GridLine.Create(flex.GridColumnEnd).IsAutomatic, out var start, out var end);
        if (start is { } inlineStart)
        {
            size.Inline = (size.Inline - (inlineStart - offset.Inline)).ClampNegativeToZero();
            offset.Inline = inlineStart;
        }

        if (end is { } inlineEnd)
        {
            size.Inline = (inlineEnd - offset.Inline).ClampNegativeToZero();
        }

        FindLines(GridAxis.Rows, !GridLine.Create(flex.GridRowStart).IsAutomatic, !GridLine.Create(flex.GridRowEnd).IsAutomatic, out start, out end);
        if (start is { } blockStart)
        {
            size.Block = (size.Block - (blockStart - offset.Block)).ClampNegativeToZero();
            offset.Block = blockStart;
        }

        if (end is { } blockEnd)
        {
            size.Block = (blockEnd - offset.Block).ClampNegativeToZero();
        }

        return new LogicalRect(offset, size);

        // The results are null for lines outside of the grid.
        void FindLines(GridAxis axis, bool hasStart, bool hasEnd, out LayoutUnit? startOffset, out LayoutUnit? endOffset)
        {
            startOffset = null;
            endOffset = null;
            var span = _grid.Placement.Lines.Resolve(box.Style, axis);
            if (span.IsAutomatic)
            {
                return;
            }

            var tracks = _grid.Tracks.GetTracks(axis);
            span = span.Move(_grid.Placement.GetOffset(axis));
            if (hasStart && span.Start >= 0 && span.Start <= tracks.EndLine)
            {
                startOffset = tracks.GetLineStart(span.Start);
            }

            if (hasEnd && span.End >= 0 && span.End <= tracks.EndLine)
            {
                endOffset = tracks.GetLineEnd(span.End);
            }
        }
    }
}
