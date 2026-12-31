// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Columns;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// What the container of a box needs to know to choose the best place for a break. Boxes that cannot
// break do not have this information.
internal sealed class BreakResult
{
    // The appeal of the break in the box. If the box is complete, this is the best value.
    public BreakAppeal Appeal { get; }

    // The best place in the box if the page ends below it, but only if the box did not break.
    public EarlyBreak? EarlyBreak { get; }

    public bool HasForcedBreak { get; }

    // The values from the first and the last child. They count for the box, because nothing is
    // between the edges.
    public CssValueKeyword BreakBefore { get; }

    public CssValueKeyword BreakAfter { get; }

    public string? PageName { get; }

    // The height with everything that hangs over the end of the box. It is indefinite if the box
    // must not break.
    public LayoutUnit BlockSize { get; }

    // Whether the content did not have a choice and stays on the page although it does not fit.
    public bool IsBlockSizeClamped { get; }

    // Whether a margin ends at the end of the page.
    public bool IsTruncated { get; }

    // The way to the element with "column-span: all" that ended the layout, or null
    public SpannerPath? SpannerPath { get; }

    // Whether nothing is between this element and the one before it.
    public bool IsEmptyBeforeSpanner { get; }

    // Whether the content after the box cannot be beside the part of the box that hangs over its
    // end.
    public bool StaysInFlow { get; }

    public BreakResult(BreakBuilder builder, bool canBreak, bool hasBreak)
    {
        SpannerPath = builder.SpannerPath;
        IsEmptyBeforeSpanner = builder.IsEmptyBeforeSpanner;
        StaysInFlow = builder.StaysInFlow;
        Appeal = builder.Appeal;
        EarlyBreak = hasBreak
            ? null
            : builder.EarlyBreak;
        HasForcedBreak = builder.HasForcedBreak;
        BreakBefore = builder.InitialBreakBefore ?? CssValueKeyword.Auto;
        BreakAfter = builder.PreviousBreakAfter;
        PageName = builder.PageName;
        BlockSize = canBreak
            ? builder.BlockSizeForFragmentation
            : LayoutUnit.Indefinite;
        IsBlockSizeClamped = builder.IsBlockSizeClamped;
        IsTruncated = builder.IsTruncated;
    }
}
