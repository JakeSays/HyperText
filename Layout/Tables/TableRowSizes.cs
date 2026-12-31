// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Tables;

// Distributes the height of a table to its sections and rows.
internal static class TableRowSizes
{
    // Makes the rows of a cell high enough for it. The sort order matters, because each cell
    // changes the rows for the next one.
    public static void DistributeSpans(List<TableRowSpan> spans, LayoutUnit spacing, List<TableRowSize> rows)
    {
        var sortedSpans = spans.ToArray();
        Sort(sortedSpans, new TableRowSpan[sortedSpans.Length]);
        foreach (var span in sortedSpans)
        {
            Distribute(
                CollectionsMarshal.AsSpan(rows).Slice(span.StartRow, span.RowCount),
                span.MinimumBlockSize,
                true,
                spacing,
                LayoutUnit.Indefinite);
        }
    }

    // The rows grow until they fill the size. The height that percentages relate to can be
    // indefinite.
    public static void Distribute(ReadOnlySpan<TableRowSize> rows, LayoutUnit size, bool isSpan, LayoutUnit spacing, LayoutUnit percentageBase)
    {
        if (rows.IsEmpty)
        {
            return;
        }

        var spanStarts = new List<TableRowSize>();
        var percentageRows = new List<TableRowSize>();
        var freeRows = new List<TableRowSize>();
        var emptyRows = new List<TableRowSize>();
        var freeEmptyRows = new List<TableRowSize>();
        var visibleRows = new List<TableRowSize>();
        var constrainedCount = 0;
        var totalSize = LayoutUnit.Zero;
        var totalDeficit = LayoutUnit.Zero;
        for (var i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            totalSize += row.BlockSize;
            if (isSpan && i > 0 && row.HasSpanStart)
            {
                spanStarts.Add(row);
            }

            var isEmpty = row.BlockSize.IsZero;
            var hasPercentage = row.Percentage is not null and not 0 && !percentageBase.IsIndefinite;
            if (hasPercentage && row.GetDeficit(percentageBase) is { IsZero: false } deficit)
            {
                percentageRows.Add(row);
                totalDeficit += deficit;
                isEmpty = false;
            }

            var isConstrained = row.IsConstrained && (row.Percentage is null || !percentageBase.IsIndefinite);
            if (isEmpty)
            {
                emptyRows.Add(row);
                if (!isConstrained)
                {
                    freeEmptyRows.Add(row);
                }

                continue;
            }

            visibleRows.Add(row);
            if (isConstrained)
            {
                constrainedCount++;
            }
            else
            {
                freeRows.Add(row);
            }
        }

        var rest = size - (spacing * (rows.Length - 1)) - totalSize;
        if (rest <= LayoutUnit.Zero)
        {
            return;
        }

        // First, rows with a percentage get their height. What remains goes to the rows that lack a
        // height, if there are some.
        if (percentageRows.Count > 0)
        {
            var amount = LayoutUnit.Min(totalDeficit, rest);
            Grow(percentageRows, amount, row => amount.Scale(row.GetDeficit(percentageBase), totalDeficit));
            rest -= amount;
            totalSize += amount;
            if (rest <= LayoutUnit.Zero)
            {
                return;
            }
        }

        if (spanStarts.Count > 0)
        {
            Grow(spanStarts, rest, _ => rest / spanStarts.Count);
            return;
        }

        if (freeRows.Count > 0)
        {
            var freeSize = LayoutUnit.Zero;
            foreach (var row in freeRows)
            {
                freeSize += row.BlockSize;
            }

            Grow(freeRows, rest, row => rest.Scale(row.BlockSize, freeSize));
            return;
        }

        var hasOnlyEmptyRows = emptyRows.Count == rows.Length;
        if (hasOnlyEmptyRows && isSpan)
        {
            emptyRows[^1].BlockSize += rest;
            return;
        }

        if (emptyRows.Count > 0 && !isSpan && emptyRows.Count + constrainedCount == rows.Length)
        {
            var growingRows = freeEmptyRows.Count > 0
                ? freeEmptyRows
                : emptyRows;
            Grow(growingRows, rest, _ => rest / growingRows.Count);
            return;
        }

        if (visibleRows.Count > 0)
        {
            Grow(visibleRows, rest, row => rest.Scale(row.BlockSize, totalSize));
        }
    }

