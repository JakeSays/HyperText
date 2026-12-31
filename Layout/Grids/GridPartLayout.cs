// Copyright 2021 The Chromium Authors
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
using HyperText.Layout.Styles;

namespace HyperText.Layout.Grids;

// Lays out the part of a grid that is on one page. The page ends between two rows, or inside of the
// items of a row. In the latter case, the row can become higher.
internal sealed class GridPartLayout
{
    // Stands for a set of rows after the last one.
    private const int NoSet = int.MaxValue;

    private readonly GridLayoutAlgorithm _algorithm;
    private readonly LayoutBlock _box;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BreakBuilder _breaks;
    private readonly GridContinuation _previous;
    private readonly GridPageState _state;
    private readonly bool _isResuming;

    // The height of the content on all pages before this one, and that of the grid itself
    private readonly LayoutUnit _flowOffset;
    private readonly LayoutUnit _previousSize;

    // The edge at the start of the page that "box-decoration-break: clone" adds
    private readonly LayoutUnit _clonedStartEdge;
    private readonly List<PlacedItem> _items = [];

    // The height of the page for the content. An item that hangs over its end makes it higher. The
    // size is indefinite as long as the height of the columns around the grid is not known, and if
    // the grid is not on a page at all.
    private LayoutUnit _spaceLeft = LayoutUnit.Indefinite;
    private GridBaselines _baselines;

    // The row that has to be higher because of a break, and the last one that already is
    private int _growingSet;
    private int _grownSet = -1;
    private LayoutUnit _growth;

    // The row before which the page ends
    private int _breakSet;
    private LayoutUnit _highestEnd;

    private BoxStrut Edges => _builder.ContentEdges;

    private bool IsPaged => _space.Fragmentainer is not null;

    private bool HasLimit => !_spaceLeft.IsIndefinite;

    private GridTracks Rows => _state.Subtree.Tracks.GetTracks(GridAxis.Rows);

    public GridPartLayout(GridLayoutAlgorithm algorithm, BoxFragmentBuilder builder, GridContinuation previous)
    {
        _algorithm = algorithm;
        _builder = builder;
        _breaks = builder.Breaks!;
        _box = (LayoutBlock)builder.Box!;
        _space = builder.Space;
        _previous = previous;
        _state = previous.CopyState();
        _flowOffset = _state.FlowOffset;
        _baselines = new GridBaselines(_box.Style, _space.Direction);
        if (_breaks.PreviousToken is { IsBreakInside: true } token)
        {
            _isResuming = true;
            _previousSize = token.ConsumedBlockSize;
            if (_box.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone && !token.IsAtBlockEnd)
            {
                _clonedStartEdge = builder.BorderPadding.BlockStart;
                _state.IntrinsicBlockSize += builder.BorderPadding.BlockSum;
            }
        }

        if (_space.Fragmentainer is { HasKnownSize: true })
        {
            _spaceLeft = BoxBreaks.GetSpaceLeft(builder, true) - _clonedStartEdge;
        }
    }

    public LayoutResult Layout()
    {
        PlaceItems();
        while (GrowRow())
        {
            PlaceItems();
        }

        if (MoveRowToNextPage())
        {
            PlaceItems();
        }
        else if (HasLimit)
        {
            _spaceLeft = LayoutUnit.Max(_spaceLeft, _highestEnd - _clonedStartEdge);
        }

        PlaceGaps();
        foreach (var item in _items)
        {
            _builder.AddResult(item.Result, item.Offset, item.AreaSize);
        }

        if (_box.Traits is not { HidesBaseline: true })
        {
            _builder.FirstBaseline = _baselines.First;
            _builder.LastBaseline = _baselines.Last;
        }

        if (HasLimit)
        {
            _state.FlowOffset += _spaceLeft;
        }

        SetSize();
        if (BoxBreaks.Finish(_builder) is not BreakStatus.Continue)
        {
            return _builder.Abort(LayoutStatus.DisablesFragmentation);
        }

        AddAbsoluteBoxes();
        if (IsPaged)
        {
            _breaks.ReplaceBreakValues(_previous.BreakValues[0], _previous.BreakValues[^1]);
            _breaks.Data = _previous.Continue(_state);
        }

        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    private void SetSize()
    {
        var intrinsicSize = _state.IntrinsicBlockSize;
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _builder.TotalBorderPadding, intrinsicSize, _builder.InitialSize.Inline);
        if (_state.Subtree.Placement.Lines.FindSubgridSize(GridAxis.Rows) is not null)
        {
            // The rows are those of the grid around this one, so they define the height.
            blockSize = intrinsicSize;
        }

        _builder.MayHaveDescendantAboveStart = false;
        _builder.HasPercentageDescendant = false;
        _builder.HasStretchedDescendant = false;
        _builder.IntrinsicBlockSize = _space.Fragmentainer is { HasKnownSize: true }
            ? _state.FlowOffset - _flowOffset + Edges.BlockEnd
            : intrinsicSize;
        _builder.Size = new LogicalSize(_builder.InitialSize.Inline, blockSize);
    }

