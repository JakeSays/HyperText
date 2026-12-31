// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Layout.Boxes;

namespace HyperText.Layout.Fragmentation;

// A good place for a break that the layout already went past. If the space ends at a worse one, the
// layout starts again and breaks here.
internal sealed class EarlyBreak
{
    // The child that the break is before or in, or null for a break between lines
    public LayoutBox? Box { get; }

    // The place in the child. It is null if the break is before the child.
    public EarlyBreak? Inside { get; }

    // The number of the line that starts after the break. A flexbox counts its lines, too.
    public int LineNumber { get; }

    public BreakAppeal Appeal { get; }

    // The places in all columns of a flexbox, or null for everything else. Each column continues on
    // its own.
    public ImmutableArray<EarlyBreak?>? ColumnBreaks { get; }

    public bool IsLine => Box is null;

    public EarlyBreak(LayoutBox box, BreakAppeal appeal, EarlyBreak? inside = null)
    {
        Box = box;
        Appeal = appeal;
        Inside = inside;
    }

    public EarlyBreak(int lineNumber, BreakAppeal appeal)
    {
        LineNumber = lineNumber;
        Appeal = appeal;
    }

    // The first place counts for the container of the flexbox.
    public EarlyBreak(EarlyBreak first, ImmutableArray<EarlyBreak?> columnBreaks)
    {
        Box = first.Box;
        Appeal = first.Appeal;
        Inside = first.Inside;
        LineNumber = first.LineNumber;
        ColumnBreaks = columnBreaks;
    }

    // The place in a child, or null if the break is not in it
    public EarlyBreak? FindInside(LayoutBox child)
    {
        return Box == child
            ? Inside
            : null;
    }

    public bool IsBefore(LayoutBox child)
    {
        return Box == child && Inside is null;
    }
}
