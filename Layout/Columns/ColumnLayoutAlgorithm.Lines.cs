// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Columns;

// Lays out columns beside each other. If their height depends on the content, they start again with
// a larger one until everything fits.
internal sealed partial class ColumnLayoutAlgorithm
{
    // The result is that of the last column, or null if the page ends before the line. The minimum
    // height is zero except for a repetition with content that hangs over the end of the page
    // anyway.
    private LayoutResult? LayoutLine(
        BlockBreakToken? token,
        LayoutUnit offset,
        LayoutUnit minimumBlockSize,
        bool isBelowRow,
        ref MarginStrut margins)
    {
        var line = CreateLine(token, offset, minimumBlockSize);

        // Another page can have more room if something precedes the line on this one.
        var canImprove = _token is not { IsBreakInside: true }
            && _isLimited
            && !line.CanOverflow
            && !_box.Tree.HasTooManyColumns
            && (!_intrinsicBlockSize.IsZero || !_space.Fragmentainer!.IsAtStart);
        while (true)
        {
            line.Clear();
            if (LayoutColumns(line, canImprove, minimumBlockSize) is { } neededSize)
            {
                return LayoutLine(token, offset, neededSize, isBelowRow, ref margins);
            }

            if (line.IsBalanced && line.HasPostponedBoxes)
            {
                new ColumnBoxMeasurement(_content, line).Run(false);
            }

            if (!line.IsBalanced)
            {
                if (line.Result!.Breaks!.SpannerPath is null || _box.Tree.HasTooManyColumns)
                {
                    break;
                }

                // Columns before an element with "column-span: all" are always balanced.
                line.IsBalanced = true;
                BalanceColumns(line);
            }
            else if (!StretchColumns(line))
            {
                break;
            }
        }

        if (_space.Fragmentainer is { } page && offset > LayoutUnit.Zero)
        {
            var pageOffset = BoxBreaks.GetOffset(_builder, true) + offset;
            var capacity = BoxBreaks.GetCapacity(_builder, true);
            if (!ChildBreaks.MovePast(line.Result!, page, _space.Direction, capacity, pageOffset, BreakAppeal.Perfect, _builder.Breaks))
            {
                if (token is null)
                {
                    ChildBreaks.AddBreakBefore(_content, _builder, BreakAppeal.LastResort, false);
                }

                return null;
            }
        }

        AddLine(line, ref margins);
        if (isBelowRow && _columns.RowGap > LayoutUnit.Zero)
        {
            _gaps?.AddRowGap(offset - _columns.RowGap);
        }

        _gaps?.AddColumns(line.Columns);
        return line.Result;
    }

    private ColumnLine CreateLine(BlockBreakToken? token, LayoutUnit offset, LayoutUnit minimumBlockSize)
    {
        var blockSize = _remainingBlockSize;
        if (HasColumnHeight)
        {
            blockSize = GetRemainingRowSize(offset);
        }
        else if (!blockSize.IsIndefinite && !WrapsColumns)
        {
            blockSize = (blockSize - GetContentOffset(offset)).ClampNegativeToZero();
        }

        var outerSpace = _isLimited
            ? LayoutUnit.Max(minimumBlockSize, BoxBreaks.GetSpaceLeft(_builder, true) - offset)
            : LayoutUnit.Indefinite;
        if (_box.Tree.HasTooManyColumns)
        {
            // Everything is in a single column. A measurement on each level of nested columns would
            // double the time.
            return new ColumnLine(token, offset, outerSpace, true)
            {
                ColumnSize = new LogicalSize(_columns.InlineSize, blockSize),
                ShrinksToContent = blockSize.IsIndefinite,
            };
        }

        var fits = _isLimited && !blockSize.IsIndefinite && blockSize <= outerSpace;
        var line = new ColumnLine(token, offset, outerSpace, CanOverflow(fits))
        {
            ColumnSize = new LogicalSize(_columns.InlineSize, blockSize),

            // While the columns around the element find their height, this one must not report more
            // than it needs.
            IsBalanced = _style.Column.ColumnFill is CssValueKeyword.Balance || _space.Fragmentainer is { HasKnownSize: false },
        };
        if (line.IsBalanced || (blockSize.IsIndefinite && !_isLimited))
        {
            BalanceColumns(line);
        }
        else if (_isLimited && (blockSize.IsIndefinite || blockSize > outerSpace))
        {
            line.ShrinksToContent = blockSize.IsIndefinite;
            line.ColumnSize = new LogicalSize(_columns.InlineSize, outerSpace);
        }

        return line;
    }

