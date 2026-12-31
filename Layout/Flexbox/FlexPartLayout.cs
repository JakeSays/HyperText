// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Flexbox;

// Lays out the part of a flexbox that is on one page. In a row, all items break on their own, and
// the row becomes as high as the highest of them. In a column, the items after a break move down.
internal sealed class FlexPartLayout
{
    private readonly FlexLayoutAlgorithm _algorithm;
    private readonly LayoutBlock _box;
    private readonly FlexStyle _flex;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BreakBuilder _breaks;
    private readonly FlexContinuation _previous;
    private readonly List<FlexPartLine> _lines;
    private readonly FlexItemIterator _items;

    // How much a layout before this one found out that some lines are too low, or null in the first
    // layout
    private readonly Dictionary<int, LayoutUnit>? _growth;
    private readonly bool[] _hasBreakInside;

    // The state of each column if there are several, or null
    private readonly ColumnState[]? _columns;
    private readonly EarlyBreak?[] _columnBreaks;
    private readonly bool _isResuming;
    private readonly bool _brokeBeforeRow;

    // The height of the flexbox on all pages before this one
    private readonly LayoutUnit _previousSize;

    // The same minus the edges that "box-decoration-break: clone" adds, for the places of the items
    private readonly LayoutUnit _flowOffset;

    // The edge at the start of the page that "box-decoration-break: clone" adds
    private readonly LayoutUnit _clonedStartEdge;
    private readonly LayoutUnit _spaceLeft;

    // The gaps for the rules between the items, or null if the style lacks such rules
    private readonly List<FlexGapLine>? _gapLines;
    private EarlyBreak? _earlyBreak;
    private EarlyBreak? _firstColumnBreak;
    private FlexRowBreak _rowBreak;
    private LayoutUnit _intrinsicSize;

    // The last line whose first item had its turn
    private int _lastLine = -1;
    private bool _hasFinishedLine;
    private LayoutStatus _status = LayoutStatus.Success;

    // How much higher the lines on this page have to be than they are. If there are any, the layout
    // has to run again.
    public Dictionary<int, LayoutUnit> NewGrowth { get; } = [];

    private BoxStrut Edges => _builder.ContentEdges;

    public FlexPartLayout(
        FlexLayoutAlgorithm algorithm,
        BoxFragmentBuilder builder,
        FlexContinuation previous,
        EarlyBreak? earlyBreak,
        Dictionary<int, LayoutUnit>? growth)
    {
        _algorithm = algorithm;
        _builder = builder;
        _breaks = builder.Breaks!;
        _box = (LayoutBlock)builder.Box!;
        _flex = algorithm.Flex;
        _space = builder.Space;
        _previous = previous;
        _growth = growth;
        _earlyBreak = earlyBreak;
        _lines = previous.CopyLines();
        _hasBreakInside = new bool[_lines.Count];
        _columnBreaks = new EarlyBreak?[_lines.Count];
        _columns = _flex.IsColumn && _lines.Count > 1
            ? new ColumnState[_lines.Count]
            : null;
        _gapLines = _box.Style.HasGapRule
            ? CreateGapLines()
            : null;
        _rowBreak = previous.RowBreak;
        _brokeBeforeRow = _rowBreak is not FlexRowBreak.None;
        var token = _breaks.PreviousToken is { IsBreakInside: true }
            ? _breaks.PreviousToken
            : null;
        _items = new FlexItemIterator(_lines, token, _flex.IsColumn);
        _spaceLeft = BoxBreaks.GetSpaceLeft(builder, true);
        if (token is not { IsBreakInside: true })
        {
            return;
        }

        _isResuming = true;
        _previousSize = token.ConsumedBlockSize;
        _flowOffset = _previousSize;
        if (_box.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone)
        {
            var pageCount = token.SequenceNumber + 1;
            _flowOffset -= (Edges.BlockSum * pageCount) - Edges.BlockStart;
            _clonedStartEdge = token.IsAtBlockEnd
                ? LayoutUnit.Zero
                : builder.BorderPadding.BlockStart;
        }
    }

