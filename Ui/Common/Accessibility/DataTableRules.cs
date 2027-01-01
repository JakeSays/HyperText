/*
 * Copyright (C) 2012, Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 *
 * 1.  Redistributions of source code must retain the above copyright
 *     notice, this list of conditions and the following disclaimer.
 * 2.  Redistributions in binary form must reproduce the above copyright
 *     notice, this list of conditions and the following disclaimer in the
 *     documentation and/or other materials provided with the distribution.
 * 3.  Neither the name of Apple Computer, Inc. ("Apple") nor the names of
 *     its contributors may be used to endorse or promote products derived
 *     from this software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE AND ITS CONTRIBUTORS "AS IS" AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
 * WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
 * DISCLAIMED. IN NO EVENT SHALL APPLE OR ITS CONTRIBUTORS BE LIABLE FOR ANY
 * DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES
 * (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES;
 * LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND
 * ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE OF
 * THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 *
 * Modifications Copyright (c) Jake Helfert.
 */

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Css.Colors;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Style;

namespace HyperText.Ui.Common.Accessibility;

// Decides whether a table contains data. Many messages use tables only to place their content, and
// a listener should not hear about them.
internal sealed class DataTableRules
{
    private const int MinimumRowCount = 20;
    private const int EnoughCells = 10;
    private const int StripedRowCount = 5;

    private readonly PageText _page;
    private readonly PageAreas _areas;

    // The background colors of the first rows
    private readonly List<CssColor> _rowColors = [];

    private int _cellCount;
    private int _borderedCellCount;
    private int _coloredCellCount;
    private int _topBorderCount;
    private int _bottomBorderCount;
    private int _leftBorderCount;
    private int _rightBorderCount;

    private DataTableRules(PageText page, PageAreas areas)
    {
        _page = page;
        _areas = areas;
    }

    // The box is that of the table. In an editable document, every table counts, because the user
    // has to know where the caret is.
    public static bool IsDataTable(TableElement table, LayoutNode box, PageText page, PageAreas areas, bool isEditable)
    {
        return table.HasAttribute(HtmlAttribute.Role)
            || isEditable
            || HasPartsForData(table)
            || new DataTableRules(page, areas).HasLookOfData(table, box.Style);
    }

    private static bool HasPartsForData(TableElement table)
    {
        if (!string.IsNullOrEmpty(table.GetAttribute(HtmlAttribute.Summary)) || !string.IsNullOrEmpty(table.GetAttribute(HtmlAttribute.Rules)))
        {
            return true;
        }

        foreach (var child in table.Children)
        {
            if (child is TableCaptionElement or TableColumnElement or HtmlElement { Tag: HtmlTag.Thead or HtmlTag.Tfoot })
            {
                return true;
            }
        }

        return false;
    }

    private bool HasLookOfData(TableElement table, ComputedStyle style)
    {
        var rowCount = table.Rows.Count;
        if (rowCount >= MinimumRowCount)
        {
            return true;
        }

        if (rowCount == 0 || (rowCount == 1 && table.Rows[0] is TableRowElement { Cells.Count: 1 }))
        {
            return false;
        }

        var rowIndex = 0;
        foreach (var row in table.Rows)
        {
            foreach (var cell in ((TableRowElement)row).Cells)
            {
                if (IsHeader(cell) || (_page.FindBox(cell) is LayoutBlock box && AddCell(box, style, rowIndex)))
                {
                    return true;
                }
            }

            rowIndex++;
        }

        if (_cellCount <= 1)
        {
            return false;
        }

        var half = _cellCount / 2;
        return _borderedCellCount >= half
            || _topBorderCount >= half
            || _bottomBorderCount >= half
            || _leftBorderCount >= half
            || _rightBorderCount >= half
            || _coloredCellCount >= half
            || HasStripes();
    }

    private static bool IsHeader(Element cell)
    {
        return cell is HtmlElement { Tag: HtmlTag.Th }
            || !string.IsNullOrEmpty(cell.GetAttribute(HtmlAttribute.Headers))
            || !string.IsNullOrEmpty(cell.GetAttribute(HtmlAttribute.Abbr))
            || !string.IsNullOrEmpty(cell.GetAttribute(HtmlAttribute.Axis))
            || !string.IsNullOrEmpty(cell.GetAttribute(HtmlAttribute.Scope));
    }

    // The result is true if the cell alone is enough for the decision.
    private bool AddCell(LayoutBlock cell, ComputedStyle tableStyle, int rowIndex)
    {
        var minimumSize = LayoutUnit.FromPixels(1);
        if (_areas.FindCell(cell) is not { } fragment || fragment.Size.Width < minimumSize || fragment.Size.Height < minimumSize)
        {
            return false;
        }

        _cellCount++;
        if (cell.Style.List.EmptyCells is CssValueKeyword.Hide)
        {
            return true;
        }

        AddBorders(fragment.Borders);
        var tableColor = GetBackground(tableStyle);
        var color = GetBackground(cell.Style);
        if (HasGaps(tableStyle) && color != tableColor && color.Alpha > 0)
        {
            _coloredCellCount++;
        }

        if (_borderedCellCount >= EnoughCells || _coloredCellCount >= EnoughCells)
        {
            return true;
        }

        if (rowIndex < StripedRowCount && rowIndex == _rowColors.Count && cell.Parent is LayoutTableRow row)
        {
            _rowColors.Add(GetBackground(row.Style));
        }

        return false;
    }

    private void AddBorders(PhysicalStrut borders)
    {
        var hasTop = borders.Top > LayoutUnit.Zero;
        var hasBottom = borders.Bottom > LayoutUnit.Zero;
        var hasLeft = borders.Left > LayoutUnit.Zero;
        var hasRight = borders.Right > LayoutUnit.Zero;
        _borderedCellCount += CountIf((hasTop && hasBottom) || (hasLeft && hasRight));
        _topBorderCount += CountIf(hasTop);
        _bottomBorderCount += CountIf(hasBottom);
        _leftBorderCount += CountIf(hasLeft);
        _rightBorderCount += CountIf(hasRight);
    }

    private static int CountIf(bool condition)
    {
        return condition
            ? 1
            : 0;
    }

    private static CssColor GetBackground(ComputedStyle style)
    {
        return style.Resolve(style.Background.BackgroundColor);
    }

    private static bool HasGaps(ComputedStyle tableStyle)
    {
        return tableStyle.List.WebkitBorderHorizontalSpacing > 0 && tableStyle.List.WebkitBorderVerticalSpacing > 0;
    }

    // Whether the rows have two colors in turn.
    private bool HasStripes()
    {
        const int MinimumStripedRowCount = 3;
        if (_rowColors.Count < MinimumStripedRowCount)
        {
            return false;
        }

        for (var i = 1; i < _rowColors.Count; i++)
        {
            var isFirstColor = i % 2 == 0;
            if (isFirstColor != (_rowColors[i] == _rowColors[0]))
            {
                return false;
            }
        }

        return true;
    }
}