    // Lays out the columns with the current height. If the result is not null, the line has to
    // start again, and to be at least so high.
    private LayoutUnit? LayoutColumns(ColumnLine line, bool canImprove, LayoutUnit minimumBlockSize)
    {
        var token = line.Token;
        var offset = new LogicalOffset(Edges.InlineStart, line.Offset);
        var steps = new SizeDiffuser(_columns.Stride, _columns.Count);
        do
        {
            var space = CreateColumnSpace(line.ColumnSize, line.IsBalanced, line.MinimumAppeal ?? BreakAppeal.LastResort);
            var result = _content.LayoutPage(space, token, _spannerPath);
            line.BlockSize = line.ColumnSize.Block;
            if (line.Columns.Count == 0 && line.ShrinksToContent)
            {
                var contentSize = result.Breaks!.BlockSize;
                line.BlockSize = line.ColumnSize.Block.IsIndefinite
                    ? contentSize
                    : LayoutUnit.Min(line.ColumnSize.Block, contentSize);
            }

            line.Add(result, offset);
            if (result.Breaks!.SpannerPath is not null)
            {
                return null;
            }

            offset.Inline += steps.Next();
            if (line.Columns.Count % _columns.Count == 0)
            {
                steps = new SizeDiffuser(_columns.Stride, _columns.Count);
            }

            token = result.FindBlockToken();
            if (token is not null && line.Columns.Count >= _columns.Count && !line.CanOverflow)
            {
                // The content continues below, or on the next page.
                return null;
            }

            if (canImprove && FindOverflow(line, result, minimumBlockSize) is { } neededSize)
            {
                return neededSize;
            }
        }
        while (token is not null);

        return null;
    }

    // Content that cannot break can be higher than the rest of the page. The columns should contain
    // it nevertheless. The result is the height for that, or null if everything fits.
    private LayoutUnit? FindOverflow(ColumnLine line, LayoutResult result, LayoutUnit minimumBlockSize)
    {
        line.LimitAppeal(result.Breaks!.Appeal);
        var overflow = _space.Direction.ToLogical(_box.Tree.MeasureOverflow(result.Box)).Block;
        if (line.Offset + overflow <= BoxBreaks.GetSpaceLeft(_builder, true))
        {
            return null;
        }

        if (_space.Fragmentainer is { IsBalanced: true })
        {
            _builder.Breaks!.ReportShortage(line.SpaceShortage);
        }

        return minimumBlockSize.IsZero && overflow > line.ColumnSize.Block
            ? overflow
            : null;
    }

    // Decides whether balanced columns are high enough. Returns false if they are, or if they
    // cannot become higher.
    private bool StretchColumns(ColumnLine line)
    {
        var result = line.Result!;
        var isComplete = result.FindBlockToken() is null || result.Breaks!.SpannerPath is not null;
        if (!line.HasBadBreak && line.Columns.Count + line.NewColumnCount <= _columns.Count && isComplete)
        {
            return false;
        }

        if (line.IsFinal || _box.Tree.HasTooManyColumns)
        {
            return false;
        }

        LayoutUnit size;
        if (_columns.Count <= line.ForcedBreakCount + 1)
        {
            // The style alone already demands more columns than there are, so a larger height does
            // not help. On a page, the element nevertheless needs all of the rest.
            if (!_isLimited)
            {
                return false;
            }

            size = LayoutUnit.Maximum;
        }
        else
        {
            // If the columns were high enough for everything, but the content grows with them,
            // nothing helps.
            var stretch = FindStretch(line);
            size = line.IsFinal
                ? line.ContentSize
                : line.ColumnSize.Block + stretch;
        }

        size = LimitColumnSize(size, line);
        if (size <= line.ColumnSize.Block && !line.IsFinal)
        {
            if (_space.Fragmentainer is { IsBalanced: true, HasKnownSize: true })
            {
                // Perhaps the columns around this element can become higher.
                _builder.Breaks!.ReportShortage(line.SpaceShortage);
            }

            return false;
        }

        line.ColumnSize = new LogicalSize(line.ColumnSize.Inline, size);
        return true;
    }

