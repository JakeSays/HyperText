// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// A cell over several rows, which together have to be high enough for it.
internal readonly struct TableRowSpan
{
    public int StartRow { get; }

    public int RowCount { get; }

    public LayoutUnit MinimumBlockSize { get; }

    private int EndRow => StartRow + RowCount;

    public TableRowSpan(int startRow, int rowCount, LayoutUnit minimumBlockSize)
    {
        StartRow = startRow;
        RowCount = rowCount;
        MinimumBlockSize = minimumBlockSize;
    }

    // Whether this cell gets its height before the other one. Inner cells come first.
    public bool Precedes(TableRowSpan other)
    {
        if (StartRow == other.StartRow && RowCount == other.RowCount)
        {
            return MinimumBlockSize > other.MinimumBlockSize;
        }

        if (StartRow >= other.StartRow && EndRow <= other.EndRow)
        {
            return true;
        }

        var enclosesOther = other.StartRow >= StartRow && other.EndRow <= EndRow;
        return !enclosesOther && StartRow < other.StartRow;
    }
}