    // The result is null if the layout has to run again with higher lines.
    public LayoutResult? Layout()
    {
        _intrinsicSize = Edges.BlockStart;
        if (_lines.Count == 0 && _box.HasLineIfEmpty)
        {
            _intrinsicSize = (_previous.IntrinsicBlockSize - Edges.BlockEnd - _previousSize).ClampNegativeToZero();
        }

        PlaceItems();
        if (_firstColumnBreak is not null)
        {
            _breaks.EarlyBreak = new EarlyBreak(_firstColumnBreak, [.. _columnBreaks]);
            _status = LayoutStatus.NeedsEarlierBreak;
        }

        if (_status is not LayoutStatus.Success)
        {
            return _builder.Abort(_status);
        }

        if (NewGrowth.Count > 0 && (_flex.HasSeveralLines || !_algorithm.IsCrossSizeDefinite))
        {
            return null;
        }

        if (!_breaks.HasInflowBreakInside && !_items.MoveNext(_brokeBeforeRow))
        {
            _breaks.HasSeenAllChildren = true;
        }

        var totalSize = LayoutUnit.Max(_previous.IntrinsicBlockSize, _intrinsicSize + _previousSize);
        _intrinsicSize = BoxSizes.AdjustIntrinsicBlockSize(_space, _box, Edges, _intrinsicSize + Edges.BlockEnd, null, _isResuming);
        _builder.IntrinsicBlockSize = _intrinsicSize;
        _builder.Size = new LogicalSize(_builder.InitialSize.Inline, ComputeBlockSize(_previousSize + _intrinsicSize));
        _builder.HasPercentageDescendant |= _previous.HasPercentageDescendant;
        var status = BoxBreaks.Finish(_builder);
        if (status is not BreakStatus.Continue)
        {
            return _builder.Abort(status);
        }

        var remainingBoxes = AddAbsoluteBoxes(totalSize);
        if (_space.Fragmentainer is not null)
        {
            _breaks.ReplaceBreakValues(_previous.BreakValues[0], _previous.BreakValues[^1]);
            _breaks.Data = new FlexContinuation(_previous, _lines, remainingBoxes, totalSize, _rowBreak);
        }

        AddGaps();
        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    private LayoutUnit ComputeBlockSize(LayoutUnit intrinsicSize)
    {
        return BoxSizes.ComputeBlockSize(_space, _box, _builder.TotalBorderPadding, intrinsicSize, _builder.InitialSize.Inline);
    }

    private void PlaceItems()
    {
        var allColumnBreaks = _earlyBreak?.ColumnBreaks;
        while (_items.MoveNext(_brokeBeforeRow))
        {
            var line = _items.LineIndex;
            if (!_flex.IsColumn)
            {
                // The items of a line are beside each other, so a break in one of them only ends
                // the page for the next line.
                if (line != 0 && _hasBreakInside[line - 1])
                {
                    return;
                }
            }
            else
            {
                if (allColumnBreaks is { } columnBreaks)
                {
                    _earlyBreak = columnBreaks[line];
                }
                else if (line != 0)
                {
                    _earlyBreak = null;
                }

                if (_hasBreakInside[line])
                {
                    SkipRestOfColumn();
                    continue;
                }
            }

            if (!PlaceItem())
            {
                return;
            }
        }
    }

    // Places the current item, or breaks before it. Returns false if this ends the page.
    private bool PlaceItem()
    {
        var item = _items.Current;
        var token = _items.Token;
        var lineIndex = _items.LineIndex;
        var line = _lines[lineIndex];
        var ownAdjustment = token is { IsBreakBefore: true }
            ? AdjustAfterBreak(token)
            : LayoutUnit.Zero;
        var offset = item.Offset;
        var lineOffset = _flex.IsColumn
            ? LayoutUnit.Zero
            : line.CrossOffset;
        if (token is { IsBreakInside: true })
        {
            offset.Block = Edges.BlockStart;
        }
        else if (_isResuming)
        {
            var distance = _flowOffset - line.OffsetAdjustment - Edges.BlockStart;
            offset.Block -= distance;
            if (!_flex.IsColumn)
            {
                offset.Block += ownAdjustment;
                lineOffset -= distance;
            }
        }

        if (_earlyBreak is not null && IsBreakBefore(_earlyBreak, item.Box))
        {
            ChildBreaks.AddBreakBefore(item.Box, _builder, BreakAppeal.Perfect, false);
            if (_earlyBreak.IsLine)
            {
                _rowBreak = FlexRowBreak.First;
            }

            UseRestOfPage(line, _intrinsicSize);
            return FinishBreak();
        }

        if (_growth is not null && _lastLine < lineIndex && _growth.TryGetValue(lineIndex, out var growth))
        {
            line.CrossSize += growth;
            MoveNextLine(lineIndex, growth);
        }

        var space = _algorithm.CreateItemSpace(
            item.Box,
            item.Alignment,
            item.IsInitialBlockSizeIndefinite,
            null,
            item.MainSize,
            FindCrossSize(item, line, token));
        if (_space.Fragmentainer is not null)
        {
            space.EncompassesIntrinsicSize = CanGrow(item);
            space.Fragmentainer = ChildBreaks.CreateSpace(_builder, item.Box, offset.Block);
        }

        var result = item.Box.Layout(space, new BreakInput(token, _earlyBreak?.FindInside(item.Box)));
        if (_earlyBreak is null && _space.Fragmentainer is not null)
        {
            if (!_flex.IsColumn && _items.ItemIndex == 0 && (token is null || (token.IsBreakBefore && _brokeBeforeRow)) && !StartLine(item, line, lineOffset))
            {
                return false;
            }

            switch (BreakBeforeIfNecessary(item, result, offset.Block, lineOffset))
            {
                case BreakStatus.Continue:
                    break;
                case BreakStatus.BrokeBefore:
                    if (_flex.IsColumn && _items.ItemIndex > 0)
                    {
                        SuppressGap(line, line.ItemGap, _intrinsicSize);
                    }

                    var usedSize = _columns is null
                        ? _intrinsicSize
                        : _columns[lineIndex].IntrinsicSize;
                    UseRestOfPage(line, usedSize);
                    return FinishBreak();
                case BreakStatus.NeedsEarlierBreak when _columns is not null:
                    _firstColumnBreak ??= _columns[lineIndex].EarlyBreak;
                    _columnBreaks[lineIndex] = _columns[lineIndex].EarlyBreak;
                    SkipRestOfColumn();
                    return true;
                case BreakStatus.NeedsEarlierBreak:
                case BreakStatus.DisablesFragmentation:
                    _status = LayoutStatus.NeedsEarlierBreak;
                    return false;
                default:
                    throw new InvalidOperationException("The result is not defined.");
            }
        }

        AddItem(item, line, token, result, offset);
        return true;
    }

    private bool IsBreakBefore(EarlyBreak earlyBreak, LayoutBox box)
    {
        return earlyBreak.IsLine
            ? !_flex.IsColumn && earlyBreak.LineNumber == _items.LineIndex
            : earlyBreak.IsBefore(box);
    }

    // The place of an item that waited for this page, compared with a layout that ignores pages.
    // The result is only for the item itself.
    private LayoutUnit AdjustAfterBreak(BlockBreakToken token)
    {
        var line = _lines[_items.LineIndex];
        if (token.IsForced)
        {
            // The previous page has already subtracted everything up to the break. So margins stay
            // complete after it.
            line.OffsetAdjustment += _flowOffset;
            return LayoutUnit.Zero;
        }

        if (!_flex.IsColumn && _items.ItemIndex == 0 && _brokeBeforeRow)
        {
            if (_rowBreak is FlexRowBreak.First)
            {
                // The gap before the line starts on the previous page. If the line before hangs
                // over, this one starts below it.
                var previousEnd = _items.LineIndex == 0
                    ? LayoutUnit.Zero
                    : _lines[_items.LineIndex - 1].CrossEnd;
                var unusedSpace = (_flowOffset - previousEnd).ClampNegativeToZero();
                var gap = line.CrossOffset + line.OffsetAdjustment - previousEnd;
                var usedGap = unusedSpace.IsZero
                    ? LayoutUnit.Zero
                    : LayoutUnit.Min(gap, unusedSpace);
                line.OffsetAdjustment += _flowOffset - previousEnd - usedGap;
            }

            return LayoutUnit.Zero;
        }

        var adjustment = (_flowOffset - _items.Current.Offset.Block - line.OffsetAdjustment).ClampNegativeToZero();
        if (_flex.IsColumn)
        {
            line.OffsetAdjustment += adjustment;
        }

        return adjustment;
    }

    // The room for the item across the line. In a row, the parts on earlier pages do not count.
    private LayoutUnit FindCrossSize(FlexPartItem item, FlexPartLine line, BlockBreakToken? token)
    {
        if (_flex.IsColumn || token is null)
        {
            return line.CrossSize;
        }

        var distance = _flowOffset - item.Offset.Block - line.OffsetAdjustment;
        return (line.CrossSize - (distance - token.ConsumedBlockSize)).ClampNegativeToZero();
    }

    // Decides whether a whole line moves to the next page. Returns false if the page ends here.
    private bool StartLine(FlexPartItem item, FlexPartLine line, LayoutUnit lineOffset)
    {
        var status = BreakBeforeLine(item, line, lineOffset);
        if (status is BreakStatus.BrokeBefore)
        {
            if (_items.LineIndex > 0)
            {
                SuppressGap(line, _previous.LineGap, _lines[_items.LineIndex - 1].CrossEnd - _flowOffset);
            }

            UseRestOfPage(line, _intrinsicSize);
            _rowBreak = _brokeBeforeRow
                ? FlexRowBreak.Repeated
                : FlexRowBreak.First;
            return false;
        }

        _rowBreak = FlexRowBreak.None;
        if (status is BreakStatus.NeedsEarlierBreak)
        {
            _status = LayoutStatus.NeedsEarlierBreak;
            return false;
        }

        return true;
    }

    private BreakStatus BreakBeforeLine(FlexPartItem item, FlexPartLine line, LayoutUnit lineOffset)
    {
        var fragmentainer = _space.Fragmentainer;
        var breakValue = _previous.BreakValues[_items.LineIndex];
        var pageOffset = BoxBreaks.GetOffset(_builder, true) + lineOffset;
        if (_hasFinishedLine && BreakValues.IsForced(fragmentainer, breakValue))
        {
            ChildBreaks.BreakBefore(item.Box, null, _builder, pageOffset, BreakAppeal.Perfect, true, line.CrossSize);
            return BreakStatus.BrokeBefore;
        }

        var canBreakBefore = _hasFinishedLine || ChildBreaks.CanBreakAtStart(fragmentainer, _breaks);
        var appeal = _hasFinishedLine
            ? BreakAppeal.Perfect
            : fragmentainer!.MinimumAppeal;
        if (canBreakBefore && appeal > BreakAppeal.ViolatingBreakAvoid && BreakValues.IsAvoided(fragmentainer, breakValue))
        {
            appeal = BreakAppeal.ViolatingBreakAvoid;
        }

        if (fragmentainer is { HasKnownSize: false })
        {
            return BreakStatus.Continue;
        }

        var spaceLeft = BoxBreaks.GetCapacity(_builder, true) - pageOffset;
        if (spaceLeft < LayoutUnit.Zero || (spaceLeft.IsZero && !line.CrossSize.IsZero))
        {
            return ChildBreaks.BreakSoftly(item.Box, null, _builder, pageOffset, appeal, line.CrossSize)
                ? BreakStatus.BrokeBefore
                : BreakStatus.NeedsEarlierBreak;
        }

        if (canBreakBefore && (_breaks.EarlyBreak is not { } best || appeal >= best.Appeal))
        {
            _breaks.EarlyBreak = new EarlyBreak(_items.LineIndex, appeal);
        }

        return BreakStatus.Continue;
    }

    private BreakStatus BreakBeforeIfNecessary(FlexPartItem item, LayoutResult result, LayoutUnit offset, LayoutUnit lineOffset)
    {
        var token = _items.Token;
        var lineIndex = _items.LineIndex;
        var pageOffset = BoxBreaks.GetOffset(_builder, true) + offset;
        if (!_flex.IsColumn)
        {
            var isFirstPart = token is null || (_brokeBeforeRow && _items.ItemIndex == 0 && token.IsBreakBefore);
            return ChildBreaks.BreakBeforeIfNecessary(item.Box, result, _builder, pageOffset, offset > lineOffset && isFirstPart, true);
        }

        var hasSeparation = token is null && (_lastLine >= lineIndex || offset > LayoutUnit.Zero);
        if (_columns is null)
        {
            return ChildBreaks.BreakBeforeIfNecessary(item.Box, result, _builder, pageOffset, hasSeparation);
        }

        // Each column has its own best place for a break.
        ref var column = ref _columns[lineIndex];
        _breaks.PreviousBreakAfter = column.BreakAfter ?? CssValueKeyword.Auto;
        _breaks.EarlyBreak = column.EarlyBreak;
        var status = ChildBreaks.BreakBeforeIfNecessary(item.Box, result, _builder, pageOffset, hasSeparation);
        column.EarlyBreak = _breaks.EarlyBreak;
        column.BreakAfter = _breaks.PreviousBreakAfter;
        _breaks.EarlyBreak = null;
        return status;
    }

    private void AddItem(FlexPartItem item, FlexPartLine line, BlockBreakToken? token, LayoutResult result, LogicalOffset offset)
    {
        var lineIndex = _items.LineIndex;
        var blockSize = result.Box.GetSize(_space.Direction).Block;
        var nextToken = result.FindBlockToken();
        var isAtEnd = nextToken is null or { IsAtBlockEnd: true };
        var end = offset.Block + blockSize;
        if (isAtEnd)
        {
            end += item.MarginBlockEnd;
            item.MarginBlockEnd = LayoutUnit.Zero;
        }
        else
        {
            _hasBreakInside[lineIndex] = true;
        }

        if (_flex.IsColumn)
        {
            MeasureColumnItem(item, line, token, result.Box, blockSize, isAtEnd);
        }
        else if (_growth is null && !item.HasPercentageDescendant && _space.Fragmentainer is not null)
        {
            MeasureRowItem(line, lineIndex, end, isAtEnd);
        }

        if (_columns is not null)
        {
            _columns[lineIndex].IntrinsicSize = LayoutUnit.Max(_columns[lineIndex].IntrinsicSize, end);
        }

        _intrinsicSize = LayoutUnit.Max(_intrinsicSize, end);
        _builder.AddResult(result, offset);
        AddGap(line, lineIndex, offset, end);
        if (_columns is not null)
        {
            _columns[lineIndex].BreakAfter = _breaks.PreviousBreakAfter;
        }

        FinishItem(line, lineIndex, nextToken is null);
    }

    // An item in a column that became higher because of a break moves those after it.
    private static void MeasureColumnItem(
        FlexPartItem item,
        FlexPartLine line,
        BlockBreakToken? token,
        BoxFragment fragment,
        LayoutUnit blockSize,
        bool isAtEnd)
    {
        var clonedEdges = LayoutUnit.Zero;
        if (!isAtEnd && item.Box.Style.Border.BoxDecorationBreak is CssValueKeyword.Clone)
        {
            clonedEdges = item.Box.Style.Direction.ToLogical(fragment.Borders + fragment.Padding).BlockSum;
        }

        item.MainSize += clonedEdges;
        item.RemainingBlockSize -= blockSize - clonedEdges;
        if (item.RemainingBlockSize < LayoutUnit.Zero && isAtEnd && token is not { IsAtBlockEnd: true })
        {
            line.OffsetAdjustment -= item.RemainingBlockSize;
        }
    }

    // Finds out whether an item is higher than its line because of a break.
    private void MeasureRowItem(FlexPartLine line, int lineIndex, LayoutUnit itemEnd, bool isAtEnd)
    {
        var lineEnd = line.CrossEnd - _flowOffset + _clonedStartEdge;
        if (lineEnd > _spaceLeft || lineEnd < LayoutUnit.Zero)
        {
            return;
        }

        // The size of an item that continues is not known yet. One part more than the page is
        // enough for another page.
        var growth = isAtEnd
            ? itemEnd - lineEnd
            : (_spaceLeft - lineEnd).AddPart();
        if (growth <= LayoutUnit.Zero)
        {
            return;
        }

        if (!NewGrowth.TryGetValue(lineIndex, out var previousGrowth))
        {
            NewGrowth.Add(lineIndex, growth);
            MoveNextLine(lineIndex, growth);
        }
        else if (growth > previousGrowth)
        {
            NewGrowth[lineIndex] = growth;
            MoveNextLine(lineIndex, growth - previousGrowth);
        }
    }

    private void FinishItem(FlexPartLine line, int lineIndex, bool isComplete)
    {
        if (IsLastInLine() || (!_flex.IsColumn && !_items.HasNextItemInLine(lineIndex)))
        {
            line.HasSeenAllItems |= !_hasBreakInside[lineIndex];
            _hasFinishedLine = true;
            if (!_flex.IsColumn && !_items.HasMoreTokens && (isComplete || line.HasSeenAllItems))
            {
                MoveNextLine(lineIndex, line.OffsetAdjustment);
            }
        }

        _lastLine = lineIndex;
    }

    private void MoveNextLine(int lineIndex, LayoutUnit distance)
    {
        if (lineIndex < _lines.Count - 1)
        {
            _lines[lineIndex + 1].OffsetAdjustment += distance;
        }
    }

    // Goes on after a break before the current item. Returns false if this was the last one that
    // can be on the page.
    private bool FinishBreak()
    {
        _hasBreakInside[_items.LineIndex] = true;
        if (_flex.IsColumn)
        {
            _lastLine = _items.LineIndex;
            SkipRestOfColumn();
            return true;
        }

        _lastLine = _items.LineIndex;
        return !IsLastInLine();
    }

    private bool IsLastInLine()
    {
        return _items.ItemIndex == _lines[_items.LineIndex].Items.Count - 1;
    }

    private void SkipRestOfColumn()
    {
        if (!IsLastInLine())
        {
            _items.MoveToNextLine();
        }
    }

    // Nothing else can be on the rest of the page, so it belongs to the flexbox. The size is that
    // of the content before the break.
    private void UseRestOfPage(FlexPartLine line, LayoutUnit size)
    {
        if (_breaks.ChildTokens[^1] is BlockBreakToken { IsForced: true })
        {
            line.OffsetAdjustment -= size + _flowOffset - _clonedStartEdge;
        }

        _intrinsicSize += GetSpaceAfter(_intrinsicSize);
    }

    private LayoutUnit GetSpaceAfter(LayoutUnit offset)
    {
        return (_spaceLeft - offset).ClampNegativeToZero();
    }

    // A gap at the end of the page does not continue on the next one.
    private void SuppressGap(FlexPartLine line, LayoutUnit gap, LayoutUnit previousEnd)
    {
        if (_space.Fragmentainer is { HasKnownSize: false })
        {
            return;
        }

        if (_breaks.ChildTokens[^1] is BlockBreakToken { IsForced: true })
        {
            line.OffsetAdjustment -= gap;
            return;
        }

        line.OffsetAdjustment -= (gap - GetSpaceAfter(previousEnd)).ClampNegativeToZero();
    }

    // Whether more height because of a break also makes the line or the column higher. With
    // percentages in the item, this would not have an end.
    private bool CanGrow(FlexPartItem item)
    {
        if (item.HasPercentageDescendant || item.Box.IsMonolithic)
        {
            return false;
        }

        var style = item.Box.Style;
        if (!_flex.IsColumn)
        {
            var hasContainerSize = !_flex.HasSeveralLines
                && _algorithm.IsCrossSizeDefinite
                && item.Alignment is CssValueKeyword.Stretch
                && style.LogicalHeight.HasAuto
                && !_box.Style.LogicalHeight.HasAuto
                && !_box.Style.LogicalHeight.HasContent;
            return !hasContainerSize && style.LogicalHeight.HasAuto;
        }

        var canShrink = _flex.GetShrink(style) != 0 && _algorithm.HasDefiniteBlockSize;
        if (item.HasContentBasis && !canShrink)
        {
            return true;
        }

        var hasAutomaticSize = style.LogicalHeight.HasAuto || style.LogicalHeight.HasContent;
        return hasAutomaticSize && (!canShrink || _algorithm.HasAutomaticMinimum(item.Box));
    }

    // Adds the absolute children whose place is on this page, and returns the others. Only the last
    // page knows the whole height.
    private List<LayoutBox> AddAbsoluteBoxes(LayoutUnit intrinsicSize)
    {
        var remainingBoxes = new List<LayoutBox>();
        if (_previous.AbsoluteBoxes.Count == 0)
        {
            return remainingBoxes;
        }

        var continues = _breaks.NeedsToken && _space.Fragmentainer is not null;
        var wholeSize = continues
            ? _previous.IntrinsicBlockSize
            : intrinsicSize;
        var blockSize = ComputeBlockSize(wholeSize);
        var isCenterLater = continues && (blockSize / 2) - _previousSize > BoxBreaks.GetCapacity(_builder, true);
        foreach (var box in _previous.AbsoluteBoxes)
        {
            _algorithm.FindStaticEdges(box, out _, out var blockEdge);
            if ((blockEdge is StaticEdge.End && continues) || (blockEdge is StaticEdge.Center && isCenterLater))
            {
                remainingBoxes.Add(box);
            }
            else
            {
                _algorithm.AddAbsoluteBox(_builder, box, blockSize, _previousSize);
            }
        }

        return remainingBoxes;
    }

    // The gaps between columns are on every page, even if all items of a column are on another one.
    private List<FlexGapLine> CreateGapLines()
    {
        var gapLines = new List<FlexGapLine>();
        if (_flex.IsColumn)
        {
            for (var i = 0; i < _lines.Count; i++)
            {
                gapLines.Add(new FlexGapLine(_lines[i].CrossOffset, _lines[i].CrossOffset + _lines[i].CrossSize, i));
            }
        }

        return gapLines;
    }

    private void AddGap(FlexPartLine line, int lineIndex, LogicalOffset offset, LayoutUnit end)
    {
        if (_gapLines is null)
        {
            return;
        }

        // As in Chromium, a line ends together with its first item here. If the line continues on
        // the next page, its last item counts.
        var gapLine = _gapLines.Find(other => other.Index == lineIndex);
        if (gapLine is null)
        {
            gapLine = new FlexGapLine(offset.Block, end, lineIndex);
            _gapLines.Add(gapLine);
        }

        var isLastItem = _items.ItemIndex == line.Items.Count - 1;
        if (!_flex.IsColumn && isLastItem && _hasBreakInside[lineIndex] && lineIndex < _lines.Count - 1)
        {
            gapLine.MoveEnd(end);
        }

        var mainOffset = _flex.IsColumn
            ? offset.Block
            : offset.Inline;

        // In a column, the gap before the first item of a page is on the page before.
        var hasGapBefore = _items.ItemIndex > 0 && (!_flex.IsColumn || _items.Token is null);
        gapLine.AddItem(mainOffset, line.ItemGap, _items.ItemIndex, hasGapBefore);
    }

    private void AddGaps()
    {
        if (_gapLines is not { Count: > 0 })
        {
            return;
        }

        _gapLines.Sort(static (first, second) => first.Index.CompareTo(second.Index));
        var gapCounts = ImmutableArray.CreateBuilder<int>(_lines.Count);
        foreach (var line in _lines)
        {
            gapCounts.Add(line.Items.Count - 1);
        }

        var endEdge = BoxBreaks.HasEndEdge(_builder)
            ? Edges.BlockEnd
            : LayoutUnit.Zero;
        _builder.Gaps = _flex.IsColumn
            ? new FlexGaps(_flex, _gapLines, _previous.LineGap, Edges.BlockStart, _builder.Size.Block - endEdge, gapCounts.MoveToImmutable())
            : new FlexGaps(_flex, _gapLines, _previous.LineGap, Edges.InlineStart, _builder.Size.Inline - Edges.InlineEnd, gapCounts.MoveToImmutable());
    }

    // What the layout of a column finds out about breaks
    private struct ColumnState
    {
        public EarlyBreak? EarlyBreak { get; set; }

        public CssValueKeyword? BreakAfter { get; set; }

        public LayoutUnit IntrinsicSize { get; set; }
    }
}
