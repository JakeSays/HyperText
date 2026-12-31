// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Absolute;
using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Columns;

// Distributes the content of an element over columns. All of it is in an anonymous box, and each
// column is one fragment of this box. Elements with "column-span: all" are between the columns. See
// https://drafts.csswg.org/css-multicol-2/.
internal sealed partial class ColumnLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly LayoutBlock _content;
    private readonly ComputedStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly LogicalSize _childAvailableSize;
    private readonly ColumnSizes _columns;

    // Where the element continues, or null at its start
    private readonly BlockBreakToken? _token;

    // The place for the break, if an earlier layout has found it.
    private readonly EarlyBreak? _earlyBreak;

    // Whether the element is on a page or in another column, and its height is known.
    private readonly bool _isLimited;

    // The rest of the fixed height of the element, or an indefinite size
    private readonly LayoutUnit _remainingBlockSize;
    private LayoutUnit _intrinsicBlockSize;

    // The height of the highest piece of content in the current columns that must not break
    private LayoutUnit _unbreakableSize;

    // The way to the next element with "column-span: all", if the first layout of the current
    // columns found one.
    private SpannerPath? _spannerPath;

    // Whether content precedes, so the page can end here.
    private bool _hasSeparation;

    // How much of the last row with a fixed height is on this page if it continues on the next one
    private LayoutUnit _consumedRowSize;

    // The absolute boxes in the columns, or null if the element is on a page or in another column.
    // Then, they wait for the end of the outermost element or of the last page.
    private readonly ColumnBoxPaginator? _absoluteBoxes;

    // The gaps, or null if the style does not contain rules for them
    private readonly ColumnGapCollector? _gaps;

    // The number of the first gap between two rows on this page, and how many at the end of the
    // page are missing
    private readonly int _firstRowGap;
    private int _suppressedRowGapCount;

    // Which lines in the columns lose the space above or below their letters.
    private TextBoxTrims _textTrims;

    private BoxStrut Edges => _builder.ContentEdges;

    public ColumnLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input = default)
    {
        _box = box;
        _content = box.ColumnContent!;
        _style = box.Style;
        _space = space;
        _token = input.Token;
        _earlyBreak = input.EarlyBreak;
        _builder = new BoxFragmentBuilder(box, space, geometry, input);
        _textTrims = TextBoxTrimState.FindTrims(box, _builder, _token is { IsBreakInside: true });
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _columns = new ColumnSizes(_style, _childAvailableSize);
        _isLimited = space.Fragmentainer is { HasKnownSize: true };
        _remainingBlockSize = geometry.BorderBoxSize.Shrink(_builder.ContentEdges).Block;
        if (!_remainingBlockSize.IsIndefinite)
        {
            if (_token is not null && _isLimited)
            {
                _remainingBlockSize -= _token.ConsumedBlockSize;
            }

            _remainingBlockSize = _remainingBlockSize.ClampNegativeToZero();
        }

        if (box.IsListItem && _token is not { HasListMarker: false })
        {
            _builder.ListMarker = box.Marker;
        }

        if (!BoxBreaks.IsInvolved(space, _token))
        {
            var progression = ColumnSizes.GetProgression(_style, _childAvailableSize.Inline);
            _absoluteBoxes = new ColumnBoxPaginator(_content, _builder, progression);
        }

        if (_style.HasGapRule)
        {
            _gaps = new ColumnGapCollector(_columns, ColumnSizes.GetStyledCount(_style));
            _firstRowGap = (_token?.Data as ColumnContinuation)?.NextRowGap ?? 0;
        }
    }

    public static LayoutResult Layout(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return new ColumnLayoutAlgorithm(box, space, geometry, input).Layout();
    }

    // Measures the smallest and the largest useful width. The width of the columns in the style
    // also counts, and has priority over that of the content for the smallest one, as in an old
    // version of the standard.
    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        if (BoxSizes.FindContentIndependentSizes(_box, _builder.Edges) is { } independentSizes)
        {
            return independentSizes;
        }

        var style = _style.Column;
        var count = ColumnSizes.GetStyledCount(_style) ?? 1;
        var gaps = ColumnSizes.GetColumnGap(_style) * (count - 1);
        var space = new ConstraintSpaceBuilder(_space.Direction, true).Build();
        space.IsAnonymous = true;
        space.IsMeasuring = true;
        var ignoresContent = _box.Containment.HasFlag(Containment.InlineSize);
        var result = ignoresContent
            ? default
            : _content.ComputeMinMaxSizes(_space.Direction, ContentSizeKind.Content, space);
        var sizes = result.Sizes;
        if (style.ColumnWidth.IsAuto)
        {
            sizes.Minimum = (sizes.Minimum * count) + gaps;
        }
        else
        {
            var width = LayoutUnit.FromPixels(style.ColumnWidth.Number);
            sizes.Minimum = LayoutUnit.Min(sizes.Minimum, width);
            sizes.Maximum = LayoutUnit.Max(sizes.Maximum, width);
        }

        sizes.Maximum = (sizes.Maximum * count) + gaps;
        if (!ignoresContent)
        {
            sizes.Encompass(MeasureSpanners(_content));
        }

        sizes.Add(_builder.Edges.InlineSum);
        return new MinMaxSizesResult(sizes, result.DependsOnBlockConstraints);
    }

    // The elements with "column-span: all" are as wide as all columns together, so they do not
    // count for a single one.
    private MinMaxSizes MeasureSpanners(LayoutContainer container)
    {
        var sizes = default(MinMaxSizes);
        foreach (var node in container.Children)
        {
            if (node is not LayoutBox child)
            {
                continue;
            }

            if (child.IsSpanner)
            {
                var builder = new ConstraintSpaceBuilder(_style, child.Style, _box.Tree, true, true)
                {
                    AvailableBlockSize = _childAvailableSize.Block,
                };
                sizes.Encompass(BoxSizes.ComputeContribution(_style, child, builder.Build()).Sizes);
            }
            else if (!child.CreatesFormattingContext)
            {
                sizes.Encompass(MeasureSpanners(child));
            }
        }

        return sizes;
    }

    private LayoutResult Layout()
    {
        _builder.LineOffset = _space.FlowOffset.Line;
        _intrinsicBlockSize = Edges.BlockStart;
        if (!LayoutChildren())
        {
            return _builder.Abort(LayoutStatus.NeedsEarlierBreak);
        }

        _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, Edges.BlockStart);
        LayoutUnit? rowEnd = null;
        if (HasColumnHeight)
        {
            FillLastRow();
            rowEnd = _intrinsicBlockSize;
        }

        if (!BoxBreaks.HasEndEdge(_builder))
        {
            _builder.ClearEndEdge();
        }

        _intrinsicBlockSize += Edges.BlockEnd;
        var contentSize = _intrinsicBlockSize;
        SetBlockSize();
        AddUnusedMarker();
        var isResuming = _token is { IsBreakInside: true };
        if (BoxBreaks.IsInvolved(_space, _token))
        {
            // The columns already are at the best places, so the result does not matter.
            BoxBreaks.Finish(_builder);
            _intrinsicBlockSize = _builder.IntrinsicBlockSize;
        }

        if (_space.TableCell is { } cell)
        {
            _builder.IsHidden = cell.IsHidden || (cell.HidesIfEmpty && _builder.Children.Count == 0);
            if (!isResuming)
            {
                ContentAlignments.AlignTableCell(_builder, contentSize);
            }
        }
        else if (!isResuming && BoxBreaks.HasEndEdge(_builder))
        {
            ContentAlignments.Align(_builder, contentSize);
        }

        _absoluteBoxes?.Finish();
        OutOfFlowLayout.Run(_builder);
        var gaps = _gaps?.Create(_builder, _firstRowGap, rowEnd);
        _builder.Gaps = gaps;
        if (_space.Fragmentainer is not null)
        {
            var nextRowGap = _firstRowGap + (gaps?.RowGapCount ?? 0) + _suppressedRowGapCount;
            _builder.Breaks!.Data = new ColumnContinuation(_consumedRowSize, nextRowGap);
        }

        return _builder.Build();
    }

    // With the property "column-height", the last row is as high as all others.
    private void FillLastRow()
    {
        // Chromium does not know this, and creates an endless number of columns for an element
        // inside of others.
        var isRowOpen = _token?.Data is ColumnContinuation previous && previous.ConsumedRowSize > LayoutUnit.Zero;
        if (_token is { HasSeenAllChildren: true, ChildTokens.IsEmpty: true } && !isRowOpen)
        {
            return;
        }

        var remainingSize = GetRemainingRowSize(_intrinsicBlockSize);
        if (_isLimited)
        {
            // The end of the page can be in the gap after a row.
            remainingSize = remainingSize.ClampNegativeToZero();
            var space = (BoxBreaks.GetSpaceLeft(_builder, true) - _intrinsicBlockSize).ClampNegativeToZero();
            if (space < remainingSize)
            {
                if (_builder.Breaks!.HasSeenAllChildren)
                {
                    // Only the rest of the empty row is on the next page.
                    _consumedRowSize = RowSize - remainingSize + space;
                }

                remainingSize = space;
            }
        }

        if (remainingSize < RowSize)
        {
            _intrinsicBlockSize += remainingSize;
        }
    }

    private void SetBlockSize()
    {
        var isResuming = _token is { IsBreakInside: true };
        _intrinsicBlockSize = BoxSizes.AdjustIntrinsicBlockSize(_space, _box, _builder.ContentEdges, _intrinsicBlockSize, null, isResuming);
        var previousSize = isResuming
            ? _token!.ConsumedBlockSize
            : LayoutUnit.Zero;
        var inlineSize = _builder.InitialSize.Inline;
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _builder.TotalBorderPadding, previousSize + _intrinsicBlockSize, inlineSize);
        _builder.IntrinsicBlockSize = _intrinsicBlockSize;
        _builder.Size = new LogicalSize(inlineSize, blockSize);
    }
}
