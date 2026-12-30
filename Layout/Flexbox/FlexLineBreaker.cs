// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// Divides the items of a flexbox into lines.
internal static class FlexLineBreaker
{
    // Puts as many items as possible into each line.
    public static List<FlexLine> Break(List<FlexItem> items, LayoutUnit lineSize, LayoutUnit gap, bool hasSeveralLines)
    {
        return Break(items, gap, (count, size) => hasSeveralLines && count > 0 && size > lineSize);
    }

    // Finds lines that are about equally long.
    public static List<FlexLine> BreakBalanced(List<FlexItem> items, LayoutUnit lineSize, LayoutUnit gap, int minimumLineCount)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var counts = FlexLineBalancer.FindItemCounts(items, lineSize, gap, Math.Min(minimumLineCount, items.Count));
        var line = 0;
        return Break(items, gap, IsLineFull);

        bool IsLineFull(int count, LayoutUnit size)
        {
            if (count != counts[line])
            {
                return false;
            }

            line++;
            return true;
        }
    }

    // The size contains the next item, but the number of items does not.
    private static List<FlexLine> Break(List<FlexItem> items, LayoutUnit gap, Func<int, LayoutUnit, bool> isFull)
    {
        var lines = new List<FlexLine>();
        var lineItems = new List<FlexItem>();
        var size = LayoutUnit.Zero;
        foreach (var item in items)
        {
            if (isFull(lineItems.Count, size + item.HypotheticalMarginBoxSize))
            {
                lines.Add(new FlexLine(lineItems, size - gap));
                lineItems = [];
                size = LayoutUnit.Zero;
            }

            size += item.HypotheticalMarginBoxSize + gap;
            lineItems.Add(item);
        }

        if (lineItems.Count > 0)
        {
            lines.Add(new FlexLine(lineItems, size - gap));
        }

        return lines;
    }
}
