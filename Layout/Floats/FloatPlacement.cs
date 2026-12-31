// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Floats;

// Lays out a floating box and finds the first place that is large enough for it.
internal sealed class FloatPlacement
{
    private readonly LayoutBox _box;
    private readonly LayoutBox _container;
    private readonly CssWritingDirection _direction;
    private readonly FlowOffset _origin;
    private readonly LogicalSize _availableSize;
    private readonly LogicalSize _percentageSize;
    private readonly bool _isRightToLeft;
    private readonly FloatSides _clearSides;

    // The page, or null if the content around the box cannot break. The offset is that of the
    // formatting context.
    public FragmentainerSpace? Page { get; set; }

    // Where the box continues, or null at its start
    public BlockBreakToken? Token { get; set; }

    // See ConstraintSpace.
    public bool SharesAnnotationSpace { get; set; }

    // The origin is the position of the content that precedes the box.
    public FloatPlacement(
        LayoutBox box,
        LayoutBox container,
        CssWritingDirection direction,
        FlowOffset origin,
        LogicalSize availableSize,
        LogicalSize percentageSize)
    {
        _box = box;
        _container = container;
        _direction = direction;
        _origin = origin;
        _availableSize = availableSize;
        _percentageSize = percentageSize;
        _isRightToLeft = direction.IsRightToLeft;
        _clearSides = box.Style.GetClearSides(_isRightToLeft);
    }

    // The size of the box including its margins, before the place is known
    public LayoutUnit MeasureInlineSize()
    {
        return (Layout(null).Fragment.GetSize(_direction).Inline + ComputeMargins().InlineSum).ClampNegativeToZero();
    }

    // The exclusion space then also contains the box.
    public PlacedFloat Place(ref ExclusionSpace exclusionSpace)
    {
        var margins = BreakMargins.Adjust(ComputeMargins(), Token);
        LayoutResult result;
        FlowRect area;
        var needsNextPage = false;
        if (Page is not null && _direction.WritingMode == _box.Style.Text.WritingMode)
        {
            result = LayoutOnPage(exclusionSpace, margins, out area);
            var pageOffset = Page.Offset + area.BlockStart + margins.BlockStart;
            var isAtStart = LayoutUnit.Min(pageOffset, pageOffset - margins.BlockStart) <= LayoutUnit.Zero;
            if (!isAtStart)
            {
                if (result.FindBlockToken() is { IsAtBlockEnd: false })
                {
                    // The margin after the box belongs to its last fragment. At the start of a
                    // page, Chromium overlooks this.
                    margins.BlockEnd = LayoutUnit.Zero;
                }

                needsNextPage = NeedsNextPage(result, pageOffset, margins);
            }
        }
        else
        {
            result = Layout(null);
            area = FindArea(result, exclusionSpace, margins);
        }

        // No floating box can start before an earlier one.
        needsNextPage |= Page is not null && Token is not { IsBreakInside: true } && exclusionSpace.NeedsBreakBeforeFloat(_clearSides);
        var side = _box.Style.GetFloatSide(_isRightToLeft);
        if (needsNextPage)
        {
            // The containers of the box extend to the end of the page.
            var pageEnd = new FlowOffset(LayoutUnit.Zero, Page!.BlockSize - Page.Offset);
            exclusionSpace = exclusionSpace.AddBreakBefore(new ExclusionArea(new FlowRect(pageEnd, pageEnd), side));
            var nextToken = BlockBreakToken.CreateBreakBefore(_box, false);
            return new PlacedFloat(result, pageEnd, nextToken, FindShortage(result, nextToken, area.BlockStart + margins.BlockStart));
        }

        var size = result.Fragment.GetSize(_direction);
        var outerSize = size.Inline + margins.InlineSum;
        var start = area.Start;
        if (side is FloatSide.Right)
        {
            start.Line += area.InlineSize - outerSize;
        }

        var end = new FlowOffset(
            start.Line + outerSize.ClampNegativeToZero(),
            start.Block + (size.Block + margins.BlockSum).ClampNegativeToZero());
        var exclusionArea = new ExclusionArea(new FlowRect(start, end), side, shape: CreateShape(result, margins));
        var token = result.FindBlockToken();
        exclusionSpace = token is { IsAtBlockEnd: false }
            ? exclusionSpace.AddBreakInside(exclusionArea)
            : exclusionSpace.Add(exclusionArea);
        var offset = new FlowOffset(start.Line + margins.GetLineLeft(_isRightToLeft), start.Block + margins.BlockStart);
        return new PlacedFloat(result, offset, token, FindShortage(result, token, offset.Block), FindUnbreakableSize(result, offset.Block - margins.BlockStart));
    }

