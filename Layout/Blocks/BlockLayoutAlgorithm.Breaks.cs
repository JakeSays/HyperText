// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Layout.Boxes;
using HyperText.Layout.Columns;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Blocks;

// Ends the layout at the end of a page.
internal sealed partial class BlockLayoutAlgorithm
{
    // Whether an earlier layout decided that the page ends before the next line.
    private bool IsBreakLine => _earlyBreak is { IsLine: true } earlyBreak && earlyBreak.LineNumber == _builder.Breaks!.LineCount;

    // Breaks where an earlier layout decided to.
    private LayoutStatus BreakEarlier(LayoutBox? child, ref InflowPosition position)
    {
        if (!ResolveBlockOffset(ref position))
        {
            return LayoutStatus.BlockOffsetResolved;
        }

        ChildBreaks.AddBreakBefore(child, _builder, BreakAppeal.Perfect, false);
        position = FillPage(position);
        return LayoutStatus.Success;
    }

    // An element with "column-span: all" interrupts the columns, so the layout ends before it. The
    // layout of the columns then adds the element, and goes on after it.
    private void BreakBeforeSpanner(LayoutBox spanner, FragmentainerSpace column, ref ChildIterator children)
    {
        var breaks = _builder.Breaks!;
        if (column.Traits.HasFlag(FragmentainerTraits.IsPastBreak) || breaks.HasChildBreak)
        {
            // Something before the element continues in the next column. The element has to wait
            // for it.
            ChildBreaks.AddBreakBefore(spanner, _builder, BreakAppeal.Perfect, true);
            breaks.SetSpanner(null);
            return;
        }

        breaks.SetSpanner(new SpannerPath(_box, new SpannerPath(spanner)));
        breaks.IsEmptyBeforeSpanner = _isResuming && _builder.Children.Count == 0;
        while (children.MoveNext())
        {
            // More elements of this kind follow directly after the first one, and the layout of the
            // columns finds them itself.
            if (children.Current is LayoutBox { IsSpanner: false } next)
            {
                ChildBreaks.AddBreakBefore(next, _builder, BreakAppeal.Perfect, true);
                return;
            }
        }
    }

    // Boxes outside of the normal flow also move to the next page if the block before them demands
    // it.
    private bool BreakBeforeLooseBox(LayoutBox child)
    {
        if (_space.Fragmentainer is null || !BreakValues.IsForced(_space.Fragmentainer, _builder.Breaks!.PreviousBreakAfter))
        {
            return false;
        }

        ChildBreaks.AddBreakBefore(child, _builder, null, true);
        return true;
    }

    // Decides about a break before a child in the normal flow. The child is null for a line, and
    // the offset is that in the formatting context.
    private BreakStatus BreakBeforeIfNecessary(
        LayoutBox? child,
        LayoutResult result,
        ref InflowPosition position,
        LayoutUnit childOffset,
        bool hasSeparation)
    {
        var offset = BoxBreaks.GetContextOffset(_builder) + childOffset - result.AnnotationOffset;
        if (hasSeparation && BreakValues.IsForced(_space.Fragmentainer, ChildBreaks.FindBreakBetween(child, result, _builder)))
        {
            ChildBreaks.BreakBefore(child, result, _builder, offset, BreakAppeal.Perfect, true);
            position = FillPage(position);
            return BreakStatus.BrokeBefore;
        }

        var appeal = ChildBreaks.GetAppealBefore(child, result, _builder, hasSeparation);
        if (ChildBreaks.MovePast(child, result, _builder, offset, appeal))
        {
            return BreakStatus.Continue;
        }

        var lineCount = _builder.Breaks!.LineCount;
        if (child is null && result.Status is LayoutStatus.Success && _firstOverflowingLine == 0)
        {
            ChildBreaks.ReportShortage(result, _builder, offset);
        }

        if (child is null && result.Status is LayoutStatus.Success && lineCount > 0)
        {
            if (_firstOverflowingLine == 0)
            {
                _firstOverflowingLine = lineCount;
            }

            // After an earlier break, the lines here are the end of the block for the previous page
            // and its start for the next one.
            var minimumLineCount = _token is null
                ? _style.List.Orphans
                : Math.Max(_style.List.Orphans, _style.List.Widows);
            if (lineCount < minimumLineCount)
            {
                if (appeal > BreakAppeal.ViolatingOrphansAndWidows)
                {
                    appeal = BreakAppeal.ViolatingOrphansAndWidows;
                }
            }
            else if (!_textTrims.CanShortenColumn
                && (lineCount - _firstOverflowingLine + 1 < _style.List.Widows || result.Fragment is LineFragment { IsEmpty: true }))
            {
                // More lines have to follow. Otherwise, some of those that fit have to move to the
                // next page, too.
                return BreakStatus.Continue;
            }

            _hasEnoughWidows = true;
        }

        if (!ChildBreaks.BreakSoftly(child, result, _builder, offset, appeal))
        {
            return BreakStatus.NeedsEarlierBreak;
        }

        position = FillPage(position);
        return BreakStatus.BrokeBefore;
    }

