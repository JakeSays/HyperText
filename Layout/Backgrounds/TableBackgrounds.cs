// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;

namespace HyperText.Layout.Backgrounds;

// Finds where the backgrounds of the columns, sections and rows of a table are visible. This is
// only the case in their cells.
internal static class TableBackgrounds
{
    // The background of a section or of a row in all of its cells
    public static List<CellBackground> FindInCells(BoxFragment part, PhysicalOffset offset)
    {
        var result = new List<CellBackground>();
        AddCells(part, offset, BoxParts.FindWholeRect(part, offset), null, result);
        return result;
    }

    // The same for a column of the table. A cell shows the background of the column that it starts
    // in.
    public static List<CellBackground> FindInCells(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        var columnRect = FindColumnRect(table, offset, column);
        var cells = FindCells((LayoutTable)table.Node, column);
        var result = new List<CellBackground>();
        foreach (var child in table.Children)
        {
            if (child.Fragment.Node is LayoutTableSection)
            {
                AddCells(child.Fragment, offset + child.Offset, columnRect, cells, result);
            }
        }

        return result;
    }

    // The place of a column, as high as all sections. On paper, this includes the sections on other
    // pages.
    public static PhysicalRect FindColumnRect(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        var direction = table.Style.Direction;
        var columnsRect = FindColumnsRect(table);
        var columnSize = new LogicalSize(column.Size, direction.ToLogical(columnsRect.Size).Block);
        var logicalRect = new LogicalRect(new LogicalOffset(column.Offset, LayoutUnit.Zero), columnSize);
        return direction.ToPhysical(logicalRect, columnsRect.Size).Move(columnsRect.Offset).Move(offset);
    }

    // The borders between cells usually cover the backgrounds. If a cell or its row is drawn after
    // them, the background has to stay inside. The result is null for all other cells.
    public static PaintRect? FindClip(BoxFragment box, PhysicalRect rect)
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

    // Adds the visible cells of a section or row. If the set is not null, only the cells in it
    // count.
    private static void AddCells(
        BoxFragment part,
        PhysicalOffset offset,
        PhysicalRect positioningRect,
        HashSet<LayoutTableCell>? cells,
        List<CellBackground> result)
    {
        foreach (var child in part.Children)
        {
            var fragment = child.Fragment;
            var childOffset = offset + child.Offset;
            if (fragment.Node is LayoutTableRow)
            {
                AddCells(fragment, childOffset, positioningRect, cells, result);
            }
            else if (fragment.Node is LayoutTableCell cell
                && cells?.Contains(cell) is not false
                && fragment.Style.Text.Visibility is CssValueKeyword.Visible)
            {
                var rect = new PhysicalRect(childOffset, fragment.Size);
                var area = new BackgroundArea(rect, positioningRect, default, default, BoxSides.All, BackgroundAreaKind.Part);
                result.Add(new CellBackground(fragment, childOffset, area, FindClip(fragment, rect)));
            }
        }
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
}