    // How much higher the column had to be to prevent the break, or null if there is none
    private LayoutUnit? FindShortage(LayoutResult result, BlockBreakToken? token, LayoutUnit offset)
    {
        if (token is null || Page is not { Kind: FragmentainerKind.Column, HasKnownSize: true })
        {
            return null;
        }

        var shortage = ChildBreaks.FindShortage(result, _direction, Page.BlockSize, Page.Offset + offset);
        return shortage > LayoutUnit.Zero
            ? shortage
            : null;
    }

    // The columns should be at least as high as a box that must not break, including its margins.
    private LayoutUnit FindUnbreakableSize(LayoutResult result, LayoutUnit offset)
    {
        return Page is { HasKnownSize: false } && ChildBreaks.MustNotBreak(Page, result)
            ? ChildBreaks.GetUnbreakableSize(result, _direction, Page.Offset + offset)
            : LayoutUnit.Zero;
    }

    private BoxStrut ComputeMargins()
    {
        return BoxEdges.ComputeMargins(_box.Style, _percentageSize.Inline, _direction);
    }

    private LayoutResult Layout(FragmentainerSpace? page)
    {
        var builder = new ConstraintSpaceBuilder(_container.Style, _box.Style, _box.Tree, true)
        {
            AvailableSize = _availableSize,
            PercentageSize = _percentageSize,
            SharesAnnotationSpace = SharesAnnotationSpace,
        };
        var space = builder.Build();
        space.Fragmentainer = page;
        return _box.Layout(space, new BreakInput(Token));
    }

    private FlowRect FindArea(LayoutResult result, ExclusionSpace exclusionSpace, BoxStrut margins)
    {
        // A floating box is never higher than an earlier one.
        var origin = _origin;
        origin.Block = LayoutUnit.Max(origin.Block, exclusionSpace.LastFloatStart);
        origin = origin.MoveBelow(exclusionSpace.GetClearance(_clearSides));
        var ownSide = _box.Style.GetFloatSide(_isRightToLeft) is FloatSide.Left
            ? FloatSides.Left
            : FloatSides.Right;
        origin = origin.MoveBelow(exclusionSpace.GetInitialLetterClearance(ownSide));
        var outerSize = result.Fragment.GetSize(_direction).Inline + margins.InlineSum;
        return exclusionSpace.FindOpportunity(origin, _availableSize.Inline, _isRightToLeft, outerSize).Rect;
    }

    // The shape from the property "shape-outside", or null if the lines have to stay outside of the
    // whole area.
    private ExclusionShape? CreateShape(LayoutResult result, BoxStrut margins)
    {
        if (_box.Style.Rare.ShapeOutside is CssKeywordValue { Keyword: CssValueKeyword.None } || result.Fragment is not BoxFragment fragment)
        {
            return null;
        }

        var percentageBase = _direction.IsParallelTo(_box.Style.Direction)
            ? _percentageSize.Inline
            : _percentageSize.Block.ClampIndefiniteToZero();
        var source = new FloatShapeSource(
            _box,
            _direction,
            fragment.Size,
            _direction.ToPhysical(ComputeMargins()),
            fragment.Borders,
            fragment.Padding,
            percentageBase);
        if (_box.Tree.FloatShapes.Create(source) is not { } shape)
        {
            return null;
        }

        // Only the margins at a page break can differ from those of the shape.
        var usedMargins = source.Direction.ToLogical(_direction.ToPhysical(margins));
        var insets = source.ReferenceBox is CssValueKeyword.MarginBox
            ? default
            : usedMargins + source.Direction.ToLogical(source.Insets);
        return new ExclusionShape(shape, insets);
    }

    // The layout depends on the place on the page, but the place depends on the width. The first
    // attempt assumes that nothing is in the way.
    private LayoutResult LayoutOnPage(ExclusionSpace exclusionSpace, BoxStrut margins, out FlowRect area)
    {
        var offset = _origin.Block + margins.BlockStart;
        var result = Layout(Page!.MoveTo(_box, offset, margins.BlockStart));
        area = FindArea(result, exclusionSpace, margins);
        var newOffset = area.BlockStart + margins.BlockStart;
        return newOffset > offset
            ? Layout(Page.MoveTo(_box, newOffset, margins.BlockStart))
            : result;
    }

    // The margins of a floating box do not disappear at the end of the page, so they need room.
    private bool NeedsNextPage(LayoutResult result, LayoutUnit pageOffset, BoxStrut margins)
    {
        var page = Page!;
        if (!ChildBreaks.HasStarted(result) && !ChildBreaks.MovePast(result, page, _direction, page.BlockSize, pageOffset, BreakAppeal.Perfect))
        {
            return true;
        }

        var end = pageOffset + result.Fragment.GetSize(_direction).Block + margins.BlockEnd;
        return page.HasKnownSize
            && result.FindBlockToken() is not { IsAtBlockEnd: false }
            && Token is not { IsBreakInside: true }
            && end > page.BlockSize;
    }
}
