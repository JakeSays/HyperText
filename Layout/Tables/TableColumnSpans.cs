// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Distributes the width of a cell over several columns to these columns.
internal static class TableColumnSpans
{
    public static void DistributeFixed(TableSpanningCell cell, LayoutUnit spacing, List<TableColumn> allColumns)
    {
        var columns = CollectionsMarshal.AsSpan(allColumns).Slice(cell.StartColumn, cell.Span);
        var innerSpacing = SumInnerSpacing(columns, spacing);
        var count = 0;
        foreach (var column in columns)
        {
            count += column.IsMergeable
                ? 0
                : 1;
        }

        var size = cell.Size;
        var minimum = size.IsConstrained
            ? (size.Minimum - innerSpacing).ClampNegativeToZero()
            : LayoutUnit.Zero;
        var maximum = (size.Maximum - innerSpacing).ClampNegativeToZero();
        var minimumShare = LayoutUnit.FromPixels(minimum.ToSingle() / count);
        var maximumShare = LayoutUnit.FromPixels(maximum.ToSingle() / count);
        var minimumRest = minimum;
        var maximumRest = maximum;
        TableColumn? last = null;
        foreach (var column in columns)
        {
            if (column.IsMergeable)
            {
                continue;
            }

            last = column;
            minimumRest -= minimumShare;
            maximumRest -= maximumShare;
            if (column.Minimum is null)
            {
                column.IsConstrained |= size.IsConstrained;
                column.Minimum = minimumShare;
            }

            if (column.Maximum is null)
            {
                column.IsConstrained |= size.IsConstrained;
                column.Maximum = maximumShare;
            }

            if (column.Percentage is null && !column.IsConstrained && size.Percentage is not null)
            {
                column.Percentage = size.Percentage / count;
            }
        }

        last!.Minimum += minimumRest;
        last.Maximum += maximumRest;
    }

    public static void Distribute(TableSpanningCell cell, LayoutUnit spacing, List<TableColumn> allColumns)
    {
        if (allColumns.Count == 0)
        {
            return;
        }

        var span = Math.Min(cell.Span, allColumns.Count - cell.StartColumn);
        var columns = CollectionsMarshal.AsSpan(allColumns).Slice(cell.StartColumn, span);
        var innerSpacing = SumInnerSpacing(columns, spacing);
        var minimum = (cell.Size.Minimum - innerSpacing).ClampNegativeToZero();
        var maximum = (cell.Size.Maximum - innerSpacing).ClampNegativeToZero();
        foreach (var column in columns)
        {
            column.DefineSizes();
        }

        if (cell.Size.Percentage is { } percentage)
        {
            DistributePercentage(percentage, columns);
        }

        var sizes = TableColumnSizes.Distribute(minimum, columns, true);
        for (var i = 0; i < columns.Length; i++)
        {
            columns[i].Minimum = LayoutUnit.Max(columns[i].Minimum!.Value, sizes[i]);
        }

        sizes = TableColumnSizes.Distribute(maximum, columns, cell.Size.IsConstrained);
        for (var i = 0; i < columns.Length; i++)
        {
            var size = LayoutUnit.Max(columns[i].Minimum!.Value, columns[i].Maximum!.Value);
            columns[i].Maximum = LayoutUnit.Max(size, sizes[i]);
        }
    }

    private static LayoutUnit SumInnerSpacing(ReadOnlySpan<TableColumn> columns, LayoutUnit spacing)
    {
        var sum = LayoutUnit.Zero;
        var isFirst = true;
        foreach (var column in columns)
        {
            if (column.IsMergeable)
            {
                continue;
            }

            if (!isFirst)
            {
                sum += spacing;
            }

            isFirst = false;
        }

        return sum;
    }

    // Columns that lack a percentage get what is left of the percentage of the cell.
    private static void DistributePercentage(float percentage, ReadOnlySpan<TableColumn> columns)
    {
        var rest = percentage;
        var otherCount = 0;
        var otherSize = LayoutUnit.Zero;
        foreach (var column in columns)
        {
            if (column.IsMergeable)
            {
                continue;
            }

            if (column.Percentage is { } columnPercentage)
            {
                rest -= columnPercentage;
            }
            else
            {
                otherCount++;
                otherSize += column.Maximum!.Value;
            }
        }

        if (rest <= 0 || otherCount == 0)
        {
            return;
        }

        foreach (var column in columns)
        {
            if (column.Percentage is null && !column.IsMergeable)
            {
                column.Percentage = otherSize.IsZero
                    ? rest / otherCount
                    : rest * column.Maximum!.Value.ToSingle() / otherSize.ToSingle();
            }
        }
    }
}
