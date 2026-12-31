// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Tables;

// Finds the width of a table and of its columns.
internal sealed class TableWidths
{
    private const float FullPercentage = 100;

    // The width of a table whose percentages do not leave any room for its other columns
    private static readonly LayoutUnit MaximumSize = LayoutUnit.FromPixels(1000000);

    private readonly LayoutTable _table;
    private readonly ConstraintSpace _space;
    private readonly BoxStrut _borderPadding;
    private readonly List<TableColumn> _columns;

    // The borders, paddings and distances between columns
    private readonly LayoutUnit _undistributableSize;
    private readonly LayoutUnit _distributableSize;
    private readonly LayoutUnit[] _sizes;

    // The width of the longest word in the captions
    public LayoutUnit CaptionMinimum { get; }

    public bool IsGridEmpty => _columns.Count == 0;

    public bool HasCollapsedColumns { get; }

    // The width of a table that does not have columns
    public LayoutUnit EmptySize
    {
        get
        {
            var style = _table.Style;
            if (_space.IsFixedInlineSize || _space.IsInlineStretched || !style.LogicalWidth.IsAuto || !style.LogicalMinWidth.IsAuto)
            {
                return _distributableSize + _undistributableSize;
            }

            if (!CaptionMinimum.IsZero)
            {
                return LayoutUnit.Max(CaptionMinimum, _borderPadding.InlineSum);
            }

            return _table.HasCollapsedBorders
                ? LayoutUnit.Zero
                : _distributableSize + _borderPadding.InlineSum;
        }
    }

    public TableWidths(LayoutTable table, ConstraintSpace space, BoxStrut borderPadding)
    {
        _table = table;
        _space = space;
        _borderPadding = borderPadding;
        _columns = table.Columns;
        _undistributableSize = GetUndistributableSize(table, borderPadding);
        CaptionMinimum = MeasureCaptions(table, space);
        _distributableSize = ComputeDistributableSize();
        _sizes = _columns.Count == 0
            ? []
            : Distribute();
        foreach (var column in _columns)
        {
            HasCollapsedColumns |= column.IsCollapsed;
        }
    }

    public static MinMaxSizesResult ComputeMinMaxSizes(LayoutTable table, ConstraintSpace space, BoxStrut borderPadding)
    {
        var sizes = ComputeGridSizes(table, GetUndistributableSize(table, borderPadding), false);
        sizes.Encompass(MeasureCaptions(table, space));
        if (table.IsFixedLayout && table.Style.LogicalWidth.HasPercentage)
        {
            sizes.Maximum = MaximumSize;
        }

        return new MinMaxSizesResult(sizes);
    }

    // The places of the columns. Hidden ones can still count with their width.
    public ImmutableArray<TableColumnLocation> CreateLocations(bool shrinksCollapsed)
    {
        var spacing = _table.BorderSpacing.Inline;
        var offset = spacing;
        var isFirst = true;
        var locations = ImmutableArray.CreateBuilder<TableColumnLocation>(_columns.Count);
        for (var i = 0; i < _columns.Count; i++)
        {
            var isHidden = (_columns[i].IsMergeable && _sizes[i].IsZero) || (shrinksCollapsed && _columns[i].IsCollapsed);
            if (isHidden)
            {
                locations.Add(new TableColumnLocation(offset, LayoutUnit.Zero, true));
                continue;
            }

            if (!isFirst)
            {
                offset += spacing;
            }

            isFirst = false;
            locations.Add(new TableColumnLocation(offset, _sizes[i], false));
            offset += _sizes[i];
        }

        return locations.MoveToImmutable();
    }

    public LayoutUnit GetTableSize(ImmutableArray<TableColumnLocation> columns)
    {
        return columns[^1].Offset + columns[^1].Size + _borderPadding.InlineSum + _table.BorderSpacing.Inline;
    }

    private static LayoutUnit GetUndistributableSize(LayoutTable table, BoxStrut borderPadding)
    {
        var count = 0;
        foreach (var column in table.Columns)
        {
            count += column.IsMergeable
                ? 0
                : 1;
        }

        // One distance is before the first column, and one after the last one.
        return borderPadding.InlineSum + (table.BorderSpacing.Inline * (Math.Max(count - 1, 0) + 2));
    }

