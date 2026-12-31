// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Dom.MathMl;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Tables;

// Lays out a table: finds the width of the columns, measures all cells, distributes the height, and
// then lays out the sections with these sizes.
internal sealed class TableLayoutAlgorithm
{
    private readonly LayoutTable _table;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;

    // The border and the padding together with the room for scroll bars. As in Chrome, the columns
    // do not leave this room free, but it moves them.
    private readonly BoxStrut _edges;
    private readonly LogicalSize _spacing;
    private readonly CssWritingDirection _direction;

    // Whether the table can continue on another page, or started on an earlier one.
    private readonly bool _isInvolved;

    public TableLayoutAlgorithm(LayoutTable table, ConstraintSpace space, BoxGeometry geometry, BreakInput input = default)
    {
        _table = table;
        _space = space;
        _isInvolved = BoxBreaks.IsInvolved(space, input.Token);
        _builder = new BoxFragmentBuilder(table, space, geometry, input);
        _borderPadding = geometry.BorderPadding;
        _edges = geometry.Edges;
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

    // Only the end of the layout shows whether the table ends on this page. If this makes a
    // difference, the layout runs again.
    public static LayoutResult Layout(LayoutTable table, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        var result = new TableLayoutAlgorithm(table, space, geometry, input).Layout(input, false, out var needsLayoutAsLast);
        return needsLayoutAsLast
            ? new TableLayoutAlgorithm(table, space, geometry, input).Layout(input, true, out _)
            : result;
    }

    private LayoutResult Layout(BreakInput input, bool isKnownToEnd, out bool needsLayoutAsLast)
    {
        needsLayoutAsLast = false;
        var widths = new TableWidths(_table, _space, _borderPadding);
        var columns = widths.CreateLocations(false);
        var gridInlineSize = widths.IsGridEmpty
            ? widths.EmptySize
            : widths.GetTableSize(columns);
        var captions = LayoutCaptions(out var captionsSize);
        var previous = input.Token?.Data as TableContinuation;
        var contentInlineSize = gridInlineSize - _borderPadding.InlineSum;
        var measurement = previous?.Measurement ?? new TableMeasurement(_table, columns, contentInlineSize);
        var minimumGridSize = DistributeBlockSize(measurement, contentInlineSize, captionsSize, previous is not null);

        // Hidden columns count for the measurement, but do not have a width in the result.
        if (widths.HasCollapsedColumns)
        {
            columns = widths.CreateLocations(true);
        }

        var spacing = widths.IsGridEmpty
            ? default
            : _spacing;
        if (!_isInvolved)
        {
            return CreateFragment(columns, measurement, captions, minimumGridSize, spacing);
        }

        var plan = previous is not null && previous.Plan.Columns.AsSpan().SequenceEqual(columns.AsSpan())
            ? previous.Plan
            : CreatePlan(columns, measurement, spacing);
        var part = new TablePartLayout(_table, _builder, input.EarlyBreak, measurement, plan, minimumGridSize, isKnownToEnd);
        var result = part.Layout();
        needsLayoutAsLast = part.NeedsLayoutAsLast;
        return result;
    }

    private List<CaptionResult> LayoutCaptions(out LayoutUnit blockSize)
    {
        blockSize = LayoutUnit.Zero;
        var captions = new List<CaptionResult>();
        var inlineSize = _builder.Size.Inline;
        foreach (var caption in _table.Grid.Captions)
        {
            // On a page, this is just about the height that is left for the rows.
            var space = TableSpaces.CreateForCaption(_table, caption, inlineSize, _space.IsMeasuring || _isInvolved);
            space.SharesAnnotationSpace = _space.SharesAnnotationSpace;
            var result = caption.Layout(space);
            var size = result.Fragment.GetSize(_direction);
            var margins = BoxEdges.ComputeMargins(caption.Style, inlineSize, _direction);
            margins = BoxEdges.ResolveAutoMargins(margins, caption.Style, _table.Style, inlineSize, size.Inline);
            captions.Add(new CaptionResult(caption, result, margins));
            blockSize += size.Block + margins.BlockSum;
        }

        return captions;
    }

    // Applies the height that the style defines, unless this happened on an earlier page. Returns
    // the smallest height of the table, in which the captions do not count.
    private LayoutUnit DistributeBlockSize(TableMeasurement measurement, LayoutUnit inlineSize, LayoutUnit captionsSize, bool isDistributed)
    {
        var styledSize = ComputeStyledBlockSize(inlineSize, captionsSize);
        var minimumSize = LayoutUnit.Zero;
        var isEmptyInOldDocument = _table.Tree.IsQuirksMode && _table.Grid.Sections.Count == 0;
        if (!styledSize.IsIndefinite && !isEmptyInOldDocument)
        {
            minimumSize = styledSize;
            var size = (styledSize - _borderPadding.BlockSum).ClampNegativeToZero();
            if (size > measurement.MinimumBlockSize && !isDistributed)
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
        var gridSize = sectionsEnd + _edges.BlockEnd - gridStart;
        var inflation = (minimumGridSize - gridSize).ClampNegativeToZero();
        gridSize += inflation;
        var blockSize = AddCaptions(captions, CssValueKeyword.Bottom, gridStart + gridSize).ClampNegativeToZero();
        var intrinsicSize = blockSize - inflation;
        if (_table is { Source: MathMlElement { Name.LocalName: "mtable" }, PseudoElement: null })
        {
            // The middle of a matrix is at the height of the lines of fractions.
            var baseline = (blockSize / 2) + new FormulaMetrics(_table.Style, _table.Tree.Fonts).AxisHeight;
            _builder.FirstBaseline = baseline;
            _builder.LastBaseline = baseline;
        }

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
        _builder.Table = new TableParts(_table, gridRect, columns);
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
        var blockOffset = gridStart + _edges.BlockStart;
        var sections = _table.Grid.Sections;
        for (var i = 0; i < sections.Count; i++)
        {
            var space = TableSpaces.CreateForSection(_builder, plan, i, measurement.Sections[i].BlockSize);
            var result = sections[i].Layout(space);
            var box = result.Box;

            // A section that lacks rows does not have a distance to its neighbors.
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

            _builder.AddResult(result, new LogicalOffset(_edges.InlineStart + spacing.Inline, offset));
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
                var spannedSize = cell.RowSpan > 1
                    ? blockSize
                    : LayoutUnit.Indefinite;
                cells.Add(new TableCellPlan(
                    cell.Borders,
                    spannedSize,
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
