// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Grids;

// What the layout of a grid knows about an item in one direction: along the columns or along the
// rows
internal sealed class ItemAxis
{
    private readonly ItemEdge _alignment;
    private readonly bool _isOverflowSafe;

    // Whether something in this direction can change the size of the tracks. This is not the case
    // for tracks from another grid.
    private readonly bool _sizesTracks;

    // Replaces the baseline if the item is not a part of the alignment
    private ItemEdge? _fallbackAlignment;

    // Whether a subgrid uses the tracks of the grid around it.
    public bool IsSubgridded { get; }

    // Whether the lines of the item count from the other end, compared with the grid that lays it
    // out.
    public bool IsReversed { get; }

    // Whether the size of the item changes that of its tracks. The items of a subgrid do this
    // instead of the subgrid itself.
    public bool IsConsideredForSizing { get; }

    // Whether the items of this subgrid change the size of the tracks.
    public bool ConsidersSubgridItems => IsSubgridded && _sizesTracks;

    // How the size follows from the area if the style does not define one
    public AutoSizeBehavior AutoBehavior { get; }

    public CssWritingDirection BaselineDirection { get; }

    // Items whose baselines count from the end of the tracks are a group of their own.
    public bool IsInMajorBaselineGroup { get; }

    // The tracks of the item
    public GridSpan Span { get; set; }

    public SetSpan Sets { get; private set; }

    // The first and the last range of the tracks
    public int FirstRange { get; private set; }

    public int LastRange { get; private set; }

    // All traits of these tracks
    public TrackTraits Traits { get; private set; }

    public ItemEdge Alignment => _fallbackAlignment ?? _alignment;

    public bool IsOverflowSafe => _fallbackAlignment is not null || _isOverflowSafe;

    public bool IsBaselineAligned => IsBaseline(Alignment);

    // The same for the style, even if the item is not a part of the alignment
    public bool IsBaselineSpecified => IsBaseline(_alignment);

    public bool IsLastBaselineSpecified => _alignment is ItemEdge.LastBaseline;

    // The parent is the grid that contains the item. It can be a subgrid of the other grid, whose
    // direction counts for everything.
    public ItemAxis(LayoutBox box, GridAxis axis, ComputedStyle parent, ComputedStyle grid, bool isSubgridded, bool sizesTracks)
    {
        // Another position beside an anchor can exchange the alignments of an absolute box, but it
        // is not chosen yet.
        var style = box.OriginalStyle;
        var direction = grid.Direction;
        IsSubgridded = isSubgridded;
        _sizesTracks = sizesTracks;
        IsConsideredForSizing = sizesTracks && !isSubgridded;
        IsReversed = style.Direction
            .ToLogical(LogicalSides.InlineEnd | LogicalSides.BlockEnd, direction)
            .HasFlag(GetStartSide(axis));
        var isRow = axis is GridAxis.Rows;
        var baselineMode = Baselines.FindWritingMode(direction, style.Text.WritingMode, isRow);
        BaselineDirection = new CssWritingDirection(baselineMode, false);
        if (isSubgridded)
        {
            _alignment = ItemEdge.Start;
            _isOverflowSafe = true;
            AutoBehavior = AutoSizeBehavior.StretchImplicit;
        }
        else
        {
            var alignment = axis is GridAxis.Columns == direction.IsParallelTo(parent.Direction)
                ? style.ResolveJustifySelf(parent, CssValueKeyword.Normal)
                : style.ResolveAlignSelf(parent, CssValueKeyword.Normal);
            _isOverflowSafe = alignment.Overflow is CssValueKeyword.Safe;
            if (FindMarginAlignment(box, axis, grid) is { } edge)
            {
                // Automatic margins use up the free space, and never move the item out of its area.
                _alignment = edge;
                _isOverflowSafe = true;
                AutoBehavior = AutoSizeBehavior.FitContent;
            }
            else
            {
                _alignment = FindEdge(alignment, axis, style.Direction, direction);
                AutoBehavior = FindAutoBehavior(alignment, box);
            }
        }

        IsInMajorBaselineGroup = Baselines.IsInMajorGroup(direction, baselineMode, isRow) != (_alignment is ItemEdge.LastBaseline);
    }

    public bool HasTraits(TrackTraits traits)
    {
        return (Traits & traits) is not TrackTraits.None;
    }

    // Finds the ranges and sets that contain the tracks of the item.
    public void FindSets(GridTracks tracks)
    {
        FirstRange = tracks.FindRange(Span.Start);
        LastRange = tracks.FindRange(Span.End - 1);
        Sets = new SetSpan(tracks.Ranges[FirstRange].FirstSet, tracks.Ranges[LastRange].EndSet);
        Traits = TrackTraits.None;
        for (var i = FirstRange; i <= LastRange; i++)
        {
            Traits |= tracks.Ranges[i].Traits;
        }
    }