    // The block ends together with the page, although its content ends earlier.
    private InflowPosition FillPage(InflowPosition position)
    {
        if (_space.Fragmentainer is { HasKnownSize: false })
        {
            return position;
        }

        var offset = LayoutUnit.Max(position.BlockOffset, BoxBreaks.GetSpaceLeft(_builder, true));
        return position.MoveTo(offset, position.MarginStrut);
    }

    // Ends the fragment of the block after the layout of its content.
    private BreakStatus FinishPart()
    {
        var breaks = _builder.Breaks!;
        if (_box.Kind is LayoutBoxKind.TableCell)
        {
            // The rows of the table expect that a cell ends together with its content.
            breaks.KeepsEndEdge = true;
        }

        if (_box.HasLines && _earlyBreak is null && _space.Fragmentainer is not null)
        {
            if (_firstOverflowingLine > 0)
            {
                if (_firstOverflowingLine < breaks.LineCount)
                {
                    breaks.EarlyBreak = new EarlyBreak(FindBreakLine(breaks.LineCount), BreakAppeal.Perfect);
                    return BreakStatus.NeedsEarlierBreak;
                }
            }
            else if (!breaks.HasInflowBreakInside)
            {
                UpdateEarlyBreakBetweenLines(breaks);
            }
        }

        if (!_builder.IsPage)
        {
            return BoxBreaks.Finish(_builder);
        }

        BoxBreaks.FinishPage(_builder);
        return BreakStatus.Continue;
    }

    // The number of lines before the break after the layout went past the end of the page
    private int FindBreakLine(int lineCount)
    {
        return _hasEnoughWidows
            ? _firstOverflowingLine
            : Math.Max(lineCount - _style.List.Widows, Math.Min(lineCount, _style.List.Orphans));
    }

    // All lines fit, but the content after the block can still lead to a break between them.
    private void UpdateEarlyBreakBetweenLines(BreakBuilder breaks)
    {
        var lineCount = breaks.LineCount;
        if (lineCount < 2)
        {
            return;
        }

        var orphans = _style.List.Orphans;
        var widows = _style.List.Widows;
        var lineNumber = Math.Max(lineCount - widows, Math.Min(lineCount - 1, orphans));
        var appeal = BreakAppeal.Perfect;
        if (lineNumber < orphans || lineCount - lineNumber < widows)
        {
            lineNumber = lineCount - 1;
            appeal = BreakAppeal.ViolatingOrphansAndWidows;
        }

        if (breaks.EarlyBreak is not { } current || current.Appeal <= appeal)
        {
            breaks.EarlyBreak = new EarlyBreak(lineNumber, appeal);
        }
    }
}
