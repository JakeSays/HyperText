// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Flexbox;

// A line of a flexbox on paper, or a column. The items have the order of the page.
internal sealed class FlexPartLine
{
    public List<FlexPartItem> Items { get; }

    // The place across the line as if pages did not exist
    public LayoutUnit CrossOffset { get; }

    public LayoutUnit CrossSize { get; set; }

    // The gap between two items, with the space that the alignment adds
    public LayoutUnit ItemGap { get; set; }

    // How far breaks have moved the items so far, compared with a layout that ignores pages.
    public LayoutUnit OffsetAdjustment { get; set; }

    public bool HasSeenAllItems { get; set; }

    public LayoutUnit CrossEnd => CrossOffset + CrossSize + OffsetAdjustment;

    public FlexPartLine(LayoutUnit crossOffset, LayoutUnit crossSize)
    {
        Items = [];
        CrossOffset = crossOffset;
        CrossSize = crossSize;
    }

    private FlexPartLine(FlexPartLine other)
    {
        Items = other.Items.ConvertAll(static item => item.Clone());
        CrossOffset = other.CrossOffset;
        CrossSize = other.CrossSize;
        ItemGap = other.ItemGap;
        OffsetAdjustment = other.OffsetAdjustment;
        HasSeenAllItems = other.HasSeenAllItems;
    }

    public FlexPartLine Clone()
    {
        return new FlexPartLine(this);
    }
}
