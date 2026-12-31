// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style.Pagination;

namespace HyperText.Layout.Pagination;

// Lays out the boxes in the margins of a page, for example with the number of the page. Everything
// here is in CSS pixels of the paper.
internal sealed class PageMarginLayout
{
    private const int BoxesPerEdge = 3;

    // The positions of the boxes at an edge
    private const int Start = 0;
    private const int Center = 1;
    private const int End = 2;

    private readonly LayoutTree _tree;
    private readonly PageStyles _styles;
    private readonly PageCounters _counters;
    private readonly LayoutUnit _unprintableMargin;
    private readonly PageFragment _page;
    private readonly CssWritingDirection _direction;
    private readonly ImmutableArray<FragmentLink>.Builder _boxes = ImmutableArray.CreateBuilder<FragmentLink>();

    public PageMarginLayout(LayoutTree tree, PageStyles styles, PageCounters counters, LayoutUnit unprintableMargin, PageFragment page)
    {
        _tree = tree;
        _styles = styles;
        _counters = counters;
        _unprintableMargin = unprintableMargin;
        _page = page;
        _direction = page.Style.Direction;
    }

    // The result is in the order of drawing, clockwise from the corner at the top left.
    public ImmutableArray<FragmentLink> Run()
    {
        var paper = _page.PaperSize;
        var margins = _page.Margins;
        var leftWidth = margins.Left.ClampNegativeToZero();
        var rightWidth = margins.Right.ClampNegativeToZero();
        var topHeight = margins.Top.ClampNegativeToZero();
        var bottomHeight = margins.Bottom.ClampNegativeToZero();
        var right = paper.Width - margins.Right;
        var bottom = paper.Height - margins.Bottom;
        var width = paper.Width - margins.HorizontalSum;
        var height = paper.Height - margins.VerticalSum;
        _counters.EnterPage(_page.Style);
        AddCorner(PageMarginSlot.TopLeftCorner, CreateRect(default, default, leftWidth, topHeight), PaperSides.Top | PaperSides.Left);
        AddEdge(
            [PageMarginSlot.TopLeft, PageMarginSlot.TopCenter, PageMarginSlot.TopRight],
            CreateRect(margins.Left, default, width, topHeight),
            PaperSides.Top);
        AddCorner(PageMarginSlot.TopRightCorner, CreateRect(right, default, rightWidth, topHeight), PaperSides.Top | PaperSides.Right);
        AddEdge(
            [PageMarginSlot.RightTop, PageMarginSlot.RightMiddle, PageMarginSlot.RightBottom],
            CreateRect(right, margins.Top, rightWidth, height),
            PaperSides.Right);
        AddCorner(PageMarginSlot.BottomRightCorner, CreateRect(right, bottom, rightWidth, bottomHeight), PaperSides.Bottom | PaperSides.Right);
        AddEdge(
            [PageMarginSlot.BottomLeft, PageMarginSlot.BottomCenter, PageMarginSlot.BottomRight],
            CreateRect(margins.Left, bottom, width, bottomHeight),
            PaperSides.Bottom);
        AddCorner(PageMarginSlot.BottomLeftCorner, CreateRect(default, bottom, leftWidth, bottomHeight), PaperSides.Bottom | PaperSides.Left);
        AddEdge(
            [PageMarginSlot.LeftTop, PageMarginSlot.LeftMiddle, PageMarginSlot.LeftBottom],
            CreateRect(default, margins.Top, leftWidth, height),
            PaperSides.Left);
        _counters.LeavePage(_page.Style);
        return _boxes.DrainToImmutable();
    }

    private static PhysicalRect CreateRect(LayoutUnit left, LayoutUnit top, LayoutUnit width, LayoutUnit height)
    {
        return new PhysicalRect(new PhysicalOffset(left, top), new PhysicalSize(width, height));
    }

    // Automatic margins share the free space. If there is none, the margin beside the edge of the
    // paper changes.
    private static void ResolveMargins(
        bool isStartAuto,
        bool isEndAuto,
        bool isAtStart,
        LayoutUnit size,
        LayoutUnit availableSize,
        LayoutUnit unprintableMargin,
        ref LayoutUnit start,
        ref LayoutUnit end)
    {
        const int SideCount = 2;
        var freeSize = (availableSize - size - start - end).ClampNegativeToZero();
        if (isStartAuto && isEndAuto)
        {
            start = freeSize / SideCount;
            end = freeSize - start;
        }
        else if (isStartAuto)
        {
            start = freeSize;
        }
        else if (isEndAuto)
        {
            end = freeSize;
        }

        var difference = availableSize - size - start - end;
        if (!difference.IsZero)
        {
            if (isAtStart)
            {
                start += difference;
            }
            else
            {
                end += difference;
            }
        }
        else if (isStartAuto && isEndAuto)
        {
            if (isAtStart)
            {
                KeepPrintable(unprintableMargin, ref start, ref end);
            }
            else
            {
                KeepPrintable(unprintableMargin, ref end, ref start);
            }
        }
    }

