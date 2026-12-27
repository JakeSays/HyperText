// Copyright 2021 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Layout.Geometry;

namespace Std.Html.Layout.Flexbox;

// Some items of a flexbox beside each other, or below each other in a column.
internal sealed class FlexLine
{
    public List<FlexItem> Items { get; }

    // The sum of the sizes that the items would have without any distribution of the free space
    public LayoutUnit HypotheticalSize { get; }

    public LayoutUnit FreeSpace { get; set; }

    public LayoutUnit CrossSize { get; set; }

    // The largest distance of a baseline from the start of the line, or null without any item that aligns with it
    public LayoutUnit? MajorBaseline { get; set; }

    // The same for the items that count from the end of the line
    public LayoutUnit? MinorBaseline { get; set; }

    public int AutoMarginCount { get; set; }

    public FlexLine(List<FlexItem> items, LayoutUnit hypotheticalSize)
    {
        Items = items;
        HypotheticalSize = hypotheticalSize;
    }
}
