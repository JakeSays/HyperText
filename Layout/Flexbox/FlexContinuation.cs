// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// What a flexbox needs for its first page and to continue on the next one. The items keep the sizes
// from a layout that ignores pages.
internal sealed class FlexContinuation
{
    private readonly List<FlexPartLine> _lines;

    // The values of "break-before" and "break-after" between the lines, starting before the first
    // one. All columns together count as one line.
    public ImmutableArray<CssValueKeyword> BreakValues { get; }

    // The absolute children whose place is not known yet
    public List<LayoutBox> AbsoluteBoxes { get; }

    // The gap between two lines, with the space that the alignment adds
    public LayoutUnit LineGap { get; }

    public bool HasPercentageDescendant { get; }

    // The height of the content of all pages
    public LayoutUnit IntrinsicBlockSize { get; }

    // Whether the last page ended before a whole line.
    public FlexRowBreak RowBreak { get; }

    public FlexContinuation(
        List<FlexPartLine> lines,
        ImmutableArray<CssValueKeyword> breakValues,
        List<LayoutBox> absoluteBoxes,
        LayoutUnit lineGap,
        bool hasPercentageDescendant,
        LayoutUnit intrinsicBlockSize)
    {
        _lines = lines;
        BreakValues = breakValues;
        AbsoluteBoxes = absoluteBoxes;
        LineGap = lineGap;
        HasPercentageDescendant = hasPercentageDescendant;
        IntrinsicBlockSize = intrinsicBlockSize;
    }

    // The state after another page
    public FlexContinuation(
        FlexContinuation previous,
        List<FlexPartLine> lines,
        List<LayoutBox> absoluteBoxes,
        LayoutUnit intrinsicBlockSize,
        FlexRowBreak rowBreak)
        : this(lines, previous.BreakValues, absoluteBoxes, previous.LineGap, previous.HasPercentageDescendant, intrinsicBlockSize)
    {
        RowBreak = rowBreak;
    }

    // The layout of a page changes the lines, and it can run several times.
    public List<FlexPartLine> CopyLines()
    {
        return _lines.ConvertAll(static line => line.Clone());
    }
}
