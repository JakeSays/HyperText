// Copyright 2025 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// How far the rows of an element with columns are at the end of a page.
internal sealed class ColumnContinuation
{
    // How much of the last row is already on earlier pages. This only matters for rows with a fixed
    // height.
    public LayoutUnit ConsumedRowSize { get; }

    // The number of the first gap between two rows that is not on an earlier page
    public int NextRowGap { get; }

    public ColumnContinuation(LayoutUnit consumedRowSize, int nextRowGap)
    {
        ConsumedRowSize = consumedRowSize;
        NextRowGap = nextRowGap;
    }
}
