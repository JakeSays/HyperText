// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Layout.Boxes;
using HyperText.Layout.Columns;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Formulas;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Gaps;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Tables;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Fragments;

// Collects the content of a box during its layout.
internal sealed class BoxFragmentBuilder : FragmentBuilder
{
    private readonly List<LogicalChild> _children = [];
    private readonly LogicalSize _childAvailableSize;

    // The sides that the content can extend to if the user can scroll in the box
    private readonly LogicalSides _scrollableSides;
    private LogicalRect? _contentArea;

    // The area with the whole content except for absolute boxes, together with its margins. At
    // least this area is reachable for the user. The value is null if the box is empty, or if
    // nobody can scroll in it.
    public LogicalRect? ContentArea => _scrollableSides is not LogicalSides.None && AbsoluteAreas is { } areas
        ? areas.GetGridArea()
        : _contentArea;

    // The box, or null for a part of a line.
    public LayoutBox? Box { get; }

    public BoxStrut Border { get; }

    public BoxStrut Padding { get; }

    // The room for scroll bars between the border and the padding
    public BoxStrut ScrollbarRoom { get; }

    public BoxStrut BorderPadding => Border + Padding;

    // Everything around the content
    public BoxStrut Edges => Border + Padding + ScrollbarRoom;

    // The same for the content of this fragment. After a break, the edge at the start is on another
    // page.
    public BoxStrut ContentEdges { get; private set; }

    // The borders and paddings of all fragments together. With "box-decoration-break: clone", each
    // of them has its own.
    public BoxStrut TotalBorderPadding { get; set; }

    // What the layout finds out about breaks, or null if the box cannot break. On the screen, this
    // is the case outside of columns.
    public BreakBuilder? Breaks { get; }

    // Which part of the box the fragment is, after the end of the layout.
    public FragmentPart? Part { get; private set; }

    // Whether the fragment is a whole page or column.
    public bool IsPage => Space is { IsAnonymous: true, Fragmentainer: not null };

    public override LayoutUnit? SpaceShortage => Breaks?.SpaceShortage;

    public override LayoutUnit UnbreakableSize => Breaks?.UnbreakableSize ?? LayoutUnit.Zero;

    // The size before the layout of the content. The height can be indefinite.
    public LogicalSize InitialSize { get; }

    public LayoutUnit? FirstBaseline { get; set; }

    public LayoutUnit? LastBaseline { get; set; }

    public bool UsesLastBaseline { get; set; }

    public bool IsNewFormattingContext => Box is not null && Space.IsNewFormattingContext;

    public bool IsInlineBox => Box is null;

    // Whether the left and the right edge of an inline element are in this line.
    public bool HasLeftEdge { get; set; } = true;

    public bool HasRightEdge { get; set; } = true;

    // Whether the content of an inline element is a block in this line.
    public bool HasOnlyBlock { get; set; }

    public TableParts? Table { get; set; }

    // Whether the box is a part of a table that the style hides, so its content is not visible
    // either.
    public bool IsHidden { get; set; }

    // The areas for absolute boxes in a grid, or null for all other boxes. There, each of them
    // relates to the whole box.
    public AbsoluteAreas? AbsoluteAreas { get; set; }

    // The gaps between the items of a grid or of a flexbox, or null if the style does not contain
    // rules for them.
    public GapGeometry? Gaps { get; set; }

    // What the painter draws for a part of a formula, or null for all other boxes
    public FormulaParts? Formula { get; set; }

    // The marker of a list item as long as the line for it is not known
    public LayoutListMarker? ListMarker { get; set; }

    // The absolute boxes on paper that relate to this box, or null if there are none. Their layout
    // has to wait for the last page.
    public List<OutOfFlowBox>? PostponedBoxes { get; set; }

    public List<LogicalChild> Children => _children;

    public override bool DependsOnPercentageBlockSize => SizedBox is not { } box
        ? HasPercentageDescendant
        : (HasPercentageDescendant && box.UsesParentPercentageBlockSize)
            || DependsOnPercentage(box.Style.LogicalHeight)
            || DependsOnPercentage(box.Style.LogicalMinHeight)
            || DependsOnPercentage(box.Style.LogicalMaxHeight);