    // An item that lacks text is not a part of the alignment of baselines if its size depends on
    // that of the tracks, which would depend on the alignment.
    public void UpdateFallback(LayoutBox box, bool hasOwnBaseline, bool isParallel, GridAxis axis)
    {
        if (!IsBaselineSpecified)
        {
            return;
        }

        var canTakePart = hasOwnBaseline
            || !HasTraits(TrackTraits.Intrinsic | TrackTraits.Flexible)
            || !DependsOnTracks(box.Style, isParallel == axis is GridAxis.Rows);
        if (canTakePart)
        {
            _fallbackAlignment = null;
            return;
        }

        _fallbackAlignment = IsInMajorBaselineGroup
            ? ItemEdge.Start
            : ItemEdge.End;
    }

    private static bool IsBaseline(ItemEdge edge)
    {
        return edge is ItemEdge.FirstBaseline or ItemEdge.LastBaseline;
    }

    private static bool DependsOnTracks(ComputedStyle style, bool isBlockAxis)
    {
        return isBlockAxis
            ? style.LogicalHeight.HasPercentageOrStretch || style.LogicalMinHeight.HasPercentageOrStretch || style.LogicalMaxHeight.HasPercentageOrStretch
            : style.LogicalWidth.HasPercentageOrStretch || style.LogicalMinWidth.HasPercentageOrStretch || style.LogicalMaxWidth.HasPercentageOrStretch;
    }

    private static LogicalSides GetStartSide(GridAxis axis)
    {
        return axis is GridAxis.Columns
            ? LogicalSides.InlineStart
            : LogicalSides.BlockStart;
    }

    private static ItemEdge? FindMarginAlignment(LayoutBox box, GridAxis axis, ComputedStyle grid)
    {
        if (box.IsAbsolute)
        {
            return null;
        }

        var isColumn = axis is GridAxis.Columns;
        var startMargin = isColumn
            ? box.Style.GetMarginInlineStart(grid)
            : box.Style.GetMarginBlockStart(grid);
        var endMargin = isColumn
            ? box.Style.GetMarginInlineEnd(grid)
            : box.Style.GetMarginBlockEnd(grid);
        var isStartAuto = startMargin.IsAuto;
        var isEndAuto = endMargin.IsAuto;
        if (isStartAuto)
        {
            return isEndAuto
                ? ItemEdge.Center
                : ItemEdge.End;
        }

        return isEndAuto
            ? ItemEdge.Start
            : null;
    }

    private static ItemEdge FindEdge(BoxAlignment alignment, GridAxis axis, CssWritingDirection itemDirection, CssWritingDirection gridDirection)
    {
        switch (alignment.Position)
        {
            case CssValueKeyword.SelfStart:
                return FindOwnEdge(true);
            case CssValueKeyword.SelfEnd:
                return FindOwnEdge(false);
            case CssValueKeyword.Center:
                return ItemEdge.Center;
            case CssValueKeyword.End:
            case CssValueKeyword.FlowEnd:
                return ItemEdge.End;
            case CssValueKeyword.Start:
            case CssValueKeyword.FlowStart:
            case CssValueKeyword.Stretch:
            case CssValueKeyword.Normal:
                return ItemEdge.Start;
            case CssValueKeyword.Baseline:
                return ItemEdge.FirstBaseline;
            case CssValueKeyword.Last:
                return ItemEdge.LastBaseline;
            case CssValueKeyword.Left:
                return gridDirection.IsRightToLeft
                    ? ItemEdge.End
                    : ItemEdge.Start;
            case CssValueKeyword.Right:
                return gridDirection.IsRightToLeft
                    ? ItemEdge.Start
                    : ItemEdge.End;
            default:
                throw new ArgumentException($"The position '{alignment.Position}' is not defined.", nameof(alignment));
        }

        // The words "self-start" and "self-end" relate to the direction of the item itself.
        ItemEdge FindOwnEdge(bool isStart)
        {
            var sides = itemDirection.ToLogical(LogicalSides.InlineStart | LogicalSides.BlockStart, gridDirection);
            return sides.HasFlag(GetStartSide(axis)) == isStart
                ? ItemEdge.Start
                : ItemEdge.End;
        }
    }

    private static AutoSizeBehavior FindAutoBehavior(BoxAlignment alignment, LayoutBox box)
    {
        return alignment.Position switch
        {
            CssValueKeyword.Stretch => AutoSizeBehavior.StretchExplicit,
            CssValueKeyword.Normal when box.Kind is not LayoutBoxKind.Replaced => AutoSizeBehavior.StretchImplicit,
            _ => AutoSizeBehavior.FitContent,
        };
    }
}