    // Lays out all items of this page. If a row becomes higher or moves to the next page, this has
    // to run again.
    private void PlaceItems()
    {
        _items.Clear();
        _baselines = new GridBaselines(_box.Style, _space.Direction);
        _growingSet = NoSet;
        _growth = LayoutUnit.Zero;
        _breakSet = NoSet;
        _highestEnd = LayoutUnit.Zero;
        _breaks.HasMoreChildren = false;
        var tokens = _breaks.PreviousToken is { IsBreakInside: true, ChildTokens: var childTokens }
            ? childTokens
            : [];
        var tokenIndex = 0;
        var subgridIndex = 0;
        for (var i = 0; i < _previous.Items.Count; i++)
        {
            var item = _previous.Items[i];
            BlockBreakToken? token = null;
            if (tokenIndex < tokens.Length && tokens[tokenIndex] is BlockBreakToken next && next.Box == item.Box)
            {
                token = next;
                tokenIndex++;
            }

            GridSubtree? subgrid = null;
            if (item.IsSubgrid)
            {
                subgrid = _state.Subtree.Subgrids[subgridIndex];
                subgridIndex++;
            }

            PlaceItem(i, token, subgrid);
        }
    }

    private void PlaceItem(int index, BlockBreakToken? token, GridSubtree? subgrid)
    {
        var item = _previous.Items[index];
        var part = _previous.Parts[index];
        var isContinuing = token is { IsBreakInside: true };
        var offset = _state.Offsets[index];
        var missingSize = LayoutUnit.Zero;
        if (isContinuing)
        {
            // Another item can hang over the end of the previous page, so the row is further than
            // this item.
            missingSize = _flowOffset - offset.Block - token!.ConsumedBlockSize;
            offset.Block = Edges.BlockStart;
        }
        else
        {
            offset.Block += _clonedStartEdge - _flowOffset;
        }

        var space = _algorithm.CreateLayoutSpace(new ItemInGrid(item, _state.Subtree.Tracks, _space.Direction), subgrid, out var area, missingSize);
        var canGrow = IsPaged && CanGrow(item, part);
        if (IsPaged)
        {
            space.EncompassesIntrinsicSize = canGrow;
            space.Fragmentainer = ChildBreaks.CreateSpace(_builder, item.Box, offset.Block);
        }

        // The place of the row counts, even if the margin of the item is negative.
        var set = item.GetAxis(GridAxis.Rows).Sets.Start;
        area.Offset += new LogicalOffset(LayoutUnit.Zero, _state.RowAdjustments[set] + _state.GapAdjustment - _flowOffset);
        if (HasLimit && area.Offset.Block >= _spaceLeft)
        {
            if (_space.Fragmentainer is { IsBalanced: true, HasKnownSize: true })
            {
                // The item is in one of the next columns. This only finds out how high they had to
                // be for it.
                var nextResult = item.Box.Layout(space, new BreakInput(token));
                ChildBreaks.ReportShortage(nextResult, _builder, BoxBreaks.GetOffset(_builder, true) + offset.Block);
            }

            _breaks.HasMoreChildren = true;
            return;
        }

        if (area.Offset.Block < LayoutUnit.Zero && token is null && _isResuming)
        {
            // The item is complete on an earlier page.
            return;
        }

        var result = item.Box.Layout(space, new BreakInput(token));
        _items.Add(new PlacedItem(result, offset, part.AreaSize));
        _baselines.Add(item, result.Box, offset.Block);
        if (!IsPaged || BreaksBefore(item, result, set, area.Offset.Block, offset.Block))
        {
            return;
        }

        var blockSize = result.Box.GetSize(_space.Direction).Block;
        if (canGrow && HasLimit && _space.GridSubtree is null && set <= _growingSet && set > _grownSet && area.BlockEnd <= _spaceLeft)
        {
            if (_growingSet != set)
            {
                _growingSet = set;
                _growth = LayoutUnit.Zero;
            }

            // The size of an item that continues is not known yet. One part more than the page is
            // enough for another page.
            var growth = result.FindBlockToken() is null
                ? blockSize - area.BlockEnd
                : (_spaceLeft - area.BlockEnd).AddPart();
            _growth = LayoutUnit.Max(_growth, growth);
        }

        _highestEnd = LayoutUnit.Max(_highestEnd, offset.Block + blockSize);
    }

