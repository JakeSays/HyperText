// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Backgrounds;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Tables;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Boxes;

// Draws the columns, sections and rows of tables. Their backgrounds are only visible in the cells.
internal sealed class TablePainter
{
    private readonly DisplayListBuilder _list;
    private readonly BackgroundPainter _backgrounds;

    // Draws only the text of a box, for a background that is visible in it.
    private readonly Action<BoxFragment, PhysicalOffset> _drawText;

    public TablePainter(DisplayListBuilder list, BackgroundPainter backgrounds, Action<BoxFragment, PhysicalOffset> drawText)
    {
        _list = list;
        _backgrounds = backgrounds;
        _drawText = drawText;
    }

    public void DrawColumn(BoxFragment table, PhysicalOffset offset, TableColumnBox column)
    {
        DrawInCells(column.Column.Style, TableBackgrounds.FindInCells(table, offset, column));
    }

    // Draws the shadows and the background of a section or of a row.
    public void DrawPart(BoxFragment part, PhysicalOffset offset)
    {
        var style = part.Style;
        var rect = new PhysicalRect(offset, part.Size);
        ShadowPainter.DrawOuter(_list, style, rect);
        if (BackgroundImages.HasBackground(style))
        {
            DrawInCells(style, TableBackgrounds.FindInCells(part, offset));
        }

        ShadowPainter.DrawInner(_list, style, rect, BoxSides.All, default(PhysicalStrut));
    }

    private void DrawInCells(ComputedStyle style, List<CellBackground> cells)
    {
        foreach (var cell in cells)
        {
            if (cell.Clip is { } clip)
            {
                _list.Save();
                _list.Clip(clip);
            }

            _backgrounds.Draw(style, cell.Cell.Style, cell.Area, BleedAvoidance.None, () => _drawText(cell.Cell, cell.CellOffset));
            if (cell.Clip is not null)
            {
                _list.Restore();
            }
        }
    }
}