    // The margin at the edge of the paper becomes large enough, and the other one smaller.
    private static void KeepPrintable(LayoutUnit unprintableMargin, ref LayoutUnit edgeMargin, ref LayoutUnit otherMargin)
    {
        var missingSize = unprintableMargin - edgeMargin;
        if (missingSize > LayoutUnit.Zero)
        {
            var movedSize = LayoutUnit.Min(missingSize, otherMargin);
            edgeMargin += movedSize;
            otherMargin -= movedSize;
        }
    }

    // The same edges in the direction of the box
    private static LogicalSides FindLogicalSides(LayoutBlock box, PaperSides sides)
    {
        var strut = box.Style.Direction.ToLogical(new PhysicalStrut(
            Mark(PaperSides.Top),
            Mark(PaperSides.Right),
            Mark(PaperSides.Bottom),
            Mark(PaperSides.Left)));
        var result = LogicalSides.None;
        if (!strut.InlineStart.IsZero)
        {
            result |= LogicalSides.InlineStart;
        }

        if (!strut.InlineEnd.IsZero)
        {
            result |= LogicalSides.InlineEnd;
        }

        if (!strut.BlockStart.IsZero)
        {
            result |= LogicalSides.BlockStart;
        }

        if (!strut.BlockEnd.IsZero)
        {
            result |= LogicalSides.BlockEnd;
        }

        return result;

        LayoutUnit Mark(PaperSides side)
        {
            return sides.HasFlag(side)
                ? LayoutUnit.FromPixels(1)
                : LayoutUnit.Zero;
        }
    }

    private void AddCorner(PageMarginSlot slot, PhysicalRect rect, PaperSides sides)
    {
        if (CreateBox(slot) is { } box)
        {
            var fragment = box.Layout(CreateSpace(box, rect.Size, sides, false, false)).Box;
            var margins = ComputeMargins(box, fragment.Size, rect.Size, sides);
            _boxes.Add(new FragmentLink(fragment, rect.Offset + new PhysicalOffset(margins.Left, margins.Top)));
        }
    }

    // The slots are in reading order: from left to right, or from the top to the bottom.
    private void AddEdge(ImmutableArray<PageMarginSlot> slots, PhysicalRect rect, PaperSides side)
    {
        ImmutableArray<LayoutBlock?> boxes = [CreateBox(slots[Start]), CreateBox(slots[Center]), CreateBox(slots[End])];
        if (boxes is [null, null, null])
        {
            return;
        }

        var isHorizontal = side is PaperSides.Top or PaperSides.Bottom;
        var availableSize = isHorizontal
            ? rect.Size.Width
            : rect.Size.Height;
        var sizes = PageMarginSize.Distribute(
            Measure(boxes[Start], rect.Size, isHorizontal),
            Measure(boxes[Center], rect.Size, isHorizontal),
            Measure(boxes[End], rect.Size, isHorizontal),
            availableSize);
        var isReversed = side is PaperSides.Bottom or PaperSides.Left;
        for (var i = 0; i < BoxesPerEdge; i++)
        {
            var position = isReversed
                ? End - i
                : i;
            if (boxes[position] is { } box)
            {
                AddEdgeBox(box, position, sizes[position], rect, side, isHorizontal);
            }
        }
    }

    private void AddEdgeBox(LayoutBlock box, int position, LayoutUnit size, PhysicalRect rect, PaperSides side, bool isHorizontal)
    {
        const int SideCount = 2;
        var boxSize = isHorizontal
            ? new PhysicalSize(size, rect.Size.Height)
            : new PhysicalSize(rect.Size.Width, size);
        var fragment = box.Layout(CreateSpace(box, boxSize, side, isHorizontal, !isHorizontal)).Box;
        var margins = ComputeMargins(box, fragment.Size, rect.Size, side);
        var freeSize = isHorizontal
            ? rect.Size.Width - fragment.Size.Width - margins.HorizontalSum
            : rect.Size.Height - fragment.Size.Height - margins.VerticalSum;
        var distance = position switch
        {
            Start => LayoutUnit.Zero,
            Center => freeSize / SideCount,
            _ => freeSize,
        };
        var offset = isHorizontal
            ? new PhysicalOffset(margins.Left + distance, margins.Top)
            : new PhysicalOffset(margins.Left, margins.Top + distance);
        _boxes.Add(new FragmentLink(fragment, rect.Offset + offset));
    }