    private static LayoutUnit MeasureCaptions(LayoutTable table, ConstraintSpace space)
    {
        var minimum = LayoutUnit.Zero;
        foreach (var caption in table.Grid.Captions)
        {
            var builder = new ConstraintSpaceBuilder(table.Style, caption.Style, table.Tree, true, true)
            {
                AvailableBlockSize = LayoutUnit.Indefinite,
            };
            var captionSpace = builder.Build();
            var sizes = BoxSizes.ComputeContribution(table.Style, caption, captionSpace).Sizes;
            var margins = BoxEdges.ComputeMargins(captionSpace, caption.Style, space.Direction);
            minimum = LayoutUnit.Max(minimum, sizes.Minimum + margins.InlineSum);
        }

        return minimum;
    }

    // The smallest and the largest useful width of the columns together
    private static MinMaxSizes ComputeGridSizes(LayoutTable table, LayoutUnit undistributableSize, bool isLayout)
    {
        var sizes = default(MinMaxSizes);
        var percentageEstimate = LayoutUnit.Zero;
        var otherSize = LayoutUnit.Zero;
        var totalPercentage = 0f;
        foreach (var column in table.Columns)
        {
            var maximum = column.Maximum!.Value;
            sizes.Minimum += table.IsFixedLayout && column.IsFixed
                ? maximum
                : column.Minimum!.Value;
            sizes.Maximum += maximum;
            if (column.Percentage is > 0)
            {
                if (maximum > LayoutUnit.Zero)
                {
                    // The table has to be so wide that the percentage is enough for the column.
                    var size = (maximum - column.PercentageEdges).ToSingle();
                    var estimate = LayoutUnit.FromPixels(FullPercentage / column.Percentage.Value * size);
                    percentageEstimate = LayoutUnit.Max(percentageEstimate, estimate);
                }
            }
            else
            {
                otherSize += maximum;
            }

            totalPercentage += column.Percentage ?? 0;
        }

        totalPercentage = Math.Min(totalPercentage, FullPercentage);
        if (totalPercentage > 0 && AllowsPercentages(table, isLayout))
        {
            if (!otherSize.IsZero)
            {
                var size = totalPercentage == FullPercentage
                    ? MaximumSize
                    : LayoutUnit.FromPixels(FullPercentage / (FullPercentage - totalPercentage) * otherSize.ToSingle());
                sizes.Maximum = LayoutUnit.Max(sizes.Maximum, size);
            }

            sizes.Maximum = LayoutUnit.Max(sizes.Maximum, percentageEstimate);
        }

        sizes.Maximum = LayoutUnit.Max(sizes.Minimum, sizes.Maximum);
        sizes.Add(undistributableSize);
        return sizes;
    }

    // While the size of a cell or flexbox is measured, percentages in a table inside would make it
    // far too wide.
    private static bool AllowsPercentages(LayoutTable table, bool isLayout)
    {
        if (SizeKeywords.Find(table.Style.LogicalWidth) is SizeKeyword.MaxContent)
        {
            return false;
        }

        if (isLayout)
        {
            return true;
        }

        var box = FindContainer(table);
        while (box is not null)
        {
            if (box.Kind is LayoutBoxKind.TableCell or LayoutBoxKind.Flex or LayoutBoxKind.Grid)
            {
                return false;
            }

            box = FindContainer(box);
        }

        return true;
    }

    // The box that the position of this one relates to. For an absolute box, this can be far
    // outside.
    private static LayoutBox? FindContainer(LayoutBox box)
    {
        var container = box.FindContainingBox();
        while (container?.FindContainingBox() is { } next && box.IsAbsolute)
        {
            var isContainer = box.Style.IsFixed
                ? container.ContainsFixedBoxes
                : container.ContainsAbsoluteBoxes;
            if (isContainer)
            {
                return container;
            }

            container = next;
        }

        return container;
    }

    private LayoutUnit ComputeDistributableSize()
    {
        if (_space.IsFixedInlineSize)
        {
            return (_space.AvailableSize.Inline - _undistributableSize).ClampNegativeToZero();
        }

        var gridSizes = ComputeGridSizes(_table, _undistributableSize, true);
        var size = BoxSizes.ComputeTableInlineSize(_space, _table, _borderPadding, gridSizes);
        return LayoutUnit.Max(size, CaptionMinimum) - _undistributableSize;
    }

    private LayoutUnit[] Distribute()
    {
        return _table.IsFixedLayout
            ? TableColumnSizes.DistributeFixed(_distributableSize, _columns)
            : TableColumnSizes.Distribute(_distributableSize, CollectionsMarshal.AsSpan(_columns), true);
    }
}
