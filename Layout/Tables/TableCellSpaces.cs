// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Tables;

// Creates the space for a cell.
internal static class TableCellSpaces
{
    // The height is indefinite until that of the row is known.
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
        var cellBaseline = tableStyle.Direction.IsParallelTo(style.Direction)
            ? baseline
            : null;
        var space = builder.Build();
        space.TableCell = new TableCellConstraints(
            style.Direction.ToLogical(tableStyle.Direction.ToPhysical(borders)),
            startColumn,
            cellBaseline,
            hasSharedBorders,
            !hasSharedBorders && style.List.EmptyCells is CssValueKeyword.Hide,
            hasTableBlockSize || style.LogicalHeight.IsPixels,
            AreAllHidden(columns.AsSpan(startColumn, endColumn - startColumn + 1)));
        return space;
    }

    private static bool AreAllHidden(ReadOnlySpan<TableColumnLocation> columns)
    {
        foreach (var column in columns)
        {
            if (!column.IsCollapsed)
            {
                return false;
            }
        }

        return true;
    }
}