    // How much higher the columns become. The smallest missing height leads to the best result, but
    // there must not be too many attempts. The height of the content can also depend on that of the
    // columns, and then it never fits.
    private LayoutUnit FindStretch(ColumnLine line)
    {
        const int MaximumExactCount = 1000;
        const int ExcessiveFactor = 2;
        const int ExcessiveSize = 100;
        const int LeastPart = 16;
        var stretch = line.SpaceShortage ?? LayoutUnit.Zero;
        line.StretchCount++;
        if (line.StretchCount > MaximumExactCount)
        {
            stretch = LayoutUnit.Max(stretch, line.ColumnSize.Block / LeastPart);
        }

        line.IsFinal = line.ColumnSize.Block > (line.ContentSize * ExcessiveFactor) + LayoutUnit.FromPixels(ExcessiveSize);
        return stretch;
    }

    // Adds the final columns.
    private void AddLine(ColumnLine line, ref MarginStrut margins)
    {
        var first = line.Columns[0];
        var isEmpty = line.ColumnSize.Block.IsZero
            && line.Columns.Count == 1
            && ((first.Fragment.Children.IsEmpty && first.Fragment.Lines.IsEmpty) || line.Result!.Breaks!.IsEmptyBeforeSpanner);
        if (!isEmpty)
        {
            _hasSeparation = true;
            _builder.Breaks?.PreviousBreakAfter = CssValueKeyword.Auto;
            PlaceMarkerBeside(first.Fragment, line.Offset);
            _intrinsicBlockSize = line.Offset + line.BlockSize;
            margins = default;
        }

        foreach (var column in line.Columns)
        {
            _builder.AddChild(column.Fragment, column.Offset);
            _absoluteBoxes?.AddColumn(column.Fragment, column.Offset);
            PropagateBaselines(column.Fragment, line.Offset);
        }

        if (line.MinimumAppeal is { } appeal)
        {
            _builder.Breaks!.LimitAppeal(appeal);
        }
    }

    private ConstraintSpace CreateColumnSpace(LogicalSize size, bool isBalanced, BreakAppeal minimumAppeal)
    {
        var builder = new ConstraintSpaceBuilder(_space.Direction, true)
        {
            AvailableSize = size,

            // Percentages of the height relate to the element, and not to the column.
            PercentageSize = new LogicalSize(_columns.InlineSize, _childAvailableSize.Block),
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
        };
        var space = builder.Build();
        space.IsAnonymous = true;
        space.IsMeasuring = _space.IsMeasuring;
        space.UsesInlineBlockBaseline = _space.UsesInlineBlockBaseline;
        space.SharesAnnotationSpace = _space.SharesAnnotationSpace;
        space.TextBoxTrims = _textTrims;
        var traits = isBalanced
            ? FragmentainerTraits.AllowsSpanners | FragmentainerTraits.IsBalanced
            : FragmentainerTraits.AllowsSpanners;
        var blockSize = size.Block;
        if (!_box.Tree.CountColumn())
        {
            // Everything else has to fit into this column.
            traits |= FragmentainerTraits.IgnoresForcedBreaks;
            blockSize = blockSize.IsIndefinite
                ? blockSize
                : LayoutUnit.Maximum;
        }

        space.Fragmentainer = new FragmentainerSpace(FragmentainerKind.Column, blockSize, default, null, traits, minimumAppeal);
        return space;
    }
}