    // The bodies of the table grow before its header and footer do.
    public static void DistributeToSections(LayoutUnit spacing, LayoutUnit tableSize, List<TableSectionSize> sections, List<TableRowSize> rows)
    {
        if (sections.Count == 0)
        {
            return;
        }

        var size = (tableSize - (spacing * (sections.Count + 1))).ClampNegativeToZero();
        var minimumSize = LayoutUnit.Zero;
        var percentageSize = LayoutUnit.Zero;
        var percentageSections = new List<TableSectionSize>();
        var hasBody = false;
        foreach (var section in sections)
        {
            hasBody |= section.IsBody;
            minimumSize += section.BlockSize;
            if (section.Percentage is null)
            {
                percentageSize += section.BlockSize;
            }
            else
            {
                percentageSize += section.ResolvePercentage(size);
                percentageSections.Add(section);
            }
        }

        if (size <= minimumSize)
        {
            return;
        }

        if (percentageSize > minimumSize)
        {
            var amount = LayoutUnit.Min(percentageSize, size) - minimumSize;
            var difference = percentageSize - minimumSize;
            var amountRest = amount;
            foreach (var section in percentageSections)
            {
                var share = amount.Scale(section.ResolvePercentage(size) - section.BlockSize, difference);
                section.Grow(share);
                amountRest -= share;
            }

            percentageSections[^1].Grow(amountRest);
            minimumSize += amount;
        }

        if (size > minimumSize)
        {
            var growingSections = FindGrowingSections(sections, hasBody);
            var amount = size - minimumSize;
            var total = LayoutUnit.Zero;
            foreach (var section in growingSections)
            {
                total += section.BlockSize;
            }

            var amountRest = amount;
            foreach (var section in growingSections)
            {
                var share = total > LayoutUnit.Zero
                    ? amount.Scale(section.BlockSize, total)
                    : amount / growingSections.Count;
                section.Grow(share);
                amountRest -= share;
            }

            growingSections[^1].Grow(amountRest);
        }

        foreach (var section in sections)
        {
            if (section.HasGrown)
            {
                var sectionRows = CollectionsMarshal.AsSpan(rows).Slice(section.StartRow, section.RowCount);
                Distribute(sectionRows, section.BlockSize, false, spacing, section.BlockSize);
            }
        }
    }

    // Sections that lack a height, or else those with one in pixels, or else those with a
    // percentage.
    private static List<TableSectionSize> FindGrowingSections(List<TableSectionSize> sections, bool hasBody)
    {
        var candidates = hasBody
            ? sections.FindAll(static section => section.IsBody)
            : sections;
        var autoSections = candidates.FindAll(static section => !section.IsConstrained);
        if (autoSections.Count > 0)
        {
            return autoSections;
        }

        var fixedSections = candidates.FindAll(static section => section.Percentage is null);
        return fixedSections.Count > 0
            ? fixedSections
            : candidates;
    }

    // The last row gets what remains because of rounding.
    private static void Grow(List<TableRowSize> rows, LayoutUnit amount, Func<TableRowSize, LayoutUnit> getShare)
    {
        var rest = amount;
        foreach (var row in rows)
        {
            var share = getShare(row);
            row.BlockSize += share;
            rest -= share;
        }

        rows[^1].BlockSize += rest;
    }

    // Merge sort, because the comparison is not a complete order, and the methods of the framework
    // need one.
    private static void Sort(Span<TableRowSpan> spans, Span<TableRowSpan> buffer)
    {
        if (spans.Length < 2)
        {
            return;
        }

        var middle = spans.Length / 2;
        Sort(spans[..middle], buffer[..middle]);
        Sort(spans[middle..], buffer[middle..]);
        spans.CopyTo(buffer);
        var left = 0;
        var right = middle;
        for (var i = 0; i < spans.Length; i++)
        {
            var takesRight = left == middle || (right < spans.Length && buffer[right].Precedes(buffer[left]));
            if (takesRight)
            {
                spans[i] = buffer[right];
                right++;
            }
            else
            {
                spans[i] = buffer[left];
                left++;
            }
        }
    }
}
