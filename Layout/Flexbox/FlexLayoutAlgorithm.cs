// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Flexbox;

// Lays out a flexbox: a row or a column of items that share the free space.
internal sealed partial class FlexLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly ComputedStyle _style;
    private readonly FlexStyle _flex;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;

    // The border and the padding together with the room for scroll bars
    private readonly BoxStrut _edges;
    private readonly LogicalSize _childAvailableSize;
    private readonly LogicalSize _percentageSize;
    private readonly LayoutUnit _itemGap;
    private readonly LayoutUnit _lineGap;

    // The gaps for the rules between the items, or null if the style lacks such rules
    private readonly List<FlexGapLine>? _gapLines;

    // The gap between two lines together with the space that the alignment adds
    private LayoutUnit _usedLineGap;

    // The lines with their items if the flexbox can break, or null. Then, the layout of each page
    // follows after this one.
    private List<FlexPartLine>? _partLines;

    // The values of "break-before" and "break-after" between the lines, or null if the flexbox is
    // not on paper
    private CssValueKeyword[]? _breakValues;

    // Whether the sizes of the items are wrong because of scroll bars that were not there before.
    private bool _hasNewScrollbars;

    public FlexStyle Flex => _flex;

    public bool IsCrossSizeDefinite => _flex.IsColumn || HasDefiniteBlockSize;

    public bool HasDefiniteBlockSize => !_childAvailableSize.Block.IsIndefinite;

    public FlexLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry)
    {
        _box = box;
        _style = box.Style;
        _flex = new FlexStyle(_style);
        _space = space;
        _builder = new BoxFragmentBuilder(box, space, geometry);
        _borderPadding = geometry.BorderPadding;
        _edges = geometry.Edges;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _percentageSize = BoxSizes.ComputeChildPercentageSize(space, box, _childAvailableSize);
        var rowGap = ResolveGap(_style.Flex.RowGap, _percentageSize.Block);
        var columnGap = ResolveGap(_style.Flex.ColumnGap, _percentageSize.Inline);
        _itemGap = _flex.IsColumn
            ? rowGap
            : columnGap;
        _lineGap = _flex.IsColumn
            ? columnGap
            : rowGap;
        _gapLines = _style.HasGapRule
            ? []
            : null;
    }

    public static LayoutResult Layout(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        var algorithm = new FlexLayoutAlgorithm(box, space, geometry);
        var result = algorithm.LayoutOnce(geometry, input);
        if (!algorithm._hasNewScrollbars)
        {
            return result;
        }

        // The second layout knows the scroll bars from the beginning, and they stay as they are.
        var freezer = box.Tree.ScrollbarFreezer;
        freezer.Enter();
        try
        {
            return new FlexLayoutAlgorithm(box, space, geometry).LayoutOnce(geometry, input);
        }
        finally
        {
            freezer.Leave();
        }
    }

    private LayoutResult LayoutOnce(BoxGeometry geometry, BreakInput input)
    {
        return BoxBreaks.IsInvolved(_space, input.Token)
            ? LayoutPart(geometry, input)
            : Layout();
    }

    // Lays out the part of the flexbox on one page. If a break makes an item higher than its line,
    // this starts again with a higher line.
    private LayoutResult LayoutPart(BoxGeometry geometry, BreakInput input)
    {
        var previous = input.Token is { IsBreakInside: true, Data: FlexContinuation continuation }
            ? continuation
            : Prepare();
        Dictionary<int, LayoutUnit>? growth = null;
        while (true)
        {
            var layout = new FlexPartLayout(this, new BoxFragmentBuilder(_box, _space, geometry, input), previous, input.EarlyBreak, growth);
            if (layout.Layout() is { } result)
            {
                return result;
            }

            growth = layout.NewGrowth;
        }
    }

    // Finds the place of all items as if pages did not exist.
    private FlexContinuation Prepare()
    {
        _partLines = [];
        var absoluteBoxes = new List<LayoutBox>();
        var lines = CreateLines(CreateItems(FlexPhase.Layout, absoluteBoxes), FlexPhase.Layout);
        var intrinsicSize = ComputeIntrinsicBlockSize(lines);
        PlaceAllLines(lines, intrinsicSize);
        return new FlexContinuation(
            _partLines,
            [.. _breakValues!],
            absoluteBoxes,
            _usedLineGap,
            _builder.HasPercentageDescendant,
            intrinsicSize);
    }

    private LayoutUnit PlaceAllLines(List<FlexLine> lines, LayoutUnit intrinsicSize)
    {
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);
        if (_flex.IsWrapReversed)
        {
            lines.Reverse();
        }

        _box.ReadingItems = FindReadingItems(lines);
        if (_partLines is not null || _space.IsFragmentationDisabled)
        {
            var placeCount = _flex.IsColumn
                ? 2
                : lines.Count + 1;
            _breakValues = new CssValueKeyword[placeCount];
            Array.Fill(_breakValues, CssValueKeyword.Auto);
        }

        PlaceLines(lines, blockSize);
        return blockSize;
    }

    // The lines are in the order on the screen. The result is null if the document does not define
    // an order for the reader.
    private List<LayoutBox>? FindReadingItems(List<FlexLine> lines)
    {
        var flow = _style.Rare.ReadingFlow;
        if (flow is not (CssValueKeyword.FlexFlow or CssValueKeyword.FlexVisual))
        {
            return null;
        }

        var isVisual = flow is CssValueKeyword.FlexVisual;
        var items = new List<LayoutBox>();
        for (var i = 0; i < lines.Count; i++)
        {
            var lineIndex = _flex.IsWrapReversed && !isVisual
                ? lines.Count - 1 - i
                : i;
            var line = lines[lineIndex].Items;
            for (var j = 0; j < line.Count; j++)
            {
                var itemIndex = _flex.IsReversed && isVisual
                    ? line.Count - 1 - j
                    : j;
                items.Add(line[itemIndex].Box);
            }
        }

        return items;
    }

    private LayoutResult Layout()
    {
        var absoluteBoxes = new List<LayoutBox>();
        var items = CreateItems(FlexPhase.Layout, absoluteBoxes);
        var lines = CreateLines(items, FlexPhase.Layout);
        var intrinsicSize = ComputeIntrinsicBlockSize(lines);
        var blockSize = PlaceAllLines(lines, intrinsicSize);
        if (_breakValues is not null)
        {
            _builder.Breaks!.ReplaceBreakValues(_breakValues[0], _breakValues[^1]);
        }

        _builder.IntrinsicBlockSize = intrinsicSize;
        _builder.Size = new LogicalSize(_builder.InitialSize.Inline, blockSize);
        if (_gapLines is { Count: > 0 })
        {
            ImmutableArray<int> gapCounts = [.. _gapLines.Select(static line => line.GapCount)];
            _builder.Gaps = _flex.IsColumn
                ? new FlexGaps(_flex, _gapLines, _usedLineGap, _edges.BlockStart, blockSize - _edges.BlockEnd, gapCounts)
                : new FlexGaps(_flex, _gapLines, _usedLineGap, _edges.InlineStart, _builder.Size.Inline - _edges.InlineEnd, gapCounts);
        }

        foreach (var box in absoluteBoxes)
        {
            AddAbsoluteBox(_builder, box, blockSize, LayoutUnit.Zero);
        }

        OutOfFlowLayout.Run(_builder);
        return _builder.Build();
    }

    private static LayoutUnit ResolveGap(StyleLength gap, LayoutUnit percentageBase)
    {
        if (gap.IsKeyword)
        {
            return LayoutUnit.Zero;
        }

        return gap.HasPercentage && percentageBase.IsIndefinite
            ? gap.ToLayoutUnit(LayoutUnit.Zero)
            : gap.ToLayoutUnit(percentageBase);
    }

    // The room for the items along a line. For a column that lacks a height, this is the height of
    // the content.
    private LayoutUnit ComputeMainSize(LayoutUnit contentSize)
    {
        if (!_flex.IsColumn)
        {
            return _childAvailableSize.Inline;
        }

        var intrinsicSize = contentSize.IsIndefinite
            ? contentSize
            : contentSize + _edges.BlockSum;
        var size = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, intrinsicSize, _builder.InitialSize.Inline);
        if (!size.IsIndefinite)
        {
            return (size - _edges.BlockSum).ClampNegativeToZero();
        }

        var maximum = BoxSizes.ComputeInitialMinMaxBlockSizes(_space, _box, _borderPadding).Maximum;
        return maximum == LayoutUnit.Maximum
            ? maximum
            : (maximum - _edges.BlockSum).ClampNegativeToZero();
    }

    private List<FlexLine> CreateLines(List<FlexItem> items, FlexPhase phase)
    {
        var lineSize = ComputeMainSize(LayoutUnit.Indefinite);
        var lines = BreakLines(items, lineSize);
        var contentSize = lines.Count == 0
            ? LayoutUnit.Zero
            : LayoutUnit.Max(LayoutUnit.Zero, lines.Max(static line => line.HypotheticalSize));
        var mainSize = ComputeMainSize(contentSize);
        var definiteCrossSize = FindDefiniteCrossSize();
        foreach (var line in lines)
        {
            LineFlexer.Run(line, mainSize, _itemGap);
            MeasureLine(line, mainSize, definiteCrossSize, phase);
        }

        return lines;
    }

    private List<FlexLine> BreakLines(List<FlexItem> items, LayoutUnit lineSize)
    {
        return _flex.BalancedLineCount is { } count
            ? FlexLineBreaker.BreakBalanced(items, lineSize, _itemGap, count)
            : FlexLineBreaker.Break(items, lineSize, _itemGap, _flex.HasSeveralLines);
    }

    // A single line is as high as the flexbox, if its height does not depend on the content.
    private LayoutUnit? FindDefiniteCrossSize()
    {
        if (_flex.HasSeveralLines)
        {
            return null;
        }

        if (_flex.IsColumn)
        {
            return _childAvailableSize.Inline.IsIndefinite
                ? null
                : _childAvailableSize.Inline;
        }

        var hasAutomaticMinimum = _style.LogicalAspectRatio is not null && !_style.IsScrollableBlock && _style.LogicalMinHeight.HasAuto;
        var dependsOnContent = SizeKeywords.IsContent(SizeKeywords.Find(_style.LogicalMinHeight))
            || SizeKeywords.IsContent(SizeKeywords.Find(_style.LogicalMaxHeight));
        return _childAvailableSize.Block.IsIndefinite || hasAutomaticMinimum || dependsOnContent
            ? null
            : _childAvailableSize.Block;
    }

    // Finds the height of a line, and the free space that remains between its items.
    private void MeasureLine(FlexLine line, LayoutUnit mainSize, LayoutUnit? definiteCrossSize, FlexPhase phase)
    {
        var freeSpace = mainSize - (_itemGap * (line.Items.Count - 1));
        var crossSize = LayoutUnit.Zero;
        LayoutUnit? majorDescent = null;
        LayoutUnit? minorDescent = null;
        foreach (var item in line.Items)
        {
            freeSpace -= item.FlexedMarginBoxSize;
            line.AutoMarginCount += item.AutoMarginCount;
            if (!item.HasBaselineAlignment && definiteCrossSize is not null)
            {
                continue;
            }

            var itemSize = MeasureCrossSize(item, phase, out var result);
            var marginSize = itemSize + item.Margins.CrossSum;
            if (item.HasBaselineAlignment)
            {
                var ascent = result is null
                    ? ComputeAscent(item, Baselines.Synthesize(item.BaselineDirection, _style, itemSize), itemSize)
                    : ComputeAscent(item, result.Box);
                var descent = marginSize - ascent;
                if (item.IsInMajorBaselineGroup)
                {
                    line.MajorBaseline = Max(line.MajorBaseline, ascent);
                    majorDescent = Max(majorDescent, descent);
                    marginSize = line.MajorBaseline.Value + majorDescent.Value;
                }
                else
                {
                    line.MinorBaseline = Max(line.MinorBaseline, ascent);
                    minorDescent = Max(minorDescent, descent);
                    marginSize = line.MinorBaseline.Value + minorDescent.Value;
                }
            }

            crossSize = LayoutUnit.Max(crossSize, marginSize);
        }

        line.FreeSpace = freeSpace;
        line.CrossSize = definiteCrossSize ?? crossSize;

        static LayoutUnit Max(LayoutUnit? first, LayoutUnit second)
        {
            return first is { } value
                ? LayoutUnit.Max(value, second)
                : second;
        }
    }

    private LayoutUnit MeasureCrossSize(FlexItem item, FlexPhase phase, out LayoutResult? result)
    {
        result = null;
        var box = item.Box;
        var space = CreateItemSpace(box, item.Alignment, item.IsInitialBlockSizeIndefinite, item.MaximumContribution, item.FlexedBorderBoxSize);
        var borderPadding = BoxEdges.ComputeBorders(space, box) + BoxEdges.ComputePadding(space, box.Style);
        var isMainAxisInline = box.Style.Direction.IsHorizontal == _flex.IsHorizontal;
        if (box is LayoutReplaced replaced)
        {
            var size = ReplacedSizes.Compute(replaced, space, borderPadding);
            return isMainAxisInline
                ? size.Block
                : size.Inline;
        }

        if (!isMainAxisInline)
        {
            return BoxSizes.ComputeInlineSize(space, box, borderPadding);
        }

        if (phase is FlexPhase.MeasureColumns)
        {
            return item.MaximumContribution!.Value;
        }

        result = box.Layout(space);
        return _flex.IsHorizontal
            ? result.Fragment.Size.Height
            : result.Fragment.Size.Width;
    }

    // The distance of the baseline from the edge of the line that the group of the item counts from
    private LayoutUnit ComputeAscent(FlexItem item, BoxFragment fragment)
    {
        var baseline = Baselines.GetBaseline(fragment, item.BaselineDirection, _style, item.Alignment is CssValueKeyword.Last);
        return ComputeAscent(item, baseline, fragment.GetSize(item.BaselineDirection).Block);
    }

    private LayoutUnit ComputeAscent(FlexItem item, LayoutUnit baseline, LayoutUnit blockSize)
    {
        var distance = _flex.IsWrapReversed != (item.Alignment is CssValueKeyword.Last)
            ? blockSize - baseline
            : baseline;
        return item.IsInMajorBaselineGroup
            ? item.Margins.CrossStart + distance
            : item.Margins.CrossEnd + distance;
    }

    private LayoutUnit ComputeIntrinsicBlockSize(List<FlexLine> lines)
    {
        var size = _edges.BlockSum;
        if (lines.Count == 0)
        {
            if (_box.HasLineIfEmpty)
            {
                size += _box.FindLineHeight();
            }
        }
        else if (_flex.IsColumn)
        {
            size += LayoutUnit.Max(LayoutUnit.Zero, lines.Max(static line => line.HypotheticalSize));
        }
        else
        {
            foreach (var line in lines)
            {
                size += line.CrossSize;
            }

            size += _lineGap * (lines.Count - 1);
        }

        return BoxSizes.AdjustIntrinsicBlockSize(_space, _box, _edges, size);
    }

    private void PlaceLines(List<FlexLine> lines, LayoutUnit blockSize)
    {
        if (lines.Count == 0)
        {
            return;
        }

        var alignment = BoxAlignment.Create(_style.Flex.AlignContent);
        var contentSize = _flex.IsColumn
            ? _builder.InitialSize.Inline - _edges.InlineSum
            : blockSize - _edges.BlockSum;
        contentSize = contentSize.ClampNegativeToZero();
        var freeSpace = contentSize - (_lineGap * (lines.Count - 1));
        foreach (var line in lines)
        {
            freeSpace -= line.CrossSize;
        }

        if (!_flex.HasSeveralLines)
        {
            lines[0].CrossSize = contentSize;
            freeSpace = LayoutUnit.Zero;
        }
        else if (freeSpace >= LayoutUnit.Zero && (alignment.IsNormal || alignment.Position is CssValueKeyword.Stretch))
        {
            var share = new SizeDiffuser(freeSpace, lines.Count);
            foreach (var line in lines)
            {
                line.CrossSize += share.Next();
            }

            freeSpace = LayoutUnit.Zero;
        }

        var spaceBetween = FlexAlignments.GetSpaceBetween(alignment, freeSpace, lines.Count);
        _usedLineGap = _lineGap + spaceBetween.BaseSize;
        var offset = _flex.IsColumn
            ? _edges.InlineStart
            : _edges.BlockStart;
        offset += FlexAlignments.GetStartOffset(alignment, freeSpace, lines.Count, _flex.IsWrapReversed);
        var baselines = new FlexBaselines(_style);
        for (var i = 0; i < lines.Count; i++)
        {
            _partLines?.Add(new FlexPartLine(offset, lines[i].CrossSize));
            PlaceItems(lines[i], i, offset, baselines, i == lines.Count - 1);
            offset += lines[i].CrossSize + spaceBetween.Next() + _lineGap;
        }

        if (_box.Traits is { HidesBaseline: true })
        {
            return;
        }

        _builder.FirstBaseline = baselines.First;
        _builder.LastBaseline = baselines.Last;
    }

    private void PlaceItems(FlexLine line, int lineIndex, LayoutUnit crossOffset, FlexBaselines baselines, bool isLastLine)
    {
        var isFirstLine = lineIndex == 0;
        if (!_flex.IsColumn)
        {
            baselines.AddLine(line, crossOffset, isFirstLine, isLastLine);
        }

        // Automatic margins use up all of the free space, so nothing remains for the alignment.
        var hasAutoMargins = line.AutoMarginCount > 0 && line.FreeSpace > LayoutUnit.Zero;
        var autoMargin = hasAutoMargins
            ? new SizeDiffuser(line.FreeSpace, line.AutoMarginCount)
            : new SizeDiffuser();
        var freeSpace = hasAutoMargins
            ? LayoutUnit.Zero
            : line.FreeSpace;
        var alignment = _flex.ResolveJustifyContent();
        var spaceBetween = FlexAlignments.GetSpaceBetween(alignment, freeSpace, line.Items.Count);
        var mainOffset = _flex.IsColumn
            ? _edges.BlockStart
            : _edges.InlineStart;
        mainOffset += FlexAlignments.GetStartOffset(alignment, freeSpace, line.Items.Count, _flex.IsReversed);
        var gapLine = _gapLines is null
            ? null
            : new FlexGapLine(crossOffset, crossOffset + line.CrossSize, lineIndex);
        for (var i = 0; i < line.Items.Count; i++)
        {
            var itemIndex = _flex.IsReversed
                ? line.Items.Count - 1 - i
                : i;
            var item = line.Items[itemIndex];
            var space = CreateItemSpace(item.Box, item.Alignment, item.IsInitialBlockSizeIndefinite, null, item.FlexedBorderBoxSize, line.CrossSize);
            if (_breakValues is not null && !item.Box.IsMonolithic)
            {
                space = space.CloneWithoutFragmentation();
            }

            var result = item.Box.Layout(space);
            _hasNewScrollbars |= item.HasNewScrollbars;
            AddBreakValues(result, lineIndex, i, line.Items.Count);
            var size = result.Fragment.GetSize(_space.Direction);
            var crossSize = _flex.IsColumn
                ? size.Inline
                : size.Block;
            var crossSpace = line.CrossSize - crossSize - item.Margins.CrossSum;
            var margins = ResolveAutoMargins(item, crossSpace, autoMargin);
            mainOffset += margins.MainStart;
            var itemOffset = crossOffset + margins.CrossStart + GetCrossOffset(item, line, crossSpace, result.Box);
            var offset = _flex.IsColumn
                ? new LogicalOffset(itemOffset, mainOffset)
                : new LogicalOffset(mainOffset, itemOffset);
            var gap = spaceBetween.Next() + _itemGap;
            if (_partLines is not null)
            {
                var marginAfter = _flex.IsColumn
                    ? margins.MainEnd
                    : margins.CrossEnd;
                if (i == 0)
                {
                    _partLines[lineIndex].ItemGap = gap;
                }

                _partLines[lineIndex].Items.Add(new FlexPartItem(item, offset, marginAfter, size.Block, result.HasPercentageDescendant));
            }
            else
            {
                _builder.AddResult(result, offset);
                baselines.AddItem(result.Box, offset.Block, isFirstLine, isLastLine);
                gapLine?.AddItem(mainOffset, gap, i, i > 0);
            }

            mainOffset += item.FlexedBorderBoxSize + margins.MainEnd + gap;
        }

        if (gapLine is not null)
        {
            _gapLines!.Add(gapLine);
        }
    }

    // The values of the items count for their whole line. In columns, only the first and the last
    // items matter, for the flexbox itself.
    private void AddBreakValues(LayoutResult result, int lineIndex, int itemIndex, int itemCount)
    {
        if (_breakValues is null)
        {
            return;
        }

        var style = result.Fragment.Style.Column;
        var before = BreakValues.Join(style.BreakBefore, result.Breaks?.BreakBefore ?? CssValueKeyword.Auto);
        var after = BreakValues.Join(style.BreakAfter, result.Breaks?.BreakAfter ?? CssValueKeyword.Auto);
        if (!_flex.IsColumn)
        {
            _breakValues[lineIndex] = BreakValues.Join(_breakValues[lineIndex], before);
            _breakValues[lineIndex + 1] = BreakValues.Join(_breakValues[lineIndex + 1], after);
            return;
        }

        if (itemIndex == 0)
        {
            _breakValues[0] = BreakValues.Join(_breakValues[0], before);
        }

        if (itemIndex == itemCount - 1)
        {
            _breakValues[1] = BreakValues.Join(_breakValues[1], after);
        }
    }

    private FlexEdges ResolveAutoMargins(FlexItem item, LayoutUnit crossSpace, SizeDiffuser autoMargin)
    {
        var style = item.Box.Style;
        var margins = item.Margins;
        var crossStart = CssLogicalSide.BlockStart;
        var crossEnd = CssLogicalSide.BlockEnd;
        var mainStart = CssLogicalSide.InlineStart;
        var mainEnd = CssLogicalSide.InlineEnd;
        if (_flex.IsColumn)
        {
            crossStart = CssLogicalSide.InlineStart;
            crossEnd = CssLogicalSide.InlineEnd;
            mainStart = CssLogicalSide.BlockStart;
            mainEnd = CssLogicalSide.BlockEnd;
        }

        var isCrossStartAuto = GetMargin(style, crossStart).IsAuto;
        var isCrossEndAuto = GetMargin(style, crossEnd).IsAuto;
        var space = crossSpace.ClampNegativeToZero();
        if (isCrossStartAuto && isCrossEndAuto)
        {
            margins.CrossStart = space / 2;
            margins.CrossEnd = space / 2;
        }
        else if (isCrossStartAuto)
        {
            margins.CrossStart = space;
        }
        else if (isCrossEndAuto)
        {
            margins.CrossEnd = space;
        }

        if (GetMargin(style, mainStart).IsAuto)
        {
            margins.MainStart = autoMargin.Next();
        }

        if (GetMargin(style, mainEnd).IsAuto)
        {
            margins.MainEnd = autoMargin.Next();
        }

        return margins;
    }

    private StyleLength GetMargin(ComputedStyle style, CssLogicalSide side)
    {
        return style.GetMargin(_space.Direction.Resolve(side));
    }

    // The distance between the margin of the item and the start of its line
    private LayoutUnit GetCrossOffset(FlexItem item, FlexLine line, LayoutUnit crossSpace, BoxFragment fragment)
    {
        var space = _flex.IsSafe(item.Box.Style)
            ? crossSpace.ClampNegativeToZero()
            : crossSpace;
        switch (item.Alignment)
        {
            case CssValueKeyword.Center:
                return space / 2;
            case CssValueKeyword.FlowStart:
                return LayoutUnit.Zero;
            case CssValueKeyword.FlowEnd:
                return space;
            case CssValueKeyword.Stretch:
                return _flex.IsWrapReversed
                    ? space
                    : LayoutUnit.Zero;
            case CssValueKeyword.Baseline:
            case CssValueKeyword.Last:
                var ascent = ComputeAscent(item, fragment);
                return item.IsInMajorBaselineGroup
                    ? line.MajorBaseline!.Value - ascent
                    : space - (line.MinorBaseline!.Value - ascent);
            default:
                throw new InvalidOperationException($"The alignment '{item.Alignment}' is not defined.");
        }
    }

    // Finds the edges of the flexbox that an absolute child relates to.
    public void FindStaticEdges(LayoutBox box, out StaticEdge inlineEdge, out StaticEdge blockEdge)
    {
        var mainEdge = FlexAlignments.FindMainEdge(_flex.ResolveJustifyContent(), _flex.IsReversed);
        var crossEdge = FlexAlignments.FindCrossEdge(_flex.ResolveAlignSelf(box.OriginalStyle, true), _flex.IsWrapReversed);
        inlineEdge = _flex.IsColumn
            ? crossEdge
            : mainEdge;
        blockEdge = _flex.IsColumn
            ? mainEdge
            : crossEdge;
    }

    // The first size is that of the whole flexbox, and the second one that on the pages before.
    public void AddAbsoluteBox(BoxFragmentBuilder builder, LayoutBox box, LayoutUnit blockSize, LayoutUnit previousSize)
    {
        FindStaticEdges(box, out var inlineEdge, out var blockEdge);
        var size = new LogicalSize(builder.InitialSize.Inline, blockSize).Shrink(_edges);
        var offset = new LogicalOffset(
            _edges.InlineStart + GetEdgeOffset(inlineEdge, size.Inline),
            _edges.BlockStart + GetEdgeOffset(blockEdge, size.Block) - previousSize);
        builder.AddAbsoluteBox(box, new StaticPosition(offset, inlineEdge, blockEdge, _flex.IsColumn));
    }

    private static LayoutUnit GetEdgeOffset(StaticEdge edge, LayoutUnit size)
    {
        return edge switch
        {
            StaticEdge.Start => LayoutUnit.Zero,
            StaticEdge.Center => size / 2,
            StaticEdge.End => size,
            _ => throw new ArgumentOutOfRangeException(nameof(edge), edge, "The edge is not defined."),
        };
    }

    // The space for an item. Before its line has a height, every layout is only a measurement.
    public ConstraintSpace CreateItemSpace(
        LayoutBox box,
        CssValueKeyword alignment,
        bool isInitialBlockSizeIndefinite,
        LayoutUnit? inlineSize = null,
        LayoutUnit? mainSize = null,
        LayoutUnit? lineCrossSize = null)
    {
        var builder = new ConstraintSpaceBuilder(_style, box.Style, _box.Tree, true, lineCrossSize is null) { IsContainerMeasuring = _space.IsMeasuring };
        var availableSize = _childAvailableSize;
        var percentageSize = _percentageSize;
        if (_flex.BalancedLineCount is { } count)
        {
            availableSize = DivideCrossSize(availableSize, count);
        }

        if (_flex.IsColumn)
        {
            if (inlineSize is { } knownSize)
            {
                availableSize.Inline = knownSize;
                builder.IsFixedInlineSize = true;
            }
            else
            {
                availableSize.Inline = lineCrossSize ?? availableSize.Inline;
            }

            if (mainSize is { } finalSize)
            {
                availableSize.Block = finalSize;
                builder.IsFixedBlockSize = true;
            }
        }
        else
        {
            availableSize.Block = lineCrossSize ?? availableSize.Block;
            if (mainSize is { } finalSize)
            {
                availableSize.Inline = finalSize;
                builder.IsFixedInlineSize = true;
            }
        }

        var hasCrossSize = lineCrossSize is not null || (!_flex.HasSeveralLines && IsCrossSizeDefinite);
        if (hasCrossSize && alignment is CssValueKeyword.Stretch)
        {
            if (_flex.IsColumn)
            {
                builder.InlineAutoBehavior = AutoSizeBehavior.StretchExplicit;
            }
            else
            {
                builder.BlockAutoBehavior = AutoSizeBehavior.StretchExplicit;
            }
        }

        if (isInitialBlockSizeIndefinite)
        {
            builder.IsInitialBlockSizeIndefinite = true;
            if (mainSize is null)
            {
                availableSize.Block = LayoutUnit.Indefinite;
                percentageSize.Block = LayoutUnit.Indefinite;
            }
        }

        builder.AvailableSize = availableSize;
        builder.PercentageSize = percentageSize;
        builder.SharesAnnotationSpace = _space.SharesAnnotationSpace;
        return builder.Build();
    }

    private LogicalSize DivideCrossSize(LogicalSize size, int count)
    {
        var gaps = _lineGap * (count - 1);
        if (_flex.IsColumn)
        {
            if (!size.Inline.IsIndefinite)
            {
                size.Inline = (size.Inline - gaps) / count;
            }
        }
        else if (!size.Block.IsIndefinite)
        {
            size.Block = (size.Block - gaps) / count;
        }

        return size;
    }
}
