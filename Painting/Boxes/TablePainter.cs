// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Tables;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;
using Std.Html.Style;

namespace Std.Html.Painting.Boxes;

// Draws the parts of tables. The backgrounds of columns, sections and rows are only visible in their cells.
internal sealed class TablePainter
{
    private readonly DisplayListBuilder _list;
    private readonly BoxPainter _boxes;
    private readonly BackgroundPainter _backgrounds;

    public TablePainter(DisplayListBuilder list, BoxPainter boxes, BackgroundPainter backgrounds)
    {
        _list = list;
        _boxes = boxes;
        _backgrounds = backgrounds;
    }

    // Draws the table without its captions, and the backgrounds of its columns.
    public void DrawTable(BoxFragment table, PhysicalOffset offset)
    {
        if (table.Table is not { } parts)
        {
            return;
        }

        var direction = table.Style.Direction;
        if (table.Style.Text.Visibility is CssValueKeyword.Visible)
        {
            var rect = direction.ToPhysical(parts.GridRect, table.Size).Move(offset);
            var area = new BackgroundArea(rect, table.Borders, table.Padding);
            _boxes.Draw(table.Style, area, true, parts.SharedBorders is null);
        }

        foreach (var column in parts.ColumnBoxes)
        {
            if (BackgroundLayer.HasBackground(column.Column.Style))
            {
                DrawColumn(table, offset, parts, column);
            }
        }
    }

