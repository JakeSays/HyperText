// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Absolute;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;

namespace Std.Html.Layout.Tables;

// Lays out a table: finds the width of the columns, measures all cells, distributes the height, and then lays out the sections
// with these sizes.
internal sealed class TableLayoutAlgorithm
{
    private readonly LayoutTable _table;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;
    private readonly LogicalSize _spacing;
    private readonly CssWritingDirection _direction;

    public TableLayoutAlgorithm(LayoutTable table, ConstraintSpace space, BoxGeometry geometry)
    {
        _table = table;
        _space = space;
        _builder = new BoxFragmentBuilder(table, space, geometry);
        _borderPadding = geometry.BorderPadding;
        _spacing = table.BorderSpacing;
        _direction = table.Style.Direction;
    }

    // The width of the table, which depends on that of its columns.
    public static LayoutUnit ComputeInlineSize(LayoutTable table, ConstraintSpace space, BoxStrut borderPadding)
    {
        var widths = new TableWidths(table, space, borderPadding);
        if (widths.IsGridEmpty)
        {
            return widths.EmptySize;
        }

        var columns = widths.CreateLocations(true);
        return LayoutUnit.Max(widths.GetTableSize(columns), widths.CaptionMinimum);
    }

    public LayoutUnit ComputeCaptionBlockSize()
    {
        LayoutCaptions(out var blockSize);
        return blockSize;
    }

    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        return TableWidths.ComputeMinMaxSizes(_table, _space, _borderPadding);
    }

    public LayoutResult Layout()
    {
        var widths = new TableWidths(_table, _space, _borderPadding);
        var columns = widths.CreateLocations(false);
        var gridInlineSize = widths.IsGridEmpty
            ? widths.EmptySize
            : widths.GetTableSize(columns);
        var captions = LayoutCaptions(out var captionsSize);
        var measurement = new TableMeasurement(_table, columns, gridInlineSize - _borderPadding.InlineSum);
        var minimumGridSize = DistributeBlockSize(measurement, gridInlineSize - _borderPadding.InlineSum, captionsSize);

        // Hidden columns take part in the measurement, but do not have a width in the result.
        if (widths.HasCollapsedColumns)
        {
            columns = widths.CreateLocations(true);
        }

        return CreateFragment(columns, measurement, captions, minimumGridSize, widths.IsGridEmpty ? default : _spacing);
    }

    private List<CaptionResult> LayoutCaptions(out LayoutUnit blockSize)
    {
        blockSize = LayoutUnit.Zero;
        var captions = new List<CaptionResult>();
        var inlineSize = _builder.Size.Inline;
        foreach (var caption in _table.Grid.Captions)
        {
            var builder = new ConstraintSpaceBuilder(_table.Style, caption.Style, _table.Tree, true, _space.IsMeasuring)
            {
                AvailableSize = new LogicalSize(inlineSize, LayoutUnit.Indefinite),
                InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            };
            var result = caption.Layout(builder.Build());
            var size = result.Fragment.GetSize(_direction);
            var margins = BoxEdges.ComputeMargins(caption.Style, inlineSize, _direction);
            margins = BoxEdges.ResolveAutoMargins(margins, caption.Style, _table.Style, inlineSize, size.Inline);
            captions.Add(new CaptionResult(caption, result, margins));
            blockSize += size.Block + margins.BlockSum;
        }

        return captions;
    }

    // Applies the height that the style defines. Returns the smallest height of the table without its captions.
    private LayoutUnit DistributeBlockSize(TableMeasurement measurement, LayoutUnit inlineSize, LayoutUnit captionsSize)
    {
        var styledSize = ComputeStyledBlockSize(inlineSize, captionsSize);
        var minimumSize = LayoutUnit.Zero;
        var isEmptyInOldDocument = _table.Tree.IsQuirksMode && _table.Grid.Sections.Count == 0;
        if (!styledSize.IsIndefinite && !isEmptyInOldDocument)
        {
            minimumSize = styledSize;
            var size = (styledSize - _borderPadding.BlockSum).ClampNegativeToZero();
            if (size > measurement.MinimumBlockSize)
            {
                TableRowSizes.DistributeToSections(_spacing.Block, size, measurement.Sections, measurement.Rows);
            }
        }

        foreach (var row in measurement.Rows)
        {
            if (!row.IsCollapsed)
            {
                continue;
            }

            if (!minimumSize.IsZero)
            {
                minimumSize -= row.BlockSize;
                if (measurement.Rows.Count > 1)
                {
                    minimumSize -= _spacing.Block;
                }
            }

            row.BlockSize = LayoutUnit.Zero;
        }

        return minimumSize;
    }

    private LayoutUnit ComputeStyledBlockSize(LayoutUnit inlineSize, LayoutUnit captionsSize)
    {
        if (_space.IsInitialBlockSizeIndefinite && !_space.IsFixedBlockSize)
        {
            return LayoutUnit.Indefinite;
        }

        // A minimum height also makes an empty table higher.
        var minimumHeight = _table.Style.LogicalMinHeight;
        var hasMinimum = !minimumHeight.HasAuto
            && !new BlockSizeResolver(_space, _table.Style, _borderPadding).ResolveMain(minimumHeight, null).IsIndefinite;
        var intrinsicSize = hasMinimum
            ? _borderPadding.BlockSum
            : LayoutUnit.Indefinite;
        LayoutUnit? availableSize = _space.AvailableSize.Block.IsIndefinite
            ? null
            : (_space.AvailableSize.Block - captionsSize).ClampNegativeToZero();
        return BoxSizes.ComputeBlockSize(_space, _table, _borderPadding, intrinsicSize, inlineSize, availableSize);
    }

    private LayoutResult CreateFragment(
        ImmutableArray<TableColumnLocation> columns,
        TableMeasurement measurement,
        List<CaptionResult> captions,
        LayoutUnit minimumGridSize,
        LogicalSize spacing)
    {
        _builder.LineOffset = _space.FlowOffset.Line;
        _builder.BlockOffset = _space.FlowOffset.Block;
        var gridStart = AddCaptions(captions, CssValueKeyword.Top, LayoutUnit.Zero);
        var sectionsEnd = AddSections(columns, measurement, gridStart, spacing);
        var gridSize = sectionsEnd + _borderPadding.BlockEnd - gridStart;
        var inflation = (minimumGridSize - gridSize).ClampNegativeToZero();
        gridSize += inflation;
        var blockSize = AddCaptions(captions, CssValueKeyword.Bottom, gridStart + gridSize).ClampNegativeToZero();
        var intrinsicSize = blockSize - inflation;
        _builder.IntrinsicBlockSize = intrinsicSize;
        if (_space.IsFixedBlockSize)
        {
            blockSize = _space.EncompassesIntrinsicSize
                ? LayoutUnit.Max(_space.AvailableSize.Block, intrinsicSize)
                : _space.AvailableSize.Block;
        }

        var inlineSize = _builder.Size.Inline;
        _builder.Size = new LogicalSize(inlineSize, blockSize);
        var gridRect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, gridStart), new LogicalSize(inlineSize, gridSize));
        var borders = _table.Borders;
        _builder.Table = new TableParts(
            gridRect,
            columns,
            CreateColumnBoxes(columns),
            gridSize - (spacing.Block * 2) - _borderPadding.BlockSum,
            spacing,
            borders.IsCollapsed ? borders : null);
        _builder.TableColumnCount = columns.Length;
        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    private LayoutUnit AddCaptions(List<CaptionResult> captions, CssValueKeyword side, LayoutUnit blockOffset)
    {
        foreach (var caption in captions)
        {
            if (caption.Caption.Style.List.CaptionSide != side)
            {
                continue;
            }

            blockOffset += caption.Margins.BlockStart;
            _builder.AddResult(caption.Result, new LogicalOffset(caption.Margins.InlineStart, blockOffset));
            blockOffset += caption.Result.Fragment.GetSize(_direction).Block + caption.Margins.BlockEnd;
        }

        return blockOffset;
    }

    // Returns the end of the last section, together with the distance to the border of the table.
    private LayoutUnit AddSections(
        ImmutableArray<TableColumnLocation> columns,
        TableMeasurement measurement,
        LayoutUnit gridStart,
        LogicalSize spacing)
    {
        var plan = CreatePlan(columns, measurement, spacing);
        var inlineSize = (_builder.Size.Inline - _borderPadding.InlineSum - (spacing.Inline * 2)).ClampNegativeToZero();
        var blockOffset = gridStart + _borderPadding.BlockStart;
        var sections = _table.Grid.Sections;
        for (var i = 0; i < sections.Count; i++)
        {
            // A section without rows does not have a distance to its neighbors.
            var hasRows = measurement.Sections[i].RowCount > 0;
            var builder = new ConstraintSpaceBuilder(_direction, true)
            {
                AvailableSize = new LogicalSize(inlineSize, hasRows ? LayoutUnit.Indefinite : measurement.Sections[i].BlockSize),
                PercentageSize = new LogicalSize(inlineSize, LayoutUnit.Indefinite),
                IsFixedInlineSize = true,
                IsFixedBlockSize = !hasRows,
            };
            var space = builder.Build();
            space.IsMeasuring = _space.IsMeasuring;
            space.TableOfSection = plan;
            space.TableIndex = i;
            var result = sections[i].Layout(space);
            var box = result.Box;
            var offset = box.HasContent
                ? blockOffset + spacing.Block
                : blockOffset;
            if (box.FirstBaseline is { } first)
            {
                _builder.FirstBaseline ??= offset + first;
            }

            if (box.LastBaseline is { } last)
            {
                _builder.LastBaseline = offset + last;
            }

            _builder.AddResult(result, new LogicalOffset(_borderPadding.InlineStart + spacing.Inline, offset));
            blockOffset = offset + box.GetSize(_direction).Block;
        }

        return sections.Count > 0
            ? blockOffset + spacing.Block
            : blockOffset;
    }

    private TableConstraints CreatePlan(ImmutableArray<TableColumnLocation> columns, TableMeasurement measurement, LogicalSize spacing)
    {
        var hasBlockSize = !_table.Style.LogicalHeight.HasAuto;
        var sections = ImmutableArray.CreateBuilder<TableSectionPlan>(measurement.Sections.Count);
        foreach (var section in measurement.Sections)
        {
            sections.Add(new TableSectionPlan(section.StartRow, section.RowCount));
        }

        var rows = ImmutableArray.CreateBuilder<TableRowPlan>(measurement.Rows.Count);
        var cells = ImmutableArray.CreateBuilder<TableCellPlan>(measurement.Cells.Count);
        for (var i = 0; i < measurement.Rows.Count; i++)
        {
            var row = measurement.Rows[i];
            rows.Add(new TableRowPlan(row.BlockSize, row.StartCell, row.CellCount, row.Baseline, row.IsCollapsed));
            for (var k = row.StartCell; k < row.StartCell + row.CellCount; k++)
            {
                var cell = measurement.Cells[k];
                var blockSize = GetCellBlockSize(cell, measurement.Rows, i, spacing.Block);
                var hasGrown = blockSize > cell.MinimumBlockSize;
                cells.Add(new TableCellPlan(
                    cell.Borders,
                    cell.RowSpan > 1 ? blockSize : LayoutUnit.Indefinite,
                    cell.Column,
                    !cell.IsConstrained && !(hasGrown && hasBlockSize),
                    cell.HasPercentageDescendant));
            }
        }

        return new TableConstraints(
            _direction,
            spacing,
            columns,
            sections.MoveToImmutable(),
            rows.MoveToImmutable(),
            cells.MoveToImmutable(),
            hasBlockSize,
            _table.HasCollapsedBorders);
    }

    private static LayoutUnit GetCellBlockSize(TableCellMeasurement cell, List<TableRowSize> rows, int row, LayoutUnit spacing)
    {
        var size = LayoutUnit.Zero;
        if (rows[row].IsCollapsed)
        {
            return size;
        }

        for (var i = 0; i < cell.RowSpan; i++)
        {
            if (rows[row + i].IsCollapsed)
            {
                continue;
            }

            size += rows[row + i].BlockSize;
            if (i > 0)
            {
                size += spacing;
            }
        }

        return size;
    }

    // The groups come before the columns in them, because their background is behind.
    private ImmutableArray<TableColumnBox> CreateColumnBoxes(ImmutableArray<TableColumnLocation> columns)
    {
        if (_table.Grid.Columns.Count == 0 || columns.IsEmpty)
        {
            return [];
        }

        var boxes = new List<TableColumnBox>();
        _table.Grid.VisitColumns(columns.Length, Add);
        boxes.Sort(static (left, right) => left.StartColumn == right.StartColumn
            ? right.Column.IsGroup.CompareTo(left.Column.IsGroup)
            : left.StartColumn.CompareTo(right.StartColumn));
        return [.. boxes];

        void Add(LayoutTableColumn column, int start, int span)
        {
            if (span == 0)
            {
                return;
            }

            var end = columns[start + span - 1];
            var size = end.Offset + end.Size - columns[start].Offset;
            boxes.Add(new TableColumnBox(column, start, span, columns[start].Offset - columns[0].Offset, size));
        }
    }

    private readonly struct CaptionResult
    {
        public LayoutBlock Caption { get; }

        public LayoutResult Result { get; }

        public BoxStrut Margins { get; }

        public CaptionResult(LayoutBlock caption, LayoutResult result, BoxStrut margins)
        {
            Caption = caption;
            Result = result;
            Margins = margins;
        }
    }
}
