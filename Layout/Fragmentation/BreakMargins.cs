// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Fragmentation;

// Margins at the start and at the end of a page
internal static class BreakMargins
{
    // The margin before a box only belongs to its first fragment, and disappears at the start of a page. The latter is not the case
    // for floating boxes and after a break that the style demands.
    public static BoxStrut Adjust(BoxStrut margins, BlockBreakToken? token)
    {
        if (token is null)
        {
            return margins;
        }

        if (!token.IsBreakBefore || (!token.IsForced && !token.Box.IsFloating))
        {
            margins.BlockStart = LayoutUnit.Zero;
        }

        if (token.IsAtBlockEnd)
        {
            margins.BlockEnd = LayoutUnit.Zero;
        }

        return margins;
    }

    // The margin after the last child ends at the end of the page.
    public static LayoutUnit LimitEnd(BoxFragmentBuilder builder, LayoutUnit offset, LayoutUnit margin)
    {
        var spaceLeft = BoxBreaks.GetSpaceLeft(builder, true);
        return spaceLeft.IsIndefinite
            ? margin
            : LayoutUnit.Min(margin, (spaceLeft - offset).ClampNegativeToZero());
    }
}
