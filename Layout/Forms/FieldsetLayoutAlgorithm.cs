// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Forms;

// Lays out a "fieldset" element: first the title in the upper border, and then the content below
// it.
internal sealed class FieldsetLayoutAlgorithm
{
    private readonly LayoutFieldset _box;
    private readonly ComputedStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borders;
    private readonly BoxStrut _padding;
    private readonly BoxStrut _borderPadding;
    private readonly LogicalSize _childAvailableSize;
    private readonly EarlyBreak? _earlyBreak;

    // Where the element continues on paper, or null at its start
    private readonly BlockBreakToken? _token;
    private LayoutUnit _intrinsicBlockSize;

    public FieldsetLayoutAlgorithm(LayoutFieldset box, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        _box = box;
        _style = box.Style;
        _space = space;
        _earlyBreak = input.EarlyBreak;
        _token = input.Token is { IsBreakInside: true }
            ? input.Token
            : null;
        _builder = new BoxFragmentBuilder(box, space, geometry, input);
        _borders = geometry.Border;
        _padding = geometry.Padding;
        _borderPadding = geometry.BorderPadding;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _intrinsicBlockSize = _builder.ContentEdges.BlockStart;
    }

    public LayoutResult Layout()
    {
        var contentSize = _builder.InitialSize.Shrink(_borders);
        var minimumSize = LayoutUnit.Zero;
        if (_box.Legend is { } legend)
        {
            // The title is on the first page, but it reduces the height for the content on all of
            // them.
            LayoutUnit legendSize;
            if (_token is { Data: LayoutUnit previousSize })
            {
                legendSize = previousSize;
            }
            else
            {
                LayoutLegend(legend);
                legendSize = _intrinsicBlockSize - _borders.BlockStart;
            }

            _builder.Breaks?.Data = legendSize;
            if (!_box.Containment.HasFlag(Containment.BlockSize))
            {
                minimumSize = _borderPadding.BlockSum + legendSize;
            }

            if (!contentSize.Block.IsIndefinite)
            {
                contentSize.Block = LayoutUnit.Max(contentSize.Block - legendSize, _padding.BlockSum);
            }
        }

        var isInvolved = BoxBreaks.IsInvolved(_space, _token);
        if (_token is { ChildTokens.IsEmpty: true, HasSeenAllChildren: true })
        {
            _builder.Breaks!.HasSeenAllChildren = true;
        }
        else if (!LayoutContent(contentSize))
        {
            return _builder.Abort(LayoutStatus.NeedsEarlierBreak);
        }

        var inlineSize = _builder.InitialSize.Inline;
        var previousBlockSize = _token?.ConsumedBlockSize ?? LayoutUnit.Zero;
        var intrinsicSize = BoxSizes.AdjustIntrinsicBlockSize(
            _space,
            _box,
            _borderPadding,
            _intrinsicBlockSize + _borders.BlockEnd,
            null,
            _token is not null);
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _builder.TotalBorderPadding, previousBlockSize + intrinsicSize, inlineSize);
        _builder.IntrinsicBlockSize = intrinsicSize;
        _builder.Size = new LogicalSize(inlineSize, LayoutUnit.Max(blockSize, minimumSize));
        if (isInvolved)
        {
            var status = BoxBreaks.Finish(_builder);
            if (status is not BreakStatus.Continue)
            {
                return _builder.Abort(status);
            }
        }

        OutOfFlowLayout.Run(_builder);

