// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// A child of a grid during the layout. The items of a subgrid can also belong to the layout of the
// grid around it.
internal sealed class GridItem
{
    private readonly ItemAxis _columns;
    private readonly ItemAxis _rows;

    public LayoutBox Box { get; }

    // The style of the grid that contains the item
    public ComputedStyle Parent { get; }

    // Whether the lines of the item run along the columns of the grid.
    public bool IsParallel { get; }

    // Whether this is an item of a subgrid in the list of the grid around it.
    public bool IsInSubgrid { get; }

    // Whether the width of the item depends on the height of its rows.
    public bool DependsOnBlockSize { get; set; }

    public bool IsSubgrid => _columns.IsSubgridded || _rows.IsSubgridded;

    public GridArea Area
    {
        get => new(_columns.Span, _rows.Span);
        set
        {
            _columns.Span = value.Columns;
            _rows.Span = value.Rows;
        }
    }

    // The grid whose tracks this is about can be another one than the parent of the item.
    public GridItem(
        LayoutBox box,
        ComputedStyle parent,
        ComputedStyle grid,
        bool sizesColumns = false,
        bool sizesRows = false,
        bool isInSubgrid = false)
    {
        Box = box;
        Parent = parent;
        IsInSubgrid = isInSubgrid;
        IsParallel = grid.Direction.IsParallelTo(box.Style.Direction);
        var hasSubgridColumns = false;
        var hasSubgridRows = false;

        // What is separate from everything outside cannot be a subgrid.
        if (box.Kind is LayoutBoxKind.Grid && !box.IsIsolated && !ContainmentRules.IsSizeContainer(box.Style))
        {
            hasSubgridColumns = IsSubgridList(box.Style.Flex.GridTemplateColumns);
            hasSubgridRows = IsSubgridList(box.Style.Flex.GridTemplateRows);
        }

        // The columns of an item with vertical lines are in the rows of the grid.
        var isColumnSubgrid = IsParallel
            ? hasSubgridColumns
            : hasSubgridRows;
        var isRowSubgrid = IsParallel
            ? hasSubgridRows
            : hasSubgridColumns;
        _columns = new ItemAxis(box, GridAxis.Columns, parent, grid, isColumnSubgrid, sizesColumns);
        _rows = new ItemAxis(box, GridAxis.Rows, parent, grid, isRowSubgrid, sizesRows);
    }

    public ItemAxis GetAxis(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? _columns
            : _rows;
    }

    // The axis of this subgrid that runs along an axis of the grid, and the reverse
    public GridAxis GetSubgridAxis(GridAxis axis)
    {
        return IsParallel
            ? axis
            : axis.Opposite;
    }

    // Whether the ranges and sets of the item matter in this direction.
    public bool NeedsSets(GridAxis axis)
    {
        var itemAxis = GetAxis(axis);
        return !IsInSubgrid || itemAxis.IsConsideredForSizing || itemAxis.ConsidersSubgridItems;
    }

    // Moves an item of this subgrid to the lines of the grid around it.
    public GridArea ConvertSubgridArea(GridArea area)
    {
        var result = IsParallel
            ? area
            : area.Transpose();
        result = result.ReplaceSpan(GridAxis.Columns, Convert(result.Columns, _columns));
        return result.ReplaceSpan(GridAxis.Rows, Convert(result.Rows, _rows));

        static GridSpan Convert(GridSpan span, ItemAxis axis)
        {
            if (!axis.ConsidersSubgridItems)
            {
                return span;
            }

            var ownSpan = axis.IsReversed
                ? span.Reverse(axis.Span.Size)
                : span;
            return ownSpan.Move(axis.Span.Start);
        }
    }

    // The tracks that the subgrid uses, in its own direction. The span is automatic for tracks of
    // its own.
    public GridArea GetSubgridArea()
    {
        var columns = _columns.IsSubgridded
            ? _columns.Span
            : GridSpan.SingleAutomatic;
        var rows = _rows.IsSubgridded
            ? _rows.Span
            : GridSpan.SingleAutomatic;
        var area = new GridArea(columns, rows);
        return IsParallel
            ? area
            : area.Transpose();
    }

    // The size of the tracks. It is indefinite if one of them is not known.
    public LayoutUnit GetAvailableSize(GridTracks tracks)
    {
        var size = tracks.GetSize(GetAxis(tracks.Axis).Sets);

        // Chromium treats a size at the limit as an error.
        return size == LayoutUnit.Maximum
            ? LayoutUnit.Zero
            : size;
    }

    private static bool IsSubgridList(CssValue value)
    {
        return value is CssListValue { Values: [CssKeywordValue { Keyword: CssValueKeyword.Subgrid }, ..] };
    }
}