    public override bool DependsOnAvailableBlockSize => SizedBox is not { } box
        ? HasStretchedDescendant
        : (HasStretchedDescendant && box.UsesParentPercentageBlockSize)
            || box.Style.LogicalHeight.HasStretch
            || box.Style.LogicalMinHeight.HasStretch
            || box.Style.LogicalMaxHeight.HasStretch
            || (Space.IsOrthogonalRoot && HasVariableWidth);

    // The box whose style decides about the height. In Chromium, columns are fragments of the
    // element itself, so it ignores that their content can depend on this height. The place of the
    // content is a different one in some cases if we do not.
    private LayoutBox? SizedBox => Box is LayoutBlock { IsColumnContent: true, Parent: LayoutBox container }
        ? container
        : Box;

    // The length of vertical lines is a height for a container with horizontal ones, and with
    // "auto" it depends on the height of the container.
    private bool HasVariableWidth => Style.LogicalWidth.HasAuto
        || Style.LogicalWidth.HasFitContent
        || Style.LogicalWidth.HasPercentageOrStretch
        || Style.LogicalMinWidth.HasPercentageOrStretch
        || Style.LogicalMaxWidth.HasPercentageOrStretch;

    public BoxFragmentBuilder(LayoutBox box, ConstraintSpace space, BoxGeometry geometry, BreakInput input = default)
        : base(box, box.Style, space, space.Direction)
    {
        Box = box;
        Border = geometry.Border;
        Padding = geometry.Padding;
        ScrollbarRoom = geometry.ScrollbarRoom;
        InitialSize = geometry.BorderBoxSize;
        Size = geometry.BorderBoxSize;
        IsInitialBlockSizeIndefinite = geometry.BorderBoxSize.Block.IsIndefinite;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _scrollableSides = box.ScrollableSides;
        DependsOnScrolling = box.IsScrollContainer || box.Style.IsSticky || box.Style.IsFixed;

        // The padding of a "fieldset" element belongs to the box inside.
        ContentEdges = box is LayoutFieldset
            ? geometry.Border
            : geometry.Edges;
        TotalBorderPadding = geometry.BorderPadding;
        if (BoxBreaks.IsInvolved(space, input.Token))
        {
            Breaks = new BreakBuilder(input);
            BoxBreaks.Start(this);
        }
        else if (space.IsFragmentationDisabled)
        {
            Breaks = new BreakBuilder(new BreakInput(null, null, input.PageName)) { IsMonolithic = true };
        }
    }

    // A part of a line. Its coordinates always start on the left side.
    public BoxFragmentBuilder(LayoutInline node, ComputedStyle style, ConstraintSpace space, BoxGeometry geometry)
        : base(node, style, space, style.Direction.LineDirection)
    {
        Border = geometry.Border;
        Padding = geometry.Padding;
        InitialSize = geometry.BorderBoxSize;
        Size = geometry.BorderBoxSize;
        DependsOnScrolling = node.Style.IsSticky;
    }

    // Every calculation counts, as in Chromium, because this saves a look at its parts.
    private static bool DependsOnPercentage(StyleLength length)
    {
        return length.HasPercentage || length.Calculation is not null;
    }

    public void AddAbsoluteBox(LayoutBox box, StaticPosition position)
    {
        var requiresContent = Breaks is { RequiresContentBeforeBreaking: true };
        OutOfFlowCandidates.Add(new OutOfFlowBox(box, position, Direction, null, default, requiresContent));
    }

    public void ClearStartEdge()
    {
        var edges = ContentEdges;
        edges.BlockStart = LayoutUnit.Zero;
        ContentEdges = edges;
    }

    public void ClearEndEdge()
    {
        var edges = ContentEdges;
        edges.BlockEnd = LayoutUnit.Zero;
        ContentEdges = edges;
    }

    // The offset does not contain the distance for "position: relative".
    public void AddResult(LayoutResult result, LogicalOffset offset)
    {
        AddResult(result, offset, _childAvailableSize);
    }

    // The last argument is the size that percentages in this distance relate to.
    public void AddResult(LayoutResult result, LogicalOffset offset, LogicalSize areaSize)
    {
        AddToContentArea(result.Fragment, offset, result.EndMarginStrut, result.IsSelfCollapsing);
        AddChild(result.Fragment, offset, areaSize);
        if (Breaks is not null)
        {
            AddBreaks(result, offset);
        }
    }

