// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css.Properties;
using HyperText.Layout.Blocks;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Finds the common baseline of the cells in a row.
internal struct TableRowBaseline
{
    private LayoutUnit? _ascent;
    private LayoutUnit? _descent;

    // If the baseline is missing, the end of the content of the cells replaces it.
    private LayoutUnit? _fallbackDescent;
    private bool _dependsOnPercentages;
    private bool _fallbackDependsOnPercentages;

    // Whether the baseline is only known after the height of the row is.
    public readonly bool DependsOnPercentages => _ascent is not null
        ? _dependsOnPercentages
        : _fallbackDescent is not null && _fallbackDependsOnPercentages;

    public void Add(BoxFragment cell, CssWritingDirection direction, bool spansRows, bool hasPercentageDescendant)
    {
        var isParallel = cell.Style.Text.WritingMode == direction.WritingMode;
        if (isParallel
            && cell.HasContent
            && cell.FirstBaseline is { } baseline
            && ContentAlignments.FindForTableCell(cell.Style) is ContentAlignment.Baseline)
        {
            _dependsOnPercentages |= hasPercentageDescendant;
            _ascent = LayoutUnit.Max(_ascent ?? LayoutUnit.Minimum, baseline);
            _descent = spansRows
                ? _descent ?? LayoutUnit.Zero
                : LayoutUnit.Max(_descent ?? LayoutUnit.Minimum, cell.GetSize(direction).Block - baseline);
        }

        if (_ascent is null)
        {
            _fallbackDependsOnPercentages |= hasPercentageDescendant;
            var edge = direction.ToLogical(cell.Padding).BlockEnd + direction.ToLogical(cell.Borders).BlockEnd;
            _fallbackDescent = LayoutUnit.Min(_fallbackDescent ?? LayoutUnit.Maximum, edge);
        }
    }

    // The height of the row, with enough room above and below the baseline
    public readonly LayoutUnit ExtendRow(LayoutUnit blockSize)
    {
        return _ascent is { } ascent
            ? LayoutUnit.Max(blockSize, ascent + _descent!.Value)
            : blockSize;
    }

    public readonly LayoutUnit GetBaseline(LayoutUnit rowSize)
    {
        if (_ascent is { } ascent)
        {
            return ascent;
        }

        return _fallbackDescent is { } descent
            ? (rowSize - descent).ClampNegativeToZero()
            : LayoutUnit.Zero;
    }
}