    // Draws the background of a section or of a row in all of its cells.
    public void DrawPart(BoxFragment part, PhysicalOffset offset)
    {
        var style = part.Style;
        if (style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var rect = new PhysicalRect(offset, part.Size);
        ShadowPainter.DrawOuter(_list, style, rect);
        if (BackgroundLayer.HasBackground(style))
        {
            VisitCells(part, offset, (cell, cellOffset) => DrawInCell(style, rect, cell, cellOffset));
        }

        ShadowPainter.DrawInner(_list, style, rect);
    }

    public void DrawSharedBorders(BoxFragment table, PhysicalOffset offset)
    {
        if (table.Table is not { SharedBorders: { EdgesPerRow: > 0 } borders } parts)
        {
            return;
        }

        var row = 0;
        var isFirstSection = true;
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is not LayoutTableSection)
            {
                continue;
            }

            var rowOffsets = FindRowOffsets(child.Fragment);
            DrawSharedBorders(table, child.Fragment, offset + child.Offset, parts, borders, row, rowOffsets, isFirstSection);
            row += rowOffsets.Count - 1;
            isFirstSection = false;
        }
    }

    private static void VisitCells(BoxFragment part, PhysicalOffset offset, Action<BoxFragment, PhysicalOffset> visit)
    {
        foreach (var child in part.Children)
        {
            switch (child.Fragment.Node)
            {
                case LayoutTableCell:
                    visit(child.Fragment, offset + child.Offset);
                    break;
                case LayoutTableRow:
                    VisitCells(child.Fragment, offset + child.Offset, visit);
                    break;
                default:
                    break;
            }
        }
    }

    private void DrawInCell(ComputedStyle style, PhysicalRect partRect, BoxFragment cell, PhysicalOffset cellOffset)
    {
        if (cell.Style.Text.Visibility is not CssValueKeyword.Visible)
        {
            return;
        }

        var cellRect = new PhysicalRect(cellOffset, cell.Size);
        var area = new BackgroundArea(cellRect, partRect, default, default, BoxSides.All, false);
        _backgrounds.Draw(style, cell.Style, area);
    }

    private void DrawColumn(BoxFragment table, PhysicalOffset offset, TableParts parts, TableColumnBox column)
    {
        var direction = table.Style.Direction;
        var columnsRect = default(PhysicalRect);
        var isFirst = true;
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                var sectionRect = new PhysicalRect(child.Offset, child.Fragment.Size);
                columnsRect = isFirst
                    ? sectionRect
                    : columnsRect.UniteEvenIfEmpty(sectionRect);
                isFirst = false;
            }
        }

        var logicalRect = new LogicalRect(new LogicalOffset(column.Offset, LayoutUnit.Zero), new LogicalSize(column.Size, parts.ColumnBlockSize));
        var columnRect = direction.ToPhysical(logicalRect, columnsRect.Size).Move(columnsRect.Offset).Move(offset);
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                DrawColumnInSection(child.Fragment, offset + child.Offset, column, columnRect);
            }
        }
    }

    // A cell shows the background of the column that it starts in.
    private void DrawColumnInSection(BoxFragment section, PhysicalOffset offset, TableColumnBox column, PhysicalRect columnRect)
    {
        var tracker = new TableColumnTracker();
        foreach (var row in section.Children)
        {
            if (row.Fragment.Node is not LayoutTableRow)
            {
                continue;
            }

            tracker.StartRow();
            foreach (var child in row.Fragment.Children)
            {
                if (child.Fragment.Node is not LayoutTableCell cell)
                {
                    continue;
                }

                tracker.SkipReservedColumns();
                if (tracker.Column >= column.StartColumn && tracker.Column < column.StartColumn + column.Span)
                {
                    DrawInCell(column.Column.Style, columnRect, child.Fragment, offset + row.Offset + child.Offset);
                }

                tracker.AddCell(cell);
            }

            tracker.EndRow();
        }
    }

    // The start of each row in the section, and the end of the last one
    private static List<LayoutUnit> FindRowOffsets(BoxFragment section)
    {
        var direction = section.Style.Direction;
        var offsets = new List<LayoutUnit>();
        var end = LayoutUnit.Zero;
        foreach (var child in section.Children)
        {
            if (child.Fragment.Node is LayoutTableRow)
            {
                var rect = direction.ToLogical(new PhysicalRect(child.Offset, child.Fragment.Size), section.Size);
                offsets.Add(rect.Offset.Block);
                end = rect.Offset.Block + rect.Size.Block;
            }
        }

        offsets.Add(end);
        return offsets;
    }

    private void DrawSharedBorders(
        BoxFragment table,
        BoxFragment section,
        PhysicalOffset offset,
        TableParts parts,
        TableBorders borders,
        int startRow,
        List<LayoutUnit> rowOffsets,
        bool isFirstSection)
    {
        var direction = table.Style.Direction;
        for (var index = startRow * borders.EdgesPerRow; index < borders.EdgeCount; index++)
        {
            var edge = new SharedEdge(borders, index);
            var row = edge.Row - startRow;
            if (row >= rowOffsets.Count)
            {
                break;
            }

            // The border between two sections belongs to the first one.
            var isOutside = edge.IsInline
                ? row == 0 && !isFirstSection
                : row + 1 >= rowOffsets.Count;
            if (!edge.IsVisible || isOutside || FindColumnOffset(parts, edge.Column) is not { } columnOffset)
            {
                continue;
            }

            var half = edge.Width / 2;
            edge.FindJoints(out var start, out var end);
            LogicalRect rect;
            if (edge.IsInline)
            {
                if (FindColumnOffset(parts, edge.Column + 1) is not { } columnEnd)
                {
                    continue;
                }

                var inlineStart = columnOffset + GetDistance(start, start.Size.Inline, true);
                var inlineEnd = columnEnd + GetDistance(end, end.Size.Inline, false);
                rect = new LogicalRect(new LogicalOffset(inlineStart, rowOffsets[row] - half), new LogicalSize(inlineEnd - inlineStart, edge.Width));
            }
            else
            {
                var blockStart = rowOffsets[row] + GetDistance(start, start.Size.Block, true);
                var blockEnd = rowOffsets[row + 1] + GetDistance(end, end.Size.Block, false);
                rect = new LogicalRect(new LogicalOffset(columnOffset - half, blockStart), new LogicalSize(edge.Width, blockEnd - blockStart));
            }

            var area = PaintRect.Snap(direction.ToPhysical(rect, section.Size).Move(offset));
            var side = edge.IsInline == direction.IsHorizontal
                ? BoxSide.Top
                : BoxSide.Left;
            BorderLines.Draw(_list, (int)area.Left, (int)area.Top, (int)area.Right, (int)area.Bottom, side, FindColor(edge.Edge), edge.LineStyle);
        }
    }

    // A border that covers the place where it meets others is longer by half of their width, and any other one is shorter.
    private static LayoutUnit GetDistance(SharedJoint joint, LayoutUnit size, bool isStart)
    {
        return joint.IsCovered == isStart
            ? -(size / 2)
            : size / 2;
    }

    // The start of a column, or the end of the last one
    private static LayoutUnit? FindColumnOffset(TableParts parts, int column)
    {
        if (column < parts.Columns.Length)
        {
            return parts.Columns[column].Offset;
        }

        if (parts.Columns.IsEmpty)
        {
            return column == 0
                ? LayoutUnit.Zero
                : null;
        }

        return column == parts.Columns.Length
            ? parts.Columns[^1].Offset + parts.Columns[^1].Size
            : null;
    }

    private static PaintColor FindColor(TableEdge edge)
    {
        var style = edge.Style!;
        var color = edge.Side switch
        {
            TableEdgeSide.Top => style.Border.BorderTopColor,
            TableEdgeSide.Right => style.Border.BorderRightColor,
            TableEdgeSide.Bottom => style.Border.BorderBottomColor,
            TableEdgeSide.Left => style.Border.BorderLeftColor,
            TableEdgeSide.Hidden => throw new InvalidOperationException("A hidden border does not have a color."),
            _ => throw new InvalidOperationException("The side is not defined."),
        };
        return PaintColor.Create(style.Resolve(color));
    }
}
