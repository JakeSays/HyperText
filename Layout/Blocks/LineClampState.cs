// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Fragments;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Blocks;

// Counts the lines of a block with "-webkit-line-clamp" and of the blocks inside. The last line
// within the limit ends with an ellipsis, and everything after this line does not count for the
// height of the block.
internal struct LineClampState
{
    // The number of lines up to the last one within the limit. The number is zero after this line,
    // and negative if more content follows. It is null if the number of lines is unlimited.
    public int? RemainingLines { get; private set; }

    // Where the last line within the limit ended
    public InflowPosition? EndPosition { get; private set; }

    public readonly bool IsPastEnd => RemainingLines <= 0;

    // Whether the last line has an ellipsis although nothing follows.
    public readonly bool HasUnnecessaryEllipsis => EndPosition is not null && RemainingLines == 0;

    public LineClampState(int? remainingLines)
    {
        RemainingLines = remainingLines;
    }

    // The limit that the style of a block defines, or null
    public static int? FindLimit(ComputedStyle style)
    {
        return style.HasLineClamp && !style.HasColumns
            ? (int)style.Box.WebkitLineClamp.Number
            : null;
    }

    // The position is directly after the child.
    public void Update(LayoutResult child, InflowPosition position)
    {
        if (RemainingLines is not { } previousCount)
        {
            return;
        }

        // The lines of an independent child do not count.
        if (!child.Fragment.IsFormattingContextRoot)
        {
            RemainingLines = child.RemainingLines;
        }

        if (child.Fragment is not LineFragment && previousCount == 0 && RemainingLines == 0)
        {
            RemainingLines = -1;
        }

        if (IsPastEnd)
        {
            EndPosition ??= position;
        }
    }
}
