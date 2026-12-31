// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Pagination;

// The box of a page, whose content area is the room for the document. Like other boxes, it can have
// margins, borders and paddings.
internal sealed class PageBox
{
    private readonly LayoutBlock _box;
    private readonly ConstraintSpace _space;
    private readonly BoxGeometry _geometry;

    public BoxStrut Margins { get; }

    // The size of the box with its borders and paddings
    public LogicalSize Size => _geometry.BorderBoxSize;

    public LogicalSize OuterSize => new(Size.Inline + Margins.InlineSum, Size.Block + Margins.BlockSum);

    public LogicalSize ContentSize => Size.Shrink(_geometry.BorderPadding);

    // The size is that of the page with its margins. If the style also defines a width or a height,
    // the result can be another one.
    public PageBox(LayoutTree tree, ComputedStyle style, LogicalSize size, LayoutUnit unprintableMargin)
    {
        const LogicalSides AllSides = LogicalSides.InlineStart | LogicalSides.InlineEnd | LogicalSides.BlockStart | LogicalSides.BlockEnd;
        _box = new LayoutBlock(tree, null, style);
        var builder = new ConstraintSpaceBuilder(style.Direction, true)
        {
            AvailableSize = size,
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            BlockAutoBehavior = AutoSizeBehavior.StretchImplicit,
        };
        _space = builder.Build();
        _space.PaperEdges = new PaperEdges(AllSides, unprintableMargin);
        _geometry = BoxSizes.ComputeInitialGeometry(_space, _box);
        var margins = BoxEdges.ComputeOwnMargins(_space, style);
        var freeInlineSize = size.Inline - Size.Inline - margins.InlineSum;
        var freeBlockSize = size.Block - Size.Block - margins.BlockSum;
        var isInlineStartAuto = style.GetMarginInlineStart(style).IsAuto;
        var isInlineEndAuto = style.GetMarginInlineEnd(style).IsAuto;
        var isBlockStartAuto = style.GetMarginBlockStart(style).IsAuto;
        var isBlockEndAuto = style.GetMarginBlockEnd(style).IsAuto;
        margins.InlineStart += GetAutoMargin(freeInlineSize, isInlineStartAuto, isInlineEndAuto);
        margins.InlineEnd += isInlineEndAuto
            ? freeInlineSize - GetAutoMargin(freeInlineSize, isInlineStartAuto, true)
            : LayoutUnit.Zero;
        margins.BlockStart += GetAutoMargin(freeBlockSize, isBlockStartAuto, isBlockEndAuto);
        margins.BlockEnd += isBlockEndAuto
            ? freeBlockSize - GetAutoMargin(freeBlockSize, isBlockStartAuto, true)
            : LayoutUnit.Zero;
        Margins = margins;
    }

    // The empty box, for the painter
    public BoxFragment CreateFragment()
    {
        var builder = new BoxFragmentBuilder(_box, _space, _geometry);
        return builder.Build().Box;
    }

    // The position of the content area in the box
    public PhysicalOffset GetContentOffset()
    {
        var edges = _box.Style.Direction.ToPhysical(_geometry.BorderPadding);
        return new PhysicalOffset(edges.Left, edges.Top);
    }

    // The margin at the start. Two automatic margins share the space, which can be negative.
    private static LayoutUnit GetAutoMargin(LayoutUnit freeSpace, bool isStartAuto, bool isEndAuto)
    {
        if (!isStartAuto)
        {
            return LayoutUnit.Zero;
        }

        return isEndAuto
            ? freeSpace / 2
            : freeSpace;
    }
}
