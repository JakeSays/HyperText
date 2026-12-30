// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Layers;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws the parts of tables. The backgrounds of columns, sections and rows are only visible in their cells.
internal sealed class TablePainter
{
    private readonly DisplayListBuilder _list;
    private readonly BoxPainter _boxes;
    private readonly BackgroundPainter _backgrounds;

    // Draws only the text of a box, for a background that is visible in it.
    private readonly Action<BoxFragment, PhysicalOffset> _drawText;

    // The visible part of the document on a printed page, or null for everything else
    public PhysicalRect? PageArea { get; set; }

    public TablePainter(DisplayListBuilder list, BoxPainter boxes, BackgroundPainter backgrounds, Action<BoxFragment, PhysicalOffset> drawText)
    {
        _list = list;
        _boxes = boxes;
        _backgrounds = backgrounds;
        _drawText = drawText;
    }

    // Draws the table and the backgrounds of its columns, but not its captions.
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
            _boxes.Draw(table.Style, BoxParts.CreateArea(table, rect), true, parts.SharedBorders is null, () => _drawText(table, offset));
        }

        foreach (var column in parts.ColumnBoxes)
        {
            if (BackgroundLayer.HasBackground(column.Column.Style))
            {
                DrawColumn(table, offset, column);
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
            var wholeRect = BoxParts.FindWholeRect(part, offset);
            VisitCells(part, offset, (cell, cellOffset) => DrawInCell(style, wholeRect, cell, cellOffset));
        }

        ShadowPainter.DrawInner(_list, style, rect, BoxSides.All, default(PhysicalStrut));
    }

    public void DrawSharedBorders(BoxFragment table, PhysicalOffset offset)
    {
        // A half of a border next to a break hangs over the end of the page. It is not visible on the other page.
        var isOnOtherPage = PageArea is { } area && !area.Intersects(new PhysicalRect(offset, table.Size));
        if (isOnOtherPage || table.Table is not { SharedBorders.EdgesPerRow: > 0 })
        {
            return;
        }

        // As in Chrome, the borders do not follow sticky rows and sections.
        var sections = new List<FragmentLink>();
        foreach (var child in table.OriginalChildren)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                sections.Add(child);
            }
        }

        // The border between two sections belongs to the first one.
        int? finishedRow = null;
        var allSections = ((LayoutTable)table.Node).Grid.Sections;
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

            DrawSharedBorders(table, sections[i], offset, rows, i == 0, i == sections.Count - 1, finishedRow);
            finishedRow = rows.IsEndBroken
                ? null
                : rows.Start + rows.Offsets.Count - 1;
        }

    }

    // The borders between cells usually cover the backgrounds. If a cell or its row is drawn after them, the background has to stay inside. The
    // result is null for all other cells.
    public static PaintRect? FindBackgroundClip(BoxFragment box, PhysicalRect rect)
    {
        return box.Node is LayoutTableCell { HasSharedBorders: true } cell && (cell.Style.HasClippedOverflow || IsInLayer(cell))
            ? PaintRect.Snap(rect.Shrink(box.Borders))
            : null;
    }

    private static bool IsInLayer(LayoutTableCell cell)
    {
        LayoutNode? node = cell;
        while (node is not null and not LayoutTable)
        {
            if (StackingRules.IsLayer(node))
            {
                return true;
            }

            node = node.Parent;
        }

        return false;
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
        var area = new BackgroundArea(cellRect, partRect, default, default, BoxSides.All, BackgroundAreaKind.Part);
        if (FindBackgroundClip(cell, cellRect) is not { } clip)
        {
            _backgrounds.Draw(style, cell.Style, area, BleedAvoidance.None, () => _drawText(cell, cellOffset));
            return;
        }

        _list.Save();
        _list.Clip(clip);
        _backgrounds.Draw(style, cell.Style, area, BleedAvoidance.None, () => _drawText(cell, cellOffset));
        _list.Restore();
    }

    // The area of all sections, also of those on other pages
    private static PhysicalRect FindColumnsRect(BoxFragment table)
    {
        var direction = table.Style.Direction;
        if (BoxParts.IsWhole(table))
        {
            return direction.ToPhysical(FindSectionsRect(table) ?? default, table.Size);
        }

        LogicalRect? columnsRect = null;
        var blockOffset = LayoutUnit.Zero;
        var ownOffset = LayoutUnit.Zero;
        foreach (var part in ((LayoutTable)table.Node).GetParts())
        {
            if (part.Box == table)
            {
                ownOffset = blockOffset;
            }

            if (FindSectionsRect(part.Box) is { } rect)
            {
                rect.Offset += new LogicalOffset(LayoutUnit.Zero, blockOffset);
                columnsRect = columnsRect?.Unite(rect) ?? rect;
            }

            blockOffset += part.Box.GetSize(direction).Block;
        }

        var result = columnsRect ?? default;
        result.Offset += new LogicalOffset(LayoutUnit.Zero, -ownOffset);
        return direction.ToPhysical(result, table.Size);
    }

    private static LogicalRect? FindSectionsRect(BoxFragment table)
    {
        LogicalRect? result = null;
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                var rect = table.Style.Direction.ToLogical(new PhysicalRect(child.Offset, child.Fragment.Size), table.Size);
                result = result?.Unite(rect) ?? rect;
            }
        }

        return result;
    }

    // A cell shows the background of the column that it starts in.
    private static HashSet<LayoutTableCell> FindCells(LayoutTable table, TableColumnBox column)
    {
        var cells = new HashSet<LayoutTableCell>();
        foreach (var section in table.Grid.Sections)
        {
            var tracker = new TableColumnTracker();
            foreach (var row in section.Children)
            {
                tracker.StartRow();
                foreach (var child in ((LayoutTableRow)row).Children)
                {
                    var cell = (LayoutTableCell)child;
                    tracker.SkipReservedColumns();
                    if (tracker.Column >= column.StartColumn && tracker.Column < column.StartColumn + column.Span)
                    {
                        cells.Add(cell);
                    }

                    tracker.AddCell(cell);
                }

                tracker.EndRow();
            }
        }

        return cells;
    }

    private void DrawColumn(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        var direction = table.Style.Direction;
        var columnsRect = FindColumnsRect(table);
        var columnSize = new LogicalSize(column.Size, direction.ToLogical(columnsRect.Size).Block);
        var logicalRect = new LogicalRect(new LogicalOffset(column.Offset, LayoutUnit.Zero), columnSize);
        var columnRect = direction.ToPhysical(logicalRect, columnsRect.Size).Move(columnsRect.Offset).Move(offset);
        var cells = FindCells((LayoutTable)table.Node, column);
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                VisitCells(child.Fragment, offset + child.Offset, DrawIfInColumn);
            }
        }

        void DrawIfInColumn(BoxFragment cell, PhysicalOffset cellOffset)
        {
            if (cells.Contains((LayoutTableCell)cell.Node))
            {
                DrawInCell(column.Column.Style, columnRect, cell, cellOffset);
            }
        }
    }

    // The last argument is the row before which the previous section already drew the border.
    private void DrawSharedBorders(
        BoxFragment table,
        FragmentLink section,
        PhysicalOffset offset,
        SectionRows rows,
        bool isFirstSection,
        bool isLastSection,
        int? finishedRow)
    {
        var parts = table.Table!;
        var borders = parts.SharedBorders!;
        var direction = table.Style.Direction;

        // If the table continues, both pages show a half of the border between the rows.
        var totalRowCount = borders.EdgeCount / borders.EdgesPerRow;
        var hasRowsBefore = isFirstSection && rows.Start > 0;
        var hasRowsAfter = isLastSection && rows.Start + rows.Offsets.Count < totalRowCount;
        for (var index = rows.Start * borders.EdgesPerRow; index < borders.EdgeCount; index++)
        {
            var edge = new SharedEdge(borders, index);
            var row = edge.Row - rows.Start;
            if (row >= rows.Offsets.Count)
            {
                break;
            }

            var lastRow = edge.IsInline
                ? row
                : row + 1;
            if (!edge.IsVisible || lastRow >= rows.Offsets.Count || FindColumnOffset(parts, edge.Column) is not { } columnOffset)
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
                if (edge.Row == finishedRow || hasBrokenStart || hasBrokenEnd || FindColumnOffset(parts, edge.Column + 1) is not { } columnEnd)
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

            var area = PaintRect.Snap(direction.ToPhysical(rect, section.Fragment.Size).Move(offset + section.Offset));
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