    // Collects the breaks in a child. A line that only consists of a block has the breaks of this
    // block.
    private void AddBreaks(LayoutResult result, LogicalOffset offset)
    {
        var breaks = Breaks!;
        var line = result.Fragment as LineFragment;
        if (Space.Fragmentainer is not null)
        {
            if (line is null)
            {
                if (result.FindBlockToken() is { } token)
                {
                    breaks.ChildTokens.Add(token);
                }
            }
            else if (!line.IsInParallelFlow)
            {
                breaks.NextLine = line.Next;
                breaks.LineCount += line.IsEmpty
                    ? 0
                    : 1;
            }

            PropagateBreaks(line?.BlockInInline ?? result, offset);
        }

        var inner = line?.BlockInInline ?? result;
        if (inner.Fragment is BoxFragment && inner.Fragment.Node is LayoutBox { IsFloatingOrAbsolute: false, IsInlineLevel: false } child)
        {
            ChildBreaks.PropagateValues(child, inner, this);
        }
    }

    private void PropagateBreaks(LayoutResult result, LogicalOffset offset)
    {
        var breaks = Breaks!;
        var fragmentainer = Space.Fragmentainer!;
        breaks.BlockSizeForFragmentation = LayoutUnit.Max(
            breaks.BlockSizeForFragmentation,
            offset.Block - result.AnnotationOffset + ChildBreaks.GetBlockSize(result, Direction));
        breaks.IsBlockSizeClamped |= fragmentainer.RequiresContentBeforeBreaking && result.Breaks is { IsBlockSizeClamped: true };

        // Floating boxes and content that hangs over the end of a box do not hold up the content
        // after them.
        var token = result.FindBlockToken();
        var box = result.Fragment is BoxFragment
            ? result.Fragment.Node as LayoutBox
            : null;
        var isInSameFlow = result.Breaks is { StaysInFlow: true }
            || (token is not { IsAtBlockEnd: true } && box is not { IsFloatingOrAbsolute: true });
        if (fragmentainer.Kind is FragmentainerKind.Page && (isInSameFlow || IsPage))
        {
            ReserveOverflow(result, offset);
        }

        var isAbsolute = box is { IsAbsolute: true };
        if (token is { IsBreakInside: true })
        {
            breaks.HasInflowBreakInside |= isInSameFlow;
            if (!isAbsolute)
            {
                breaks.LimitAppeal(ChildBreaks.GetAppealInside(fragmentainer, result));
            }
        }

        breaks.ReportUnbreakableSize(result.UnbreakableSize);
        if (result.Breaks is { HasForcedBreak: true })
        {
            breaks.SetForcedBreak();
        }
        else
        {
            breaks.ReportShortage(result.SpaceShortage);
        }

        if (!isAbsolute)
        {
            breaks.RequiresContentBeforeBreaking = false;
        }

        if (result.Breaks is { SpannerPath: { } path } && fragmentainer.AllowsSpanners)
        {
            breaks.SetSpanner(new SpannerPath(Box!, path));
            breaks.IsEmptyBeforeSpanner = result.Breaks.IsEmptyBeforeSpanner;
        }
    }

    // Content that cannot break, such as a high picture, continues on the next page. Nothing else
    // must be at the same place there.
    private void ReserveOverflow(LayoutResult result, LogicalOffset offset)
    {
        var fragment = result.Fragment;
        var blockSize = fragment.GetSize(Direction).Block;
        if (IsPage && fragment is BoxFragment { Node: LayoutBox { HidesBlockOverflow: false } } box)
        {
            blockSize = LayoutUnit.Max(blockSize, Direction.ToLogical(Box!.Tree.MeasureOverflow(box)).Block);
        }

        var overflow = offset.Block + blockSize - BoxBreaks.GetSpaceLeft(this, false);
        if (overflow > LayoutUnit.Zero)
        {
            Breaks!.ReserveMonolithicOverflow(overflow);
        }
    }

    public void AddChild(Fragment child, LogicalOffset offset)
    {
        AddToContentArea(child, offset, default, false);
        AddChild(child, offset, _childAvailableSize);
    }

