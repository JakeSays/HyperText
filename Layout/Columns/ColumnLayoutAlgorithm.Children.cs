// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Lists;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Columns;

// Puts columns and elements with "column-span: all" below each other.
internal sealed partial class ColumnLayoutAlgorithm
{
    // Returns false if the page ends at a bad place, and an earlier one is better.
    private bool LayoutChildren()
    {
        // Here, the property "margin-trim" is only for elements with "column-span: all". The
        // columns do the same for the rest, because margins stay inside of them.
        var margins = new MarginStrut { TrimsMargins = _style.TrimsStartMargins };
        var parts = new ColumnPartIterator(_content, _token);
        while (!parts.IsFinished)
        {
            if (parts.Spanner is not { } spanner)
            {
                if (LayoutLines(parts.Token, ref margins) is not { } result)
                {
                    // The page ends before the first columns.
                    break;
                }

                parts.MoveNext();
                var nextToken = result.FindBlockToken();
                if (result.Breaks!.SpannerPath is { } path)
                {
                    if (_content.Children[0] != path.Spanner)
                    {
                        // Something else precedes, so the first line is already in the columns.
                        _textTrims &= ~TextBoxTrims.Start;
                        margins.TrimsMargins = false;
                    }

                    if (_absoluteBoxes is not null)
                    {
                        nextToken = _absoluteBoxes.FinishBeforeSpanner(nextToken);
                    }

                    parts.MoveToSpanner(path.Spanner, nextToken);
                    continue;
                }

                if (nextToken is not null)
                {
                    parts.MoveToColumns(nextToken);
                }

                break;
            }

            if (_earlyBreak is not null && _earlyBreak.IsBefore(spanner))
            {
                break;
            }

            var status = LayoutSpanner(spanner, parts.Token, ref margins);
            _textTrims &= ~TextBoxTrims.Start;
            parts.MoveNext();
            if (status is BreakStatus.NeedsEarlierBreak)
            {
                return false;
            }

            if (status is BreakStatus.BrokeBefore || _builder.Breaks is { HasInflowBreakInside: true })
            {
                break;
            }
        }

        if (_style.TrimsEndMargins)
        {
            margins = default;
        }

        if (_builder.Breaks is not { } breaks)
        {
            _intrinsicBlockSize += margins.Sum;
            return true;
        }

        if (parts.IsFinished && !breaks.HasInflowBreakInside)
        {
            // The element can still be higher than its content, and then only its empty rest
            // continues.
            breaks.HasSeenAllChildren = true;
            _intrinsicBlockSize += margins.Sum;
            return true;
        }

        // The rest of the page belongs to the element, and everything else has to continue on the
        // next one.
        _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, BoxBreaks.GetSpaceLeft(_builder, true));
        while (!parts.IsFinished)
        {
            if (parts.Token is { } token)
            {
                breaks.AddToken(token);
            }
            else if (parts.Spanner is { } spanner)
            {
                ChildBreaks.AddBreakBefore(spanner, _builder, BreakAppeal.Perfect, false);
            }

            parts.MoveNext();
        }

