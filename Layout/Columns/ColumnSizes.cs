// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Columns;

// The number and the width of columns, from the style and the width of the element. See
// https://drafts.csswg.org/css-multicol-2/#pseudo-algorithm.
internal readonly struct ColumnSizes
{
    // The number of columns beside each other
    public int Count { get; }

    public LayoutUnit InlineSize { get; }

    // The distance between the starts of the first column and the first one that does not fit.
    // Dividing it only once saves rounding errors.
    public LayoutUnit Stride { get; }

    public LayoutUnit ColumnGap { get; }

    public LayoutUnit RowGap { get; }

    public ColumnSizes(ComputedStyle style, LogicalSize availableSize)
    {
        Count = FindCount(style, availableSize.Inline);
        RowGap = GetGap(style, style.Flex.RowGap, availableSize.Block, 1);
        var allGaps = GetGap(style, style.Flex.ColumnGap, availableSize.Inline, Count);
        var innerGaps = Count == 1
            ? LayoutUnit.Zero
            : GetGap(style, style.Flex.ColumnGap, availableSize.Inline, Count - 1);
        ColumnGap = allGaps / Count;
        var columnsSize = (availableSize.Inline - innerGaps).ClampNegativeToZero();
        InlineSize = columnsSize / Count;
        Stride = columnsSize + allGaps;
    }

    // The distance between the starts of two columns in a finished element
    public static LayoutUnit FindProgression(BoxFragment element)
    {
        var direction = element.Style.Direction;
        var edges = direction.ToLogical(element.Borders + element.Padding + element.ScrollbarRoom).InlineSum;
        return GetProgression(element.Style, element.GetSize(direction).Inline - edges);
    }

    public static LayoutUnit GetProgression(ComputedStyle style, LayoutUnit availableSize)
    {
        var gap = GetGap(style, style.Flex.ColumnGap, availableSize, 1);
        return (((availableSize + gap) / FindCount(style, availableSize)) - gap).ClampNegativeToZero() + gap;
    }

    // The property "column-count", or null for "auto"
    public static int? GetStyledCount(ComputedStyle style)
    {
        const float MaximumCount = ushort.MaxValue;
        var count = style.Column.ColumnCount;
        return count.IsAuto
            ? null
            : (int)MathF.Min(count.Number, MaximumCount);
    }

    // The gap between two columns if the width of the element is not known yet
    public static LayoutUnit GetColumnGap(ComputedStyle style)
    {
        return GetGap(style, style.Flex.ColumnGap, LayoutUnit.Zero, 1);
    }

    private static int FindCount(ComputedStyle style, LayoutUnit availableSize)
    {
        var count = GetStyledCount(style);
        if (style.Column.ColumnWidth.IsAuto)
        {
            // If both are "auto", there is one column, because the element only has the property
            // "column-height".
            return count ?? 1;
        }

        var width = LayoutUnit.Max(LayoutUnit.FromPixels(1), LayoutUnit.FromPixels(style.Column.ColumnWidth.Number));
        var gap = GetGap(style, style.Flex.ColumnGap, availableSize, 1);
        var fittingCount = Math.Max(((availableSize + gap) / (width + gap)).ToInteger(), 1);
        return count is { } styledCount
            ? Math.Min(styledCount, fittingCount)
            : fittingCount;
    }

    // The size of several gaps together. The value "normal" stands for the size of the font,
    // rounded to whole pixels.
    private static LayoutUnit GetGap(ComputedStyle style, StyleLength gap, LayoutUnit availableSize, int count)
    {
        var size = gap.Kind is StyleLengthKind.Keyword && gap.Keyword is CssValueKeyword.Normal
            ? MathF.Floor(style.Font.FontSize + 0.5f)
            : gap.ToSingle(availableSize.ClampIndefiniteToZero().ToSingle());
        return LayoutUnit.FromPixels(size * count);
    }
}
