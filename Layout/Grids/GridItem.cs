// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Style;

namespace Std.Html.Layout.Grids;

// A child of a grid during the layout. The items of a subgrid can also belong to the layout of the grid around it.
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
        if (box.Kind is LayoutBoxKind.Grid && !IsIndependent(box.Style))
        {
            hasSubgridColumns = IsSubgridList(box.Style.Flex.GridTemplateColumns);
            hasSubgridRows = IsSubgridList(box.Style.Flex.GridTemplateRows);
        }

        _columns = new ItemAxis(box, GridAxis.Columns, parent, grid, IsParallel ? hasSubgridColumns : hasSubgridRows, sizesColumns);
        _rows = new ItemAxis(box, GridAxis.Rows, parent, grid, IsParallel ? hasSubgridRows : hasSubgridColumns, sizesRows);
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

    // The tracks that the subgrid uses, in its own direction. The span is automatic for tracks of its own.
    public GridArea GetSubgridArea()
    {
        var area = new GridArea(
            _columns.IsSubgridded
                ? _columns.Span
                : GridSpan.SingleAutomatic,
            _rows.IsSubgridded
                ? _rows.Span
                : GridSpan.SingleAutomatic);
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

    // Whether the style separates the content of the box from everything outside. Such a box cannot be a subgrid.
    private static bool IsIndependent(ComputedStyle style)
    {
        return HasWord(style.Rare.Contain, CssValueKeyword.Layout)
            || HasWord(style.Rare.Contain, CssValueKeyword.Paint)
            || HasWord(style.Rare.Contain, CssValueKeyword.Strict)
            || HasWord(style.Rare.Contain, CssValueKeyword.Content)
            || HasWord(style.Rare.ContainerType, CssValueKeyword.Size)
            || HasWord(style.Rare.ContainerType, CssValueKeyword.InlineSize);
    }

    private static bool HasWord(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue word && word.Keyword == keyword;
        }

        foreach (var item in list.Values)
        {
            if (HasWord(item, keyword))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSubgridList(CssValue value)
    {
        return value is CssListValue { Values: [CssKeywordValue { Keyword: CssValueKeyword.Subgrid }, ..] };
    }
}
