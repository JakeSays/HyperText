// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Tables;

// Creates the space for a cell.
internal static class TableCellSpaces
{
    // The height is indefinite as long as the row does not have one.
    public static ConstraintSpace Create(
        LayoutTableCell cell,
        ComputedStyle tableStyle,
        BoxStrut borders,
        ImmutableArray<TableColumnLocation> columns,
        int startColumn,
        LayoutUnit blockSize,
        LayoutUnit percentageInlineSize,
        LayoutUnit? baseline,
        bool isInitialBlockSizeIndefinite,
        bool hasTableBlockSize,
        bool isMeasuring)
    {
        var style = cell.Style;
        var endColumn = Math.Min(startColumn + cell.ColumnSpan, columns.Length) - 1;
        var inlineSize = columns[endColumn].Offset + columns[endColumn].Size - columns[startColumn].Offset;
        var builder = ConstraintSpaceBuilder.CreateForCell(tableStyle, cell, isMeasuring);
        builder.AvailableSize = new LogicalSize(inlineSize, blockSize);
        builder.PercentageSize = new LogicalSize(percentageInlineSize, LayoutUnit.Indefinite);
        builder.IsFixedInlineSize = true;
        builder.IsFixedBlockSize = !blockSize.IsIndefinite;
        builder.IsInitialBlockSizeIndefinite = isInitialBlockSizeIndefinite;
        var hasSharedBorders = tableStyle.List.BorderCollapse is CssValueKeyword.Collapse;
        var isParallel = tableStyle.Direction.IsParallelTo(style.Direction);
        var space = builder.Build();
        space.TableCell = new TableCellConstraints(
            style.Direction.ToLogical(tableStyle.Direction.ToPhysical(borders)),
            startColumn,
            isParallel ? baseline : null,
            hasSharedBorders,
            !hasSharedBorders && style.List.EmptyCells is CssValueKeyword.Hide,
            hasTableBlockSize || style.LogicalHeight.IsPixels);
        return space;
    }
}