        return true;
    }

    // Lays out columns until the end of the content, or until an element with "column-span: all"
    // interrupts them. If they can continue below, this results in several lines. The result is
    // null if the page ends before the first one.
    private LayoutResult? LayoutLines(BlockBreakToken? token, ref MarginStrut margins)
    {
        LayoutResult? result = null;
        var nextToken = token;
        var isFirst = true;
        do
        {
            // The columns can turn out to be empty. Then the margins of the elements before and
            // after them still collapse.
            var offset = _intrinsicBlockSize + margins.Sum;
            if (isFirst)
            {
                _gaps?.EndSpanner(offset);
            }

            var isRowFull = WrapsColumns && HasRowSize && RowSize > LayoutUnit.Zero && GetRemainingRowSize(offset) <= LayoutUnit.Zero;
            if (!isFirst || isRowFull)
            {
                offset += GetDistanceToNextRow(offset);
                if (!isFirst && _isLimited && HasRowSize && RowSize > BoxBreaks.GetSpaceLeft(_builder, true) - offset)
                {
                    // The page does not have enough room for another row.
                    SuppressRowGap();
                    return result;
                }
            }

            if (LayoutLine(nextToken, offset, LayoutUnit.Zero, !isFirst, ref margins) is not { } nextResult)
            {
                if (!isFirst)
                {
                    SuppressRowGap();
                }

                return result;
            }

            result = nextResult;
            nextToken = result.FindBlockToken();
            if (WrapsColumns && HasRowSize && isFirst && _isLimited)
            {
                var overflow = GetRemainingRowSize(offset) - (BoxBreaks.GetSpaceLeft(_builder, true) - offset);
                if (overflow > LayoutUnit.Zero)
                {
                    // Not even one row fits on the page, so it continues on the next one.
                    _consumedRowSize = RowSize - overflow;
                    return result;
                }
            }

            isFirst = false;
        }
        while (nextToken is not null && WrapsColumns && result.Breaks!.SpannerPath is null);

        return result;
    }

    // A gap at the end of the page does not continue on the next one.
    private void SuppressRowGap()
    {
        if (_gaps is not null && _columns.RowGap > LayoutUnit.Zero)
        {
            _suppressedRowGapCount++;
        }
    }

    private BreakStatus LayoutSpanner(LayoutBox spanner, BlockBreakToken? token, ref MarginStrut margins)
    {
        _spannerPath = null;
        var style = spanner.Style;
        var ownMargins = BreakMargins.Adjust(BoxEdges.ComputeMargins(style, _childAvailableSize.Inline, _space.Direction), token);

        // The margins of two such elements collapse if nothing is between them.
        margins.Append(ownMargins.BlockStart, false);
        var offset = _intrinsicBlockSize + margins.Sum;
        var result = LayoutSpannerAt(spanner, token, offset);
        var blockSize = result.Fragment.GetSize(_space.Direction).Block;
        if (IsWithinRow(offset) && GetRemainingRowSize(_intrinsicBlockSize) < margins.Sum + blockSize)
        {
            // The rest of the row is not high enough. In a whole row, the element can still hang
            // over the end.
            _intrinsicBlockSize += GetRemainingRowSize(_intrinsicBlockSize);
            _gaps?.AddRowGap(_intrinsicBlockSize);
            _intrinsicBlockSize += _columns.RowGap;
            if (_isLimited && HasRowSize && RowSize > BoxBreaks.GetSpaceLeft(_builder, true) - _intrinsicBlockSize)
            {
                ChildBreaks.AddBreakBefore(spanner, _builder, BreakAppeal.Perfect, false);
                return BreakStatus.BrokeBefore;
            }

            offset = _intrinsicBlockSize + margins.Sum;
            result = LayoutSpannerAt(spanner, token, offset);
            blockSize = result.Fragment.GetSize(_space.Direction).Block;
        }

        if (_space.Fragmentainer is not null && _earlyBreak is null)
        {
            var pageOffset = BoxBreaks.GetOffset(_builder, true) + offset;
            var status = ChildBreaks.BreakBeforeIfNecessary(spanner, result, _builder, pageOffset, _hasSeparation);
            if (status is not BreakStatus.Continue)
            {
                return status;
            }
        }

        var inlineSize = result.Fragment.GetSize(_space.Direction).Inline;
        ownMargins = BoxEdges.ResolveAutoMargins(ownMargins, style, _style, _childAvailableSize.Inline, inlineSize);
        _builder.AddResult(result, new LogicalOffset(Edges.InlineStart + ownMargins.InlineStart, offset), _childAvailableSize);
        PropagateBaselines(result.Box, offset);
        PlaceMarkerBeside(result.Box, offset);
        margins = default;
        margins.Append(ownMargins.BlockEnd, false);
        _gaps?.StartSpanner(_intrinsicBlockSize);
        _intrinsicBlockSize = offset + blockSize;
        _hasSeparation = true;
        return BreakStatus.Continue;
    }

    private LayoutResult LayoutSpannerAt(LayoutBox spanner, BlockBreakToken? token, LayoutUnit offset)
    {
        var builder = new ConstraintSpaceBuilder(_style, spanner.Style, _box.Tree, true)
        {
            IsContainerMeasuring = _space.IsMeasuring,
            AvailableSize = _childAvailableSize,
        };
        if (spanner.StretchesAutoSize && _space.Direction.IsParallelTo(spanner.Style.Direction))
        {
            builder.InlineAutoBehavior = AutoSizeBehavior.StretchImplicit;
        }

        var space = builder.Build();
        space.UsesInlineBlockBaseline = _space.UsesInlineBlockBaseline;
        space.SharesAnnotationSpace = _space.SharesAnnotationSpace;
        space.TextBoxTrims = TextBoxTrimState.CreateForChild(_textTrims, spanner.Parent!.LastChild != spanner);
        space.Fragmentainer = ChildBreaks.CreateSpace(_builder, spanner, offset);
        return spanner.Layout(space, new BreakInput(token, _earlyBreak?.FindInside(spanner)));
    }

    // Only the first column can stand beside the marker of a list item.
    private void PlaceMarkerBeside(BoxFragment child, LayoutUnit offset)
    {
        if (_builder.ListMarker is not { } marker || ListMarkers.FindBaseline(child, _space.Direction) is not { } baseline)
        {
            return;
        }

        _builder.ListMarker = null;
        var result = ListMarkers.Layout(marker, _box, _space);

        // As in Chrome, a marker that is higher than the first line does not move the column.
        var childOffset = new LogicalOffset(LayoutUnit.Zero, offset);
        var isContentFixed = _textTrims.HasFlag(TextBoxTrims.Start);
        ListMarkers.Add(marker, result, _builder.Edges, _childAvailableSize, baseline, isContentFixed, ref childOffset, _builder);
    }

    private void AddUnusedMarker()
    {
        if (_builder.ListMarker is not { } marker)
        {
            return;
        }

        _builder.ListMarker = null;
        var result = ListMarkers.Layout(marker, _box, _space);
        var size = result.Fragment.GetSize(_space.Direction);
        _builder.AddResult(result, new LogicalOffset(ListMarkers.GetInlineOffset(marker, size.Inline), LayoutUnit.Zero));
        _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, size.Block);
        _builder.Size = new LogicalSize(_builder.Size.Inline, LayoutUnit.Max(_builder.Size.Block, size.Block));
    }

    // The first baseline is that of the highest first line, and the last one is that of the lowest
    // last line.
    private void PropagateBaselines(BoxFragment child, LayoutUnit offset)
    {
        _builder.UsesLastBaseline = true;
        if (child.Style.Text.WritingMode != _space.Direction.WritingMode)
        {
            return;
        }

        if (child.FirstBaseline is { } first)
        {
            _builder.FirstBaseline = LayoutUnit.Min(_builder.FirstBaseline ?? LayoutUnit.Maximum, offset + first);
        }

        if (child.LastBaseline is { } last)
        {
            _builder.LastBaseline = LayoutUnit.Max(_builder.LastBaseline ?? LayoutUnit.Minimum, offset + last);
        }
    }
}
