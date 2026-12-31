// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Columns beside each other, while their height is not final. If it changes, they start again.
internal sealed class ColumnLine
{
    // Where the first column continues, or null at the start of the content
    public BlockBreakToken? Token { get; }

    // The distance from the start of the element
    public LayoutUnit Offset { get; }

    // The rest of the page or column around the element, or an indefinite size
    public LayoutUnit OuterSpace { get; }

    // Whether further columns can be beside the element, because the content cannot continue below
    // or on another page.
    public bool CanOverflow { get; }

    public LogicalSize ColumnSize { get; set; }

    public bool IsBalanced { get; set; }

    // The height of all content in a single endless column
    public LayoutUnit ContentSize { get; set; }

    // How often balanced columns became higher so far
    public int StretchCount { get; set; }

    // Whether the height must not change anymore, even if the content does not fit.
    public bool IsFinal { get; set; }

    // Whether a single column that is not full makes the element lower.
    public bool ShrinksToContent { get; set; }

    public List<PlacedColumn> Columns { get; } = [];

    public bool HasPostponedBoxes => Columns.Exists(static column => column.Fragment.HasPostponedBoxes);

    // The result of the last column
    public LayoutResult? Result { get; private set; }

    // The height that the line needs in the element
    public LayoutUnit BlockSize { get; set; }

    // The smallest height that was missing in one of the columns, or null
    public LayoutUnit? SpaceShortage { get; private set; }

    // Whether a column ends at a place that is not good.
    public bool HasBadBreak { get; set; }

    // How many more columns the absolute boxes would need
    public int NewColumnCount { get; set; }

    public int ForcedBreakCount { get; private set; }

    // The worst break so far, or null if this does not matter. The next page would not have more
    // room then.
    public BreakAppeal? MinimumAppeal { get; private set; }

    public ColumnLine(BlockBreakToken? token, LayoutUnit offset, LayoutUnit outerSpace, bool canOverflow)
    {
        Token = token;
        Offset = offset;
        OuterSpace = outerSpace;
        CanOverflow = canOverflow;
    }

    public void Clear()
    {
        Columns.Clear();
        SpaceShortage = null;
        HasBadBreak = false;
        NewColumnCount = 0;
        ForcedBreakCount = 0;
        MinimumAppeal = null;
        BlockSize = LayoutUnit.Zero;
    }

    public void Add(LayoutResult result, LogicalOffset offset)
    {
        Result = result;
        Columns.Add(new PlacedColumn(result.Box, offset));
        ReportShortage(result.SpaceShortage);
        var breaks = result.Breaks!;
        if (breaks.SpannerPath is not null)
        {
            // This column ends because of the element with "column-span: all", so the place does
            // not matter.
            return;
        }

        HasBadBreak |= breaks.Appeal is not BreakAppeal.Perfect;
        if (breaks.HasForcedBreak)
        {
            ForcedBreakCount++;
        }
    }

    public void ReportShortage(LayoutUnit? size)
    {
        if (size is { } value && value > LayoutUnit.Zero && (SpaceShortage is not { } current || value < current))
        {
            SpaceShortage = value;
        }
    }

    public void LimitAppeal(BreakAppeal appeal)
    {
        if (MinimumAppeal is not { } current || appeal < current)
        {
            MinimumAppeal = appeal;
        }
    }
}
