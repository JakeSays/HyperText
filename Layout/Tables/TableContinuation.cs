// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// What a table needs to continue on the next page. The rows keep the heights from the first page.
internal sealed class TableContinuation
{
    public TableMeasurement Measurement { get; }

    public TableConstraints Plan { get; }

    // The height of the table so far. Its captions do not count.
    public LayoutUnit ConsumedGridSize { get; }

    // Whether the border and the sections of the table have started, so that not only captions are
    // on the pages so far.
    public bool HasEnteredGrid { get; }

    // Whether only captions are left.
    public bool IsPastGrid { get; }

    public TableContinuation(
        TableMeasurement measurement,
        TableConstraints plan,
        LayoutUnit consumedGridSize,
        bool hasEnteredGrid,
        bool isPastGrid)
    {
        Measurement = measurement;
        Plan = plan;
        ConsumedGridSize = consumedGridSize;
        HasEnteredGrid = hasEnteredGrid;
        IsPastGrid = isPastGrid;
    }
}