    // Whether the page ends before the row of the item. The first row of a page always stays.
    private bool BreaksBefore(GridItem item, LayoutResult result, int set, LayoutUnit rowOffset, LayoutUnit offset)
    {
        if (rowOffset <= LayoutUnit.Zero || set >= _breakSet)
        {
            return false;
        }

        var fragmentainer = _space.Fragmentainer!;
        var breakValue = _previous.BreakValues[set];
        if (BreakValues.IsForced(fragmentainer, breakValue))
        {
            _breaks.SetForcedBreak();
            _breakSet = set;
            return true;
        }

        _breaks.PreviousBreakAfter = breakValue;
        var capacity = BoxBreaks.GetCapacity(_builder, true);
        var pageOffset = BoxBreaks.GetOffset(_builder, true) + offset;
        var appeal = ChildBreaks.GetAppealBefore(item.Box, result, _builder, true);
        if (ChildBreaks.HasStarted(result) || ChildBreaks.MovePast(result, fragmentainer, _space.Direction, capacity, pageOffset, appeal))
        {
            return false;
        }

        _breakSet = set;
        ChildBreaks.ReportShortage(result, _builder, pageOffset);
        if (BreakValues.IsAvoided(fragmentainer, breakValue))
        {
            FindBetterBreak(set);
        }

        return true;
    }

    // Looks for an earlier row on the same page that does not have "break-before: avoid".
    private void FindBetterBreak(int set)
    {
        for (var i = set - 1; i >= 0 && GetRowOffset(i) > LayoutUnit.Zero; i--)
        {
            if (_previous.BreakValues[i] is CssValueKeyword.Auto)
            {
                _breakSet = int.Min(_breakSet, i);
                return;
            }
        }
    }

    // The distance of a set of rows from the start of the content on this page
    private LayoutUnit GetRowOffset(int set)
    {
        return Rows.GetSetOffset(set) + _state.RowAdjustments[set] + _state.GapAdjustment - _flowOffset;
    }

    // Only an item with an automatic height can make its row higher, and only if the style does not
    // define the height of the row either. With percentages in the item, this would not have an
    // end.
    private bool CanGrow(GridItem item, GridPartItem part)
    {
        if (part.HasPercentageDescendant || item.Box.IsMonolithic)
        {
            return false;
        }

        var style = item.Box.Style;
        var axis = item.GetAxis(GridAxis.Rows);
        var hasAutomaticSize = style.LogicalHeight.HasAuto || style.LogicalHeight.HasContent;
        if ((!hasAutomaticSize && style.Border.BoxDecorationBreak is not CssValueKeyword.Clone) || axis.Span.Size > 1)
        {
            return false;
        }

        var traits = Rows.Ranges[axis.FirstRange].Traits;
        if (traits.HasFlag(TrackTraits.FixedMaximum) && !traits.HasFlag(TrackTraits.Intrinsic))
        {
            return false;
        }

        var height = _box.Style.LogicalHeight;
        return !traits.HasFlag(TrackTraits.FixedMinimum) || height.HasAuto || height.HasContent;
    }

    // Makes a row higher whose items need more room. Returns false if there is none.
    private bool GrowRow()
    {
        if (_growth <= LayoutUnit.Zero)
        {
            return false;
        }

        _state.IntrinsicBlockSize += _growth;
        MoveItems(_growingSet + 1, _growth);
        _state.Subtree = _state.Subtree.MoveRows(_growingSet + 1, _growth);
        _grownSet = _growingSet;
        return true;
    }

    // Moves everything from the row with the break to the end of the page. Returns false if nothing
    // changes.
    private bool MoveRowToNextPage()
    {
        if (_breakSet == NoSet)
        {
            return false;
        }

        if (!HasLimit)
        {
            // The style demands this break, so the column ends here although its height is not
            // known yet.
            _spaceLeft = GetRowOffset(_breakSet);
            return true;
        }

        var distance = _spaceLeft - GetRowOffset(_breakSet);
        if (distance <= LayoutUnit.Zero)
        {
            // A higher row before it already did this.
            return false;
        }

        _state.IntrinsicBlockSize += distance;
        MoveItems(_breakSet, distance);
        for (var i = _breakSet; i < _state.RowAdjustments.Length; i++)
        {
            _state.RowAdjustments[i] += distance;
        }

        return true;
    }

