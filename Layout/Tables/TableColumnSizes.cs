// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Distributes the width of a table to its columns.
internal static class TableColumnSizes
{
    // The algorithm of CSS Tables: the columns are wider in each guess than in the one before. The
    // result is between two guesses.
    public static LayoutUnit[] Distribute(LayoutUnit size, ReadOnlySpan<TableColumn> columns, bool canStretchConstrained)
    {
        var percentageColumns = default(ColumnGroup);
        var constrainedColumns = default(ColumnGroup);
        var autoColumns = default(ColumnGroup);
        var totalPercentage = 0f;
        foreach (var column in columns)
        {
            if (column.IsMergeable)
            {
                continue;
            }

            var minimum = column.Minimum!.Value;
            var maximum = column.Maximum!.Value;
            if (column.Percentage is { } percentage)
            {
                totalPercentage += percentage;
                percentageColumns.Add(minimum, column.ResolvePercentage(size));
            }
            else if (column.IsConstrained)
            {
                constrainedColumns.Add(minimum, maximum);
            }
            else
            {
                autoColumns.Add(minimum, maximum);
            }
        }

        var minimumGuess = percentageColumns.Minimum + constrainedColumns.Minimum + autoColumns.Minimum;
        var percentageGuess = percentageColumns.Maximum + constrainedColumns.Minimum + autoColumns.Minimum;
        var specifiedGuess = percentageColumns.Maximum + constrainedColumns.Maximum + autoColumns.Minimum;
        var maximumGuess = percentageColumns.Maximum + constrainedColumns.Maximum + autoColumns.Maximum;
        size = LayoutUnit.Max(size, minimumGuess);
        var sizes = new LayoutUnit[columns.Length];
        if (minimumGuess >= size)
        {
            SetSizes(sizes, columns, size, false, false, false);
            return sizes;
        }

        if (percentageGuess >= size)
        {
            SetSizes(sizes, columns, size, false, false, false);
            Share(sizes, columns, size, ColumnKind.Percentage, percentageColumns, size - minimumGuess, true);
            return sizes;
        }

        if (specifiedGuess >= size)
        {
            SetSizes(sizes, columns, size, true, false, false);
            Share(sizes, columns, size, ColumnKind.Constrained, constrainedColumns, size - percentageGuess, true);
            return sizes;
        }

        if (maximumGuess >= size)
        {
            var isExact = maximumGuess == size;
            SetSizes(sizes, columns, size, true, true, isExact);
            if (!isExact)
            {
                Share(sizes, columns, size, ColumnKind.Auto, autoColumns, size - specifiedGuess, true);
            }

            return sizes;
        }

        // The table is wider than its columns need.
        SetSizes(sizes, columns, size, true, true, true);
        var rest = size - maximumGuess;
        if (autoColumns.Count > 0)
        {
            Share(sizes, columns, size, ColumnKind.Auto, autoColumns, rest, false);
        }
        else if (constrainedColumns.Count > 0 && canStretchConstrained)
        {
            Share(sizes, columns, size, ColumnKind.Constrained, constrainedColumns, rest, false);
        }
        else if (percentageColumns.Count > 0)
        {
            SharePercentages(sizes, columns, rest, totalPercentage, percentageColumns.Count);
        }

        return sizes;
    }

    // The width of the columns for "table-layout: fixed", where the content does not matter.
    public static LayoutUnit[] DistributeFixed(LayoutUnit size, List<TableColumn> columns)
    {
        var sizes = new LayoutUnit[columns.Count];
        var percentageCount = 0;
        var fixedCount = 0;
        var emptyCount = 0;
        var percentageSize = LayoutUnit.Zero;
        var fixedSize = LayoutUnit.Zero;
        foreach (var column in columns)
        {
            if (column.Percentage is not null)
            {
                percentageCount++;
                percentageSize += column.ResolvePercentage(size);
            }
            else if (IsFixedWithSize(column))
            {
                fixedCount++;
                fixedSize += column.Maximum!.Value;
            }
            else if (IsFixedAndEmpty(column))
            {
                emptyCount++;
            }
        }

        var autoCount = columns.Count - percentageCount - fixedCount - emptyCount;
        var assignedSize = LayoutUnit.Zero;
        var last = -1;
        if (fixedCount > 0)
        {
            // If there are only such columns, they fill the whole table.
            var targetSize = (size - percentageSize).ClampNegativeToZero();
            var isScaled = (fixedSize < targetSize && autoCount == 0) || fixedSize > size;
            var scale = isScaled
                ? targetSize.ToSingle() / fixedSize.ToSingle()
                : 1;
            for (var i = 0; i < sizes.Length; i++)
            {
                if (columns[i].Percentage is null && IsFixedWithSize(columns[i]))
                {
                    last = i;
                    sizes[i] = LayoutUnit.FromPixels(scale * columns[i].Maximum!.Value.ToSingle());
                    assignedSize += sizes[i];
                }
            }
        }

        if (assignedSize >= size)
        {
            return sizes;
        }

        if (percentageCount > 0)
        {
            var restForPercentages = size - assignedSize;
            var isScaled = (percentageSize < restForPercentages && autoCount == 0) || percentageSize > restForPercentages;
            var scale = isScaled
                ? restForPercentages.ToSingle() / percentageSize.ToSingle()
                : 1;
            var share = LayoutUnit.FromPixels(restForPercentages.ToSingle() / percentageCount);
            for (var i = 0; i < sizes.Length; i++)
            {
                if (columns[i].Percentage is null)
                {
                    continue;
                }

                last = i;
                sizes[i] = isScaled && percentageSize.IsZero
                    ? share
                    : LayoutUnit.FromPixels(scale * columns[i].ResolvePercentage(size).ToSingle());
                assignedSize += sizes[i];
            }
        }

        // All other columns are equally wide. Columns with a width of zero stay empty, unless all
        // of them are like this.
        var rest = size - assignedSize;
        var usesEmptyColumns = emptyCount == columns.Count;
        var shareCount = usesEmptyColumns
            ? emptyCount
            : autoCount;
        var restShare = LayoutUnit.FromPixels(rest.ToSingle() / shareCount);
        for (var i = 0; i < sizes.Length; i++)
        {
            if (columns[i].Percentage is not null
                || IsFixedWithSize(columns[i])
                || (IsFixedAndEmpty(columns[i]) && !usesEmptyColumns))
            {
                continue;
            }

            last = i;
            sizes[i] = restShare;
            assignedSize += restShare;
        }

        sizes[last] += size - assignedSize;
        return sizes;
    }