    // Adds lines from an earlier layout. Together they are as wide as the block, but the user can
    // only scroll to the end of the longest one.
    public void AddLines(LineGroupFragment fragment, LineGroup lines, LayoutUnit blockOffset)
    {
        var offset = new LogicalOffset(LayoutUnit.Zero, blockOffset);
        if (_scrollableSides is not LogicalSides.None)
        {
            var linesArea = lines.FindArea(Direction, Size.Inline);
            var area = new LogicalRect(linesArea.Offset + offset, linesArea.Size);
            _contentArea = _contentArea?.Unite(area) ?? area;
        }

        AddChild(fragment, offset, _childAvailableSize);
    }

    private void AddChild(Fragment child, LogicalOffset offset, LogicalSize areaSize)
    {
        var relativeOffset = default(LogicalOffset);
        if (child is BoxFragment { IsInlineBox: false } box)
        {
            relativeOffset = RelativePositions.GetOffset(box.Style, Direction, areaSize);
            if ((offset.Block < LayoutUnit.Zero && !box.Style.IsAbsolute)
                || (!box.IsFormattingContextRoot && box.MayHaveDescendantAboveStart))
            {
                MayHaveDescendantAboveStart = true;
            }
        }
        else if (child is LineFragment { MayHaveDescendantAboveStart: true })
        {
            MayHaveDescendantAboveStart = true;
        }

        PropagateFrom(child, offset, relativeOffset);
        AddAnchors(child, offset + relativeOffset);
        var link = new LogicalChild(child, offset + relativeOffset);
        if (child.Node is LayoutBox { Kind: LayoutBoxKind.ListMarker })
        {
            // The marker belongs behind the content of the list item.
            _children.Insert(0, link);
            return;
        }

        _children.Add(link);
    }

    // Enlarges the area of the content by a child with its margins. The offset does not contain the
    // distance for "position: relative".
    private void AddToContentArea(Fragment child, LogicalOffset offset, MarginStrut endMargins, bool isSelfCollapsing)
    {
        if (_scrollableSides is LogicalSides.None || child is BoxFragment { Node.IsAbsolute: true })
        {
            return;
        }

        var size = child.GetSize(Direction);
        var margins = child is BoxFragment { IsInlineBox: false } box
            ? BoxEdges.ComputeMargins(box.Style, _childAvailableSize.Inline, Direction)
            : default;
        var endMarginSum = endMargins.Sum;
        endMargins.Append(margins.BlockEnd, false);

        // An empty box is already below the margins that collapse with its own one.
        margins.BlockEnd = isSelfCollapsing
            ? endMargins.Sum - endMarginSum
            : endMargins.Sum;
        margins = LimitMargins(margins, size, _scrollableSides);
        var area = new LogicalRect(offset - margins.StartOffset, new LogicalSize(size.Inline + margins.InlineSum, size.Block + margins.BlockSum));
        _contentArea = _contentArea?.Unite(area) ?? area;
    }

    // A negative margin makes the content smaller, but only on the side that the user can scroll
    // to.
    private static BoxStrut LimitMargins(BoxStrut margins, LogicalSize size, LogicalSides scrollableSides)
    {
        return new BoxStrut(
            Limit(margins.InlineStart, size.Inline, LogicalSides.InlineStart),
            Limit(margins.InlineEnd, size.Inline, LogicalSides.InlineEnd),
            Limit(margins.BlockStart, size.Block, LogicalSides.BlockStart),
            Limit(margins.BlockEnd, size.Block, LogicalSides.BlockEnd));

        LayoutUnit Limit(LayoutUnit margin, LayoutUnit length, LogicalSides side)
        {
            return scrollableSides.HasFlag(side)
                ? LayoutUnit.Max(margin, -length)
                : margin.ClampNegativeToZero();
        }
    }

    // Moves everything after the size of the box became known.
    public void MoveChildren(LogicalOffset distance)
    {
        if (distance == default)
        {
            return;
        }

        if (FirstBaseline is { } first)
        {
            FirstBaseline = first + distance.Block;
        }

        if (LastBaseline is { } last)
        {
            LastBaseline = last + distance.Block;
        }

        for (var i = 0; i < _children.Count; i++)
        {
            _children[i] = new LogicalChild(_children[i].Fragment, _children[i].Offset + distance);
        }

        if (_contentArea is { } area)
        {
            _contentArea = new LogicalRect(area.Offset + distance, area.Size);
        }

        MoveOutOfFlowCandidates(distance);
        MoveAnchors(distance);
    }

