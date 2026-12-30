// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Tables;

// The width that the style of a cell or column defines, with borders and paddings.
internal readonly struct TableStyledSize
{
    public LayoutUnit? Size { get; }

    public LayoutUnit? Minimum { get; }

    public LayoutUnit? Maximum { get; }

    public float? Percentage { get; }

    private TableStyledSize(LayoutUnit? size, LayoutUnit? minimum, LayoutUnit? maximum, float? percentage)
    {
        Size = size;
        Minimum = minimum;
        Maximum = maximum;
        Percentage = percentage;
    }

    public static TableStyledSize Create(ComputedStyle style, bool isParallel, LayoutUnit edges)
    {
        var width = isParallel
            ? style.LogicalWidth
            : style.LogicalHeight;
        var minimumWidth = isParallel
            ? style.LogicalMinWidth
            : style.LogicalMinHeight;
        var maximumWidth = isParallel
            ? style.LogicalMaxWidth
            : style.LogicalMaxHeight;
        var minimum = AddEdges(minimumWidth);
        var maximum = AddEdges(maximumWidth);
        if (minimum is not null && maximum is not null)
        {
            maximum = LayoutUnit.Max(minimum.Value, maximum.Value);
        }

        // A calculation with a percentage only counts if the rest of it is zero.
        float? percentage = width.Kind is StyleLengthKind.Percentage || (width.Kind is StyleLengthKind.Sum && width.Number == 0)
            ? width.Percentage
            : null;
        if (percentage is not null && maximumWidth.Kind is StyleLengthKind.Percentage)
        {
            percentage = Math.Min(percentage.Value, maximumWidth.Percentage);
        }

        return new TableStyledSize(AddEdges(width), minimum, maximum, percentage);

        LayoutUnit? AddEdges(StyleLength length)
        {
            if (!length.IsPixels)
            {
                return null;
            }

            var size = LayoutUnit.FromPixels(length.Number);
            return style.IsBorderBox
                ? LayoutUnit.Max(size, edges)
                : size + edges;
        }
    }
}
