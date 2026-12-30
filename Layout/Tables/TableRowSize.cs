// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// The height of a row while the table finds out about it.
internal sealed class TableRowSize
{
    private const float FullPercentage = 100;

    public LayoutUnit BlockSize { get; set; }

    // The first cell in the list of the table, and the number of cells
    public int StartCell { get; }

    public int CellCount { get; }

    public LayoutUnit? Baseline { get; }

    public float? Percentage { get; set; }

    // Whether the style of the row or of a cell defines a height.
    public bool IsConstrained { get; }

    // Whether a cell starts here that spans several rows.
    public bool HasSpanStart { get; }

    public bool IsCollapsed { get; }

    public TableRowSize(
        LayoutUnit blockSize,
        int startCell,
        int cellCount,
        LayoutUnit? baseline,
        float? percentage,
        bool isConstrained,
        bool hasSpanStart,
        bool isCollapsed)
    {
        BlockSize = blockSize;
        StartCell = startCell;
        CellCount = cellCount;
        Baseline = baseline;
        Percentage = percentage;
        IsConstrained = isConstrained;
        HasSpanStart = hasSpanStart;
        IsCollapsed = isCollapsed;
    }

    // How much the row is lower than its percentage of the given height.
    public LayoutUnit GetDeficit(LayoutUnit percentageBase)
    {
        var size = LayoutUnit.FromPixels(Percentage!.Value * percentageBase.ToSingle() / FullPercentage);
        return (size - BlockSize).ClampNegativeToZero();
    }
}
