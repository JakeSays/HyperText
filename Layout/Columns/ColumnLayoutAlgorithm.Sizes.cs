// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Columns;

// Finds the height of the columns and of the rows.
internal sealed partial class ColumnLayoutAlgorithm
{
    private bool HasColumnHeight => !_style.Column.ColumnHeight.IsAuto;

    // Whether the content continues below if there are not enough columns.
    private bool WrapsColumns => _style.Column.ColumnWrap switch
    {
        CssValueKeyword.Wrap => true,
        CssValueKeyword.Nowrap => false,
        _ => HasColumnHeight,
    };

    // Whether the height of the rows is known. The property "column-height" or a fixed height of
    // the element defines it.
    private bool HasRowSize => HasColumnHeight || _remainingBlockSize > LayoutUnit.Zero;

    private LayoutUnit RowSize => HasColumnHeight
        ? LayoutUnit.FromPixels(_style.Column.ColumnHeight.Number)
        : _remainingBlockSize;

    private LayoutUnit GetContentOffset(LayoutUnit offset)
    {
        return offset - Edges.BlockStart;
    }

    private LayoutUnit GetOffsetInRow(LayoutUnit offset)
    {
        var stride = RowSize + _columns.RowGap;
        if (stride.IsZero)
        {
            return LayoutUnit.Zero;
        }

        var consumedSize = (_token?.Data as ColumnContinuation)?.ConsumedRowSize ?? LayoutUnit.Zero;
        return LayoutUnit.FromRawValue(GetContentOffset(offset + consumedSize).RawValue % stride.RawValue);
    }

    private LayoutUnit GetRemainingRowSize(LayoutUnit offset)
    {
        return RowSize - GetOffsetInRow(offset);
    }

    // Breaks in the style can lead to a new row even if the height of the rows is not known.
    private LayoutUnit GetDistanceToNextRow(LayoutUnit offset)
    {
        if (!HasRowSize)
        {
            return _columns.RowGap;
        }

        var offsetInRow = GetOffsetInRow(offset);
        return offsetInRow.IsZero
            ? _columns.RowGap
            : RowSize - offsetInRow + _columns.RowGap;
    }

    private bool IsWithinRow(LayoutUnit offset)
    {
        return WrapsColumns && !GetOffsetInRow(offset).IsZero;
    }

    // Whether further columns are beside the element. On a page, the content rather continues on
    // the next one, unless the element ends on this page.
    private bool CanOverflow(bool isKnownToFit)
    {
        return !WrapsColumns && (!_isLimited || isKnownToFit);
    }

    // Finds the first guess for the height of balanced columns. For that, all content is in one
    // endless column.
    private void BalanceColumns(ColumnLine line)
    {
        _spannerPath = null;
        while (!MeasureContent(line))
        {
            // The content before the first known element with "column-span: all" was at the wrong
            // place.
        }
    }

    // Returns false if the measurement has to start again.
    private bool MeasureContent(ColumnLine line)
    {
        _unbreakableSize = LayoutUnit.Zero;
        var runs = new ContentRuns();
        var forcedBreakCount = 0;
        var token = line.Token;
        var space = CreateColumnSpace(new LogicalSize(_columns.InlineSize, LayoutUnit.Indefinite), true, BreakAppeal.LastResort);
        do
        {
            var result = _content.LayoutPage(space, token, _spannerPath);
            if (forcedBreakCount < _columns.Count || CanOverflow(false))
            {
                // The margins at the end count here, although they can disappear at the end of a
                // column.
                runs.Add(LayoutUnit.Max(result.Breaks!.BlockSize, result.Box.GetSize(_space.Direction).Block));
            }

            _unbreakableSize = LayoutUnit.Max(_unbreakableSize, result.UnbreakableSize);
            if (result.Breaks!.SpannerPath is { } path)
            {
                var isNew = _spannerPath is null;
                _spannerPath = path;
                if (forcedBreakCount > 0 && isNew)
                {
                    // Something could be beside the element, because the layout did not know about
                    // it before.
                    return false;
                }

                break;
            }

            if (result.Breaks.HasForcedBreak)
            {
                forcedBreakCount++;
            }

            token = result.FindBlockToken();
        }
        while (token is not null);

        if (_space.Fragmentainer is { HasKnownSize: false })
        {
            _builder.Breaks!.ReportUnbreakableSize(_unbreakableSize);
        }

        line.ContentSize = runs.LargestContentSize;
        LayoutUnit size;
        if (_unbreakableSize >= runs.LargestContentSize)
        {
            size = _unbreakableSize;
        }
        else
        {
            if (line.IsBalanced)
            {
                runs.DistributeBreaks(_columns.Count);
            }

            size = runs.LargestColumnSize;
        }

        line.ColumnSize = new LogicalSize(_columns.InlineSize, LimitColumnSize(size, line));
        return true;
    }

    // Balanced columns never are higher than the style and the page allow.
    private LayoutUnit LimitColumnSize(LayoutUnit size, ColumnLine line)
    {
        size = LayoutUnit.Max(size, _unbreakableSize);
        if (_isLimited)
        {
            size = LayoutUnit.Min(size, line.OuterSpace.ClampNegativeToZero());
        }

        // The layout of the table defines the height of a cell.
        if (_space.IsTableCell)
        {
            return size;
        }

        var edges = Edges.BlockSum;
        var resolver = new BlockSizeResolver(_space, _style, _builder.BorderPadding);
        var maximum = resolver.ResolveMaximum();
        var autoKeyword = _space.IsBlockStretched
            ? SizeKeyword.Stretch
            : SizeKeyword.FitContent;
        var fixedSize = resolver.ResolveMain(_style.LogicalHeight, autoKeyword);
        if (!fixedSize.IsIndefinite)
        {
            maximum = LayoutUnit.Min(maximum, fixedSize);
        }

        maximum = LayoutUnit.Max(maximum, resolver.ResolveMinimum());
        if (maximum != LayoutUnit.Maximum && !WrapsColumns)
        {
            maximum -= (_token?.ConsumedBlockSize ?? LayoutUnit.Zero) + GetContentOffset(line.Offset);
        }

        size = (LayoutUnit.Min(size + edges, maximum) - edges).ClampNegativeToZero();
        return HasRowSize
            ? LayoutUnit.Min(size, GetRemainingRowSize(line.Offset))
            : size;
    }
}