    public LayoutResult Build()
    {
        if (HasOutOfFlowCandidates && Node is LayoutInline { ContainsAbsoluteBoxes: true } inline)
        {
            // Absolute boxes in a positioned inline element relate to the element, not to the block
            // around it.
            for (var i = 0; i < OutOfFlowCandidates.Count; i++)
            {
                if (OutOfFlowCandidates[i] is { InlineContainer: null } candidate && (inline.ContainsFixedBoxes || !candidate.Box.Style.IsFixed))
                {
                    OutOfFlowCandidates[i] = candidate.SetInlineContainer(inline);
                }
            }
        }

        if (Breaks is not null)
        {
            Part = CreatePart(Breaks);
        }

        return new LayoutResult(this, LayoutStatus.Success, new BoxFragment(this));
    }

    private FragmentPart CreatePart(BreakBuilder breaks)
    {
        if (Space.Fragmentainer is null)
        {
            return new FragmentPart(breaks, null);
        }

        if (breaks.PreviousToken is { IsAtBlockEnd: true })
        {
            // Only the content that hangs over the end is here. The margin after the box is on an
            // earlier page.
            EndMarginStrut = default;
        }

        if (breaks.NextLine is { } line)
        {
            breaks.ChildTokens.Add(line);
        }

        var token = breaks.NeedsToken
            ? new BlockBreakToken(Box!, breaks, [.. breaks.ChildTokens], ListMarker is not null)
            : null;
        if (!IsPage)
        {
            if (token is { IsAtBlockEnd: false })
            {
                ReportShortageOfWholeBox(breaks);
            }

            breaks.BlockSizeForFragmentation = Box!.HidesBlockOverflow || breaks.IsBlockSizeClamped
                ? Size.Block
                : LayoutUnit.Max(breaks.BlockSizeForFragmentation, Size.Block);
            if (breaks.IsKnownToFit)
            {
                // A break in the box would not make room for the content after it.
                breaks.EarlyBreak = null;
            }
        }

        return new FragmentPart(breaks, token);
    }

    // Columns should become high enough for all of a box with "break-inside: avoid" at once, and
    // not grow by one line after the other.
    private void ReportShortageOfWholeBox(BreakBuilder breaks)
    {
        if (Space.Fragmentainer is not { IsBalanced: true, IsInsideBreakAvoid: false, HasKnownSize: true } column
            || !BreakValues.IsAvoided(column, Style.Column.BreakInside))
        {
            return;
        }

        breaks.ClearShortage();
        if (breaks.PreviousToken is { IsBreakInside: true })
        {
            return;
        }

        var space = Space.CloneWithoutFragmentation();
        space.IsMeasuring = true;
        var result = Box!.Layout(space);
        if (result.Status is LayoutStatus.Success)
        {
            breaks.ReportShortage(result.Fragment.GetSize(Direction).Block - BoxBreaks.GetSpaceLeft(this, false));
        }
    }

    public ImmutableArray<FragmentLink> CreateChildren(PhysicalSize size)
    {
        if (_children.Count == 0)
        {
            return [];
        }

        var children = ImmutableArray.CreateBuilder<FragmentLink>(_children.Count);
        foreach (var child in _children)
        {
            if (child.Fragment is BoxFragment box)
            {
                children.Add(new FragmentLink(box, Direction.ToPhysical(child.Offset, size, box.Size)));
            }
        }

        return children.DrainToImmutable();
    }

    public ImmutableArray<LineItem> CreateLines(PhysicalSize size)
    {
        var maximumCount = 0;
        foreach (var child in _children)
        {
            maximumCount += child.Fragment switch
            {
                LineFragment line => line.MaximumItemCount,
                LineGroupFragment group => group.ItemCount,
                _ => 0,
            };
        }

        if (maximumCount == 0)
        {
            return [];
        }

        var items = ImmutableArray.CreateBuilder<LineItem>(maximumCount);
        foreach (var child in _children)
        {
            if (child.Fragment is LineFragment line)
            {
                line.AddItemsTo(items, Direction, child.Offset, size);
            }
            else if (child.Fragment is LineGroupFragment group)
            {
                group.AddItemsTo(items, child.Offset);
            }
        }

        return items.DrainToImmutable();
    }
}