        // The height of the content depends on that of the element, so a percentage there counts as
        // one in the content.
        _builder.HasPercentageDescendant |= DependsOnPercentage(_style.LogicalHeight)
            || DependsOnPercentage(_style.LogicalMinHeight)
            || DependsOnPercentage(_style.LogicalMaxHeight);
        return _builder.Build();
    }

    public MinMaxSizesResult ComputeMinMaxSizes()
    {
        if (_box.Containment.HasFlag(Containment.InlineSize) && BoxSizes.FindContentIndependentSizes(_box, _borderPadding) is { } independentSizes)
        {
            return independentSizes;
        }

        var sizes = default(MinMaxSizes);
        if (_box.Legend is { } legend)
        {
            var legendSpace = CreateMeasureSpace(legend);
            legendSpace.AvailableBlockSize = LayoutUnit.Indefinite;
            var space = legendSpace.Build();
            sizes = BoxSizes.ComputeContribution(_style, legend, space).Sizes;
            sizes.Add(BoxEdges.ComputeMargins(space, legend.Style, _space.Direction).InlineSum);
        }

        // The padding is a part of the content, but not of the title.
        sizes.Add(_padding.InlineSum);
        var builder = CreateMeasureSpace(_box.Content);
        if (_box.Legend is null)
        {
            builder.BlockAutoBehavior = AutoSizeBehavior.StretchExplicit;
            builder.AvailableBlockSize = _builder.InitialSize.Shrink(_borders).Block;
        }
        else
        {
            // The height of the title is only known after the layout.
            builder.AvailableBlockSize = LayoutUnit.Indefinite;
        }

        builder.PercentageSize = _space.PercentageSize;
        var content = BoxSizes.ComputeContribution(_style, _box.Content, builder.Build());
        sizes.Encompass(content.Sizes);
        sizes.Add(_borders.InlineSum);
        return new MinMaxSizesResult(sizes, content.DependsOnBlockConstraints);
    }

    // The side of the border on which the title is. Automatic margins and the alignment of the text
    // decide about it.
    private static StaticEdge FindLegendEdge(ComputedStyle legend, ComputedStyle fieldset)
    {
        var isStartAuto = legend.GetMarginInlineStart(fieldset).IsAuto;
        var isEndAuto = legend.GetMarginInlineEnd(fieldset).IsAuto;
        if (isStartAuto)
        {
            return isEndAuto
                ? StaticEdge.Center
                : StaticEdge.End;
        }

        if (isEndAuto)
        {
            return StaticEdge.Start;
        }

        if (legend.Text.TextAlign is CssValueKeyword.Center)
        {
            return StaticEdge.Center;
        }

        var endAlignment = fieldset.Direction.IsRightToLeft
            ? CssValueKeyword.Left
            : CssValueKeyword.Right;
        return legend.Text.TextAlign == endAlignment
            ? StaticEdge.End
            : StaticEdge.Start;
    }

    // As in Chromium, every calculation counts.
    private static bool DependsOnPercentage(StyleLength length)
    {
        return length.HasPercentage || length.Calculation is not null;
    }

    private ConstraintSpaceBuilder CreateMeasureSpace(LayoutBox child)
    {
        return new ConstraintSpaceBuilder(_style, child.Style, child.Tree, true, true);
    }

    private void LayoutLegend(LayoutBox legend)
    {
        var percentageSize = BoxSizes.ComputeChildPercentageSize(_space, _box, _childAvailableSize);
        var margins = BoxEdges.ComputeMargins(legend.Style, percentageSize.Inline, _space.Direction);
        var builder = new ConstraintSpaceBuilder(_style, legend.Style, legend.Tree, true)
        {
            IsContainerMeasuring = _space.IsMeasuring,
            AvailableSize = _childAvailableSize,
            PercentageSize = percentageSize,
            SharesAnnotationSpace = _space.SharesAnnotationSpace,
        };
        var result = legend.Layout(builder.Build());
        var size = result.Fragment.GetSize(_space.Direction);

        // The title is in the middle of the border if this is higher. Otherwise, the title starts
        // at the upper edge of the element, and the border moves down when it is drawn.
        var blockOffset = (_borders.BlockStart - size.Block).ClampNegativeToZero() / 2;
        _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, blockOffset + size.Block + margins.BlockEnd);
        var inlineOffset = _borderPadding.InlineStart + margins.InlineStart;
        var freeSpace = _childAvailableSize.Inline - size.Inline;
        if (freeSpace > LayoutUnit.Zero)
        {
            inlineOffset += FindLegendEdge(legend.Style, _style) switch
            {
                StaticEdge.Start => LayoutUnit.Zero,
                StaticEdge.Center => freeSpace / 2,
                StaticEdge.End => freeSpace - margins.InlineEnd,
                _ => throw new InvalidOperationException("The edge is not defined."),
            };
        }

        _builder.AddResult(result, new LogicalOffset(inlineOffset, blockOffset));
    }

    // Returns false if an earlier break is better.
    private bool LayoutContent(LogicalSize size)
    {
        var content = _box.Content;
        if (_earlyBreak is not null && _earlyBreak.IsBefore(content))
        {
            ChildBreaks.AddBreakBefore(content, _builder, BreakAppeal.Perfect, false);
            UseRestOfPage();
            return true;
        }

        var token = _token?.ChildTokens is [BlockBreakToken contentToken, ..]
            ? contentToken
            : null;
        var result = LayoutContentBox(size, token);

        // If only the maximum height is known and the content is higher, the content scrolls within
        // this height.
        var maximumSize = size.Block.IsIndefinite
            ? new BlockSizeResolver(_space, _style, _borderPadding).ResolveMaximum()
            : LayoutUnit.Maximum;
        if (maximumSize != LayoutUnit.Maximum)
        {
            if (maximumSize > _padding.BlockSum)
            {
                maximumSize = LayoutUnit.Max(maximumSize - _intrinsicBlockSize - _borders.BlockEnd, _padding.BlockSum);
            }

            var totalSize = result.Fragment.GetSize(_space.Direction).Block + (token?.ConsumedBlockSize ?? LayoutUnit.Zero);
            if (totalSize >= maximumSize || _token is { IsAtBlockEnd: true })
            {
                result = LayoutContentBox(new LogicalSize(size.Inline, maximumSize), token);
            }
        }

        if (_space.Fragmentainer is not null && _earlyBreak is null)
        {
            var status = ChildBreaks.BreakBeforeIfNecessary(
                content,
                result,
                _builder,
                BoxBreaks.GetOffset(_builder, true) + _intrinsicBlockSize,
                false);
            if (status is BreakStatus.BrokeBefore)
            {
                UseRestOfPage();
                return true;
            }

            if (status is not BreakStatus.Continue)
            {
                return false;
            }
        }

        var box = result.Box;
        _builder.AddResult(result, new LogicalOffset(_borders.InlineStart, _intrinsicBlockSize));
        if (box.FirstLineBaseline is { } first)
        {
            _builder.FirstBaseline = _intrinsicBlockSize + first;
        }

        if (box.LastLineBaseline is { } last)
        {
            _builder.LastBaseline = _intrinsicBlockSize + last;
        }

        _builder.UsesLastBaseline |= box.UsesLastBaseline;
        _intrinsicBlockSize += box.GetSize(_space.Direction).Block;
        _builder.Breaks?.HasSeenAllChildren = true;
        return true;
    }

    // Nothing else can be on the rest of the page, so it belongs to the element.
    private void UseRestOfPage()
    {
        _intrinsicBlockSize += (BoxBreaks.GetSpaceLeft(_builder, true) - _intrinsicBlockSize).ClampNegativeToZero();
    }

    private LayoutResult LayoutContentBox(LogicalSize size, BlockBreakToken? token)
    {
        var content = _box.Content;
        var builder = new ConstraintSpaceBuilder(_style, content.Style, content.Tree, true)
        {
            IsContainerMeasuring = _space.IsMeasuring,
            AvailableSize = size,
            PercentageSize = _space.PercentageSize,
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            IsFixedBlockSize = !size.Block.IsIndefinite,
            SharesAnnotationSpace = _space.SharesAnnotationSpace,
        };
        var space = builder.Build();
        space.UsesInlineBlockBaseline = _space.UsesInlineBlockBaseline;
        if (_space.IsFragmentationDisabled)
        {
            space = space.CloneWithoutFragmentation();
        }

        space.Fragmentainer = ChildBreaks.CreateSpace(_builder, content, _intrinsicBlockSize);
        return content.Layout(space, new BreakInput(token, _earlyBreak?.FindInside(content)));
    }
}