    // Moves the items that start in this row, and those in all later rows.
    private void MoveItems(int firstSet, LayoutUnit distance, bool isSingleRow = false)
    {
        for (var i = 0; i < _state.Offsets.Length; i++)
        {
            var set = _previous.Items[i].GetAxis(GridAxis.Rows).Sets.Start;
            if (set == firstSet || (set > firstSet && !isSingleRow))
            {
                _state.Offsets[i].Block += distance;
            }
        }
    }

    // Finds the gaps between the rows on this page. What is left of a gap at the end of the page
    // does not continue on the next one.
    private void PlaceGaps()
    {
        if (_previous.Gaps is not { } gaps || !HasLimit)
        {
            return;
        }

        var firstGap = _state.NextRowGap;
        var halfSize = gaps.RowGaps.Size / 2;
        var centers = new List<LayoutUnit>();
        for (var i = firstGap; i < gaps.RowGaps.Count; i++)
        {
            var center = gaps.RowGaps.GetCenter(i) + _state.GapAdjustment + _state.RowAdjustments[gaps.RowGaps.GetSetBefore(i)] - _flowOffset;
            if (center - halfSize > _spaceLeft)
            {
                break;
            }

            centers.Add(center);
        }

        _state.NextRowGap = firstGap + centers.Count;
        if (centers.Count > 0 && SuppressLastGap(gaps.RowGaps.GetSetBefore(_state.NextRowGap - 1) + 1, centers[^1] + halfSize, gaps.IsCovered(_state.NextRowGap - 1)))
        {
            centers.RemoveAt(centers.Count - 1);
        }

        if (!_box.Style.HasGapRule)
        {
            return;
        }

        var start = LayoutUnit.Max(_clonedStartEdge, gaps.RowGaps.Start - _flowOffset + _clonedStartEdge);
        var end = _highestEnd > _spaceLeft
            ? _highestEnd
            : LayoutUnit.Min(_spaceLeft, _state.IntrinsicBlockSize - _flowOffset);
        _builder.Gaps = gaps.CreatePart(firstGap, centers, start, end);
    }

    // Whether the row after the gap is not on this page. Then the rest of the gap is missing.
    private bool SuppressLastGap(int nextSet, LayoutUnit gapEnd, bool isCovered)
    {
        if (GetRowOffset(nextSet) < _spaceLeft && gapEnd < _spaceLeft)
        {
            return false;
        }

        var rest = gapEnd - _spaceLeft;
        if (rest <= LayoutUnit.Zero)
        {
            return true;
        }

        if (isCovered)
        {
            // An item covers the gap and has to keep its height, so only the next row starts
            // earlier.
            _state.Subtree = _state.Subtree.MoveRows(nextSet, -rest, true);
        }
        else
        {
            _state.GapAdjustment -= rest;
            _state.IntrinsicBlockSize -= rest;
        }

        MoveItems(nextSet, -rest, isCovered);
        return true;
    }

    // Adds the absolute children whose place is on this page. Only the last page knows the final
    // heights of all rows.
    private void AddAbsoluteBoxes()
    {
        _builder.AbsoluteAreas = new AbsoluteAreas(_state.Subtree);
        if (_state.AbsoluteBoxes.Count == 0)
        {
            return;
        }

        var boxes = _state.AbsoluteBoxes.ToArray();
        var continues = _breaks.NeedsToken && IsPaged;
        var totalSize = BoxSizes.ComputeBlockSize(
            _space,
            _box,
            _builder.TotalBorderPadding,
            _state.IntrinsicBlockSize,
            _builder.InitialSize.Inline);
        _state.AbsoluteBoxes.Clear();
        foreach (var box in boxes)
        {
            var position = _algorithm.FindStaticPosition(box, _builder.AbsoluteAreas, totalSize)
                .Move(new LogicalOffset(LayoutUnit.Zero, -_previousSize));
            if (continues && position.Offset.Block > BoxBreaks.GetCapacity(_builder, true))
            {
                _state.AbsoluteBoxes.Add(box);
            }
            else
            {
                _builder.AddAbsoluteBox(box, position);
            }
        }
    }

    // An item on this page
    private readonly struct PlacedItem
    {
        public LayoutResult Result { get; }

        public LogicalOffset Offset { get; }

        public LogicalSize AreaSize { get; }

        public PlacedItem(LayoutResult result, LogicalOffset offset, LogicalSize areaSize)
        {
            Result = result;
            Offset = offset;
            AreaSize = areaSize;
        }
    }
}