    private static bool IsFixedWithSize(TableColumn column)
    {
        return column.IsFixed && !column.Maximum!.Value.IsZero;
    }

    private static bool IsFixedAndEmpty(TableColumn column)
    {
        return column.IsConstrained && column.Maximum is { IsZero: true };
    }

    private static ColumnKind FindKind(TableColumn column)
    {
        if (column.IsMergeable)
        {
            return ColumnKind.Mergeable;
        }

        if (column.Percentage is not null)
        {
            return ColumnKind.Percentage;
        }

        return column.IsConstrained
            ? ColumnKind.Constrained
            : ColumnKind.Auto;
    }

    // Sets the size of each column to its smaller or larger limit.
    private static void SetSizes(
        LayoutUnit[] sizes,
        ReadOnlySpan<TableColumn> columns,
        LayoutUnit tableSize,
        bool usesPercentages,
        bool usesConstraints,
        bool usesMaximum)
    {
        for (var i = 0; i < columns.Length; i++)
        {
            var column = columns[i];
            sizes[i] = FindKind(column) switch
            {
                ColumnKind.Mergeable => LayoutUnit.Zero,
                ColumnKind.Percentage => usesPercentages
                    ? column.ResolvePercentage(tableSize)
                    : column.Minimum!.Value,
                ColumnKind.Constrained => usesConstraints
                    ? column.Maximum!.Value
                    : column.Minimum!.Value,
                ColumnKind.Auto => usesMaximum
                    ? column.Maximum!.Value
                    : column.Minimum!.Value,
                _ => throw new InvalidOperationException("The kind of the column is not defined."),
            };
        }
    }

    // Adds an amount to the columns of a kind: relative to the distance between their limits, or to
    // their larger limit.
    private static void Share(
        LayoutUnit[] sizes,
        ReadOnlySpan<TableColumn> columns,
        LayoutUnit tableSize,
        ColumnKind kind,
        ColumnGroup group,
        LayoutUnit amount,
        bool usesIncrease)
    {
        var totalWeight = usesIncrease
            ? group.Increase
            : group.Maximum;
        var rest = amount;
        var last = -1;
        for (var i = 0; i < columns.Length; i++)
        {
            if (FindKind(columns[i]) != kind)
            {
                continue;
            }

            last = i;
            var maximum = kind is ColumnKind.Percentage
                ? columns[i].ResolvePercentage(tableSize)
                : columns[i].Maximum!.Value;
            var weight = usesIncrease
                ? maximum - columns[i].Minimum!.Value
                : maximum;
            var share = totalWeight > LayoutUnit.Zero
                ? amount.Scale(weight, totalWeight)
                : amount / group.Count;
            rest -= share;
            sizes[i] += share;
        }

        if (last >= 0)
        {
            sizes[last] += rest;
        }
    }

    private static void SharePercentages(
        LayoutUnit[] sizes,
        ReadOnlySpan<TableColumn> columns,
        LayoutUnit amount,
        float totalPercentage,
        int count)
    {
        var rest = amount;
        var last = -1;
        for (var i = 0; i < columns.Length; i++)
        {
            if (FindKind(columns[i]) is not ColumnKind.Percentage)
            {
                // Columns with a width in pixels disappear in this case.
                sizes[i] = LayoutUnit.Zero;
                continue;
            }

            last = i;
            var share = totalPercentage == 0
                ? amount / count
                : LayoutUnit.FromPixels(amount.ToSingle() * columns[i].Percentage!.Value / totalPercentage);
            rest -= share;
            sizes[i] += share;
        }

        // Chromium does not correct the rounding error of a single column, so neither does this
        // method.
        if (last > 0)
        {
            sizes[last] += rest;
        }
    }

    private enum ColumnKind : byte
    {
        Mergeable,
        Percentage,

        // The style defines a width in pixels.
        Constrained,
        Auto,
    }

    // The sums over all columns of a kind
    private struct ColumnGroup
    {
        public int Count { get; private set; }

        public LayoutUnit Minimum { get; private set; }

        public LayoutUnit Maximum { get; private set; }

        public LayoutUnit Increase { get; private set; }

        public void Add(LayoutUnit minimum, LayoutUnit maximum)
        {
            Count++;
            Minimum += minimum;
            Maximum += maximum;
            Increase += maximum - minimum;
        }
    }
}
