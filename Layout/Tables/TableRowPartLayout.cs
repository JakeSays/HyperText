// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Tables;

// Lays out the part of a row that is on one page. Each cell continues on its own, and a break in
// one of them makes the row higher.
internal sealed class TableRowPartLayout
{
    private readonly LayoutTableRow _row;
    private readonly ConstraintSpace _space;
    private readonly TableConstraints _table;
    private readonly TableRowPlan _plan;
    private readonly BoxFragmentBuilder _builder;
    private readonly BreakBuilder _breaks;
    private readonly BlockBreakToken? _token;
    private readonly List<PlacedCell> _cells = [];
    private LayoutUnit _highestCell;
    private TableRowBaseline _baseline;
    private CssValueKeyword _breakBefore;
    private CssValueKeyword _breakAfter;
    private bool _hasBreakInside;

    private TableRowPartLayout(LayoutTableRow row, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        _row = row;
        _space = space;
        _table = space.TableOfRow!;
        _plan = _table.Rows[space.TableIndex];
        _token = input.Token;
        _builder = new BoxFragmentBuilder(row, space, geometry, input) { IsHidden = _plan.IsCollapsed };
        _breaks = _builder.Breaks!;
    }

    public static LayoutResult Layout(LayoutTableRow row, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return new TableRowPartLayout(row, space, geometry, input).Layout();
    }

    private LayoutResult Layout()
    {
        // The common baseline can be on another page than some of the cells, so only a row that
        // cannot break has one.
        LayoutUnit? baseline = null;
        if (_space.Fragmentainer is null)
        {
            baseline = _plan.Baseline;
            if (baseline is null)
            {
                PlaceCells(_plan.BlockSize, null);
                baseline = _baseline.GetBaseline(_plan.BlockSize);
            }
        }

        PlaceCells(_plan.BlockSize, baseline);
        var consumedSize = _token is { IsBreakInside: true, Data: LayoutUnit size }
            ? size
            : LayoutUnit.Zero;
        var blockSize = LayoutUnit.Max(_highestCell + consumedSize, _plan.BlockSize);
        if (_space.Fragmentainer is not null && blockSize != _plan.BlockSize)
        {
            PlaceCells(blockSize, null);
        }

        foreach (var cell in _cells)
        {
            _builder.AddResult(cell.Result, new LogicalOffset(cell.InlineOffset, LayoutUnit.Zero));
        }

        // A break in one cell does not hold up those after it.
        _breaks.HasSeenAllChildren = true;
        _breaks.IsKnownToFit = !_hasBreakInside;
        if (_space.Fragmentainer is not null)
        {
            _breaks.ReplaceBreakValues(_breakBefore, _breakAfter);
        }

        _builder.IntrinsicBlockSize = _highestCell;
        _builder.Size = new LogicalSize(_builder.Size.Inline, blockSize);
        BoxBreaks.Finish(_builder);
        _breaks.Data = consumedSize + _builder.Size.Block;
        var finalBaseline = _baseline.GetBaseline(_builder.Size.Block);
        _builder.FirstBaseline = finalBaseline;
        _builder.LastBaseline = finalBaseline;
        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    private void PlaceCells(LayoutUnit rowSize, LayoutUnit? baseline)
    {
        _cells.Clear();
        _highestCell = LayoutUnit.Zero;
        _baseline = default;
        _breakBefore = CssValueKeyword.Auto;
        _breakAfter = CssValueKeyword.Auto;
        _hasBreakInside = false;
        var index = -1;
        var children = new ChildIterator(_row, _token);
        while (children.MoveNext())
        {
            if (children.Current is not LayoutTableCell cell)
            {
                continue;
            }

            index = children.Token is null
                ? index + 1
                : _row.Children.IndexOf(cell);
            PlaceCell(cell, children.Token, _table.Cells[_plan.StartCell + index], rowSize, baseline);
        }
    }

    private void PlaceCell(LayoutTableCell cell, BlockBreakToken? token, TableCellPlan plan, LayoutUnit rowSize, LayoutUnit? baseline)
    {
        var spansRows = !plan.SpanBlockSize.IsIndefinite;
        var space = TableCellSpaces.Create(
            cell,
            ((LayoutTable)_row.Parent!.Parent!).Style,
            plan.Borders,
            _table.Columns,
            plan.StartColumn,
            GetCellSize(plan, token, rowSize),
            _builder.Size.Inline,
            baseline,
            plan.IsInitialBlockSizeIndefinite,
            _table.HasBlockSize,
            false);
        space.IsMeasuring = _space.IsMeasuring;
        var canGrow = CanGrow(cell, plan);
        space.EncompassesIntrinsicSize = canGrow;
        space.SharesAnnotationSpace = _space.SharesAnnotationSpace;
        space.Fragmentainer = ChildBreaks.CreateSpace(_builder, cell, LayoutUnit.Zero);
        var result = cell.Layout(space, new BreakInput(token));
        _cells.Add(new PlacedCell(result, _table.Columns[plan.StartColumn].Offset - _table.BorderSpacing.Inline));
        var style = cell.Style.Column;
        _breakBefore = BreakValues.Join(_breakBefore, BreakValues.Join(style.BreakBefore, result.Breaks?.BreakBefore ?? CssValueKeyword.Auto));
        _breakAfter = BreakValues.Join(_breakAfter, BreakValues.Join(style.BreakAfter, result.Breaks?.BreakAfter ?? CssValueKeyword.Auto));
        _baseline.Add(result.Box, _table.Direction, spansRows, plan.HasPercentageDescendant);
        if (canGrow)
        {
            _highestCell = LayoutUnit.Max(_highestCell, result.Box.GetSize(_table.Direction).Block);
        }

        _hasBreakInside |= !spansRows && result.FindBlockToken() is { IsAtBlockEnd: false };
    }

    private LayoutUnit GetCellSize(TableCellPlan plan, BlockBreakToken? token, LayoutUnit rowSize)
    {
        if (!plan.SpanBlockSize.IsIndefinite)
        {
            return plan.SpanBlockSize;
        }

        // Another cell can hang over the end of the previous page, so the row is further than this
        // cell.
        return token is { IsBreakInside: true } && _token is { IsBreakInside: true }
            ? rowSize - (_token.ConsumedBlockSize - token.ConsumedBlockSize)
            : rowSize;
    }

    // Whether more height because of a break also makes the row higher. With percentages in the
    // cell, this would not have an end.
    private bool CanGrow(LayoutTableCell cell, TableCellPlan plan)
    {
        var isInOneRow = plan.SpanBlockSize.IsIndefinite || plan.SpanBlockSize == _plan.BlockSize;
        return _space.Fragmentainer is not null && !cell.IsMonolithic && !plan.HasPercentageDescendant && isInOneRow;
    }

    private readonly struct PlacedCell
    {
        public LayoutResult Result { get; }

        public LayoutUnit InlineOffset { get; }

        public PlacedCell(LayoutResult result, LayoutUnit inlineOffset)
        {
            Result = result;
            InlineOffset = inlineOffset;
        }
    }
}
