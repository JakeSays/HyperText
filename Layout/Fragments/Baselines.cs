// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Fragments;

// The baselines of the items of a flexbox or a grid, which line up with each other.
internal static class Baselines
{
    // The writing mode in which the baselines of an item count. Baselines are only comparable if they run along the row or the column.
    public static CssValueKeyword FindWritingMode(CssWritingDirection container, CssValueKeyword mode, bool isRow)
    {
        var isParallel = container.IsParallelTo(new CssWritingDirection(mode, false));
        if (isRow)
        {
            return isParallel
                ? mode
                : container.WritingMode;
        }

        if (!isParallel)
        {
            return mode;
        }

        if (mode is not CssValueKeyword.HorizontalTb)
        {
            return CssValueKeyword.HorizontalTb;
        }

        return container.IsRightToLeft
            ? CssValueKeyword.VerticalRl
            : CssValueKeyword.VerticalLr;
    }

    // Whether the baselines count from the start of the container. All others are a group of their own, which counts from the end.
    public static bool IsInMajorGroup(CssWritingDirection container, CssValueKeyword baselineMode, bool isRow)
    {
        return isRow
            ? baselineMode == container.WritingMode
            : baselineMode is (CssValueKeyword.VerticalRl or CssValueKeyword.SidewaysRl) == container.IsRightToLeft;
    }

    // Whether the box has a line, so that its baseline does not depend on its size.
    public static bool HasBaseline(BoxFragment fragment, CssWritingDirection direction)
    {
        return fragment.Style.Text.WritingMode == direction.WritingMode && fragment.FirstBaseline is not null;
    }

    // The baseline of a box from its start. A box that lacks text has one at its lower edge.
    public static LayoutUnit GetBaseline(BoxFragment fragment, CssWritingDirection direction, ComputedStyle container, bool isLast)
    {
        LayoutUnit? baseline = null;
        if (fragment.Style.Text.WritingMode == direction.WritingMode)
        {
            baseline = isLast
                ? fragment.LastBaseline
                : fragment.FirstBaseline;
        }

        return baseline ?? Synthesize(direction, container, fragment.GetSize(direction).Block);
    }

    public static LayoutUnit Synthesize(CssWritingDirection direction, ComputedStyle container, LayoutUnit blockSize)
    {
        if (container.HasCentralBaseline)
        {
            return blockSize / 2;
        }

        return direction.HasFlippedLines
            ? LayoutUnit.Zero
            : blockSize;
    }
}