    // The result is null if the style sheets do not define any content for the box.
    private LayoutBlock? CreateBox(PageMarginSlot slot)
    {
        return _styles.FindMarginStyle(slot, _page.Index, _page.Name, _page.Style) is { } style
            ? LayoutTreeBuilder.BuildPageMargin(_tree, style, _counters)
            : null;
    }

    private ConstraintSpace CreateSpace(LayoutBlock box, PhysicalSize size, PaperSides sides, bool hasFixedWidth, bool hasFixedHeight)
    {
        var isHorizontal = _direction.IsHorizontal;
        var builder = new ConstraintSpaceBuilder(_page.Style, box.Style, _tree, true)
        {
            AvailableSize = _direction.ToLogical(size),
            InlineAutoBehavior = AutoSizeBehavior.StretchImplicit,
            BlockAutoBehavior = AutoSizeBehavior.StretchImplicit,
            IsFixedInlineSize = isHorizontal
                ? hasFixedWidth
                : hasFixedHeight,
            IsFixedBlockSize = isHorizontal
                ? hasFixedHeight
                : hasFixedWidth,
        };
        var space = builder.Build();
        space.PaperEdges = new PaperEdges(FindLogicalSides(box, sides), _unprintableMargin);
        return space;
    }

    // How much room a box needs along the edge of the paper
    private PageMarginSize? Measure(LayoutBlock? box, PhysicalSize availableSize, bool isHorizontal)
    {
        if (box is null)
        {
            return null;
        }

        var style = box.Style;
        var builder = new ConstraintSpaceBuilder(_page.Style, style, _tree, true) { AvailableSize = _direction.ToLogical(availableSize) };
        var space = builder.Build();

        // Percentages of the margins relate to both sizes, but the box does not have to stay away
        // from the edge of the paper here.
        space.PaperEdges = new PaperEdges(LogicalSides.None, LayoutUnit.Zero);
        var margins = BoxEdges.ComputeOwnMargins(space, style);
        if (isHorizontal == style.Direction.IsHorizontal)
        {
            var isAuto = style.LogicalWidth.IsAuto;
            var sizes = isAuto
                ? MeasureContent(box)
                : new MinMaxSizes(BoxSizes.ComputeInlineSize(space, box, BoxEdges.ComputeBorders(space, box) + BoxEdges.ComputePadding(space, style)));
            return new PageMarginSize(sizes, margins.InlineSum, isAuto);
        }

        var size = style.Direction.ToLogical(box.Layout(space).Box.Size).Block;
        return new PageMarginSize(new MinMaxSizes(size), margins.BlockSum, style.LogicalHeight.IsAuto);
    }

    private MinMaxSizes MeasureContent(LayoutBlock box)
    {
        var builder = new ConstraintSpaceBuilder(_page.Style, box.Style, _tree, true, true) { AvailableBlockSize = LayoutUnit.Indefinite };
        return BoxSizes.ComputeOwnContribution(box, builder.Build()).Sizes;
    }

    private PhysicalStrut ComputeMargins(LayoutBlock box, PhysicalSize size, PhysicalSize availableSize, PaperSides sides)
    {
        var style = box.Style;
        var margins = BoxEdges.ComputePhysicalMargins(style, availableSize);
        var unprintableMargin = style.Column.PageMarginSafety is CssValueKeyword.None
            ? LayoutUnit.Zero
            : _unprintableMargin;
        var top = margins.Top;
        var right = margins.Right;
        var bottom = margins.Bottom;
        var left = margins.Left;

        // Automatic margins only have an effect beside the edge of the paper.
        if ((sides & (PaperSides.Top | PaperSides.Bottom)) != PaperSides.None)
        {
            ResolveMargins(
                style.Edge.MarginTop.IsAuto,
                style.Edge.MarginBottom.IsAuto,
                sides.HasFlag(PaperSides.Top),
                size.Height,
                availableSize.Height,
                unprintableMargin,
                ref top,
                ref bottom);
        }

        if ((sides & (PaperSides.Left | PaperSides.Right)) != PaperSides.None)
        {
            ResolveMargins(
                style.Edge.MarginLeft.IsAuto,
                style.Edge.MarginRight.IsAuto,
                sides.HasFlag(PaperSides.Left),
                size.Width,
                availableSize.Width,
                unprintableMargin,
                ref left,
                ref right);
        }

        return new PhysicalStrut(top, right, bottom, left);
    }
}
