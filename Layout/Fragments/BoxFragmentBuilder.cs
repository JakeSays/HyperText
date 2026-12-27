// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Gaps;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Grids;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Tables;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Fragments;

// Collects the content of a box during its layout.
internal sealed class BoxFragmentBuilder : FragmentBuilder
{
    private readonly List<LogicalChild> _children = [];
    private readonly LogicalSize _childAvailableSize;

    // The box, or null for a part of a line.
    public LayoutBox? Box { get; }

    public BoxStrut Border { get; }

    public BoxStrut Padding { get; }

    public BoxStrut BorderPadding => Border + Padding;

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

    // The areas for absolute boxes in a grid, or null for all other boxes. There, each of them relates to the whole box.
    public AbsoluteAreas? AbsoluteAreas { get; set; }

    // The gaps between the items of a grid or of a flexbox, or null if the style does not contain rules for them.
    public GapGeometry? Gaps { get; set; }

    // The marker of a list item as long as the line for it is not known
    public LayoutListMarker? ListMarker { get; set; }

    public List<LogicalChild> Children => _children;

    public override bool DependsOnPercentageBlockSize => Box is null
        ? HasPercentageDescendant
        : (HasPercentageDescendant && Box.UsesParentPercentageBlockSize)
            || DependsOnPercentage(Style.LogicalHeight)
            || DependsOnPercentage(Style.LogicalMinHeight)
            || DependsOnPercentage(Style.LogicalMaxHeight);

    public override bool DependsOnAvailableBlockSize => Box is null
        ? HasStretchedDescendant
        : (HasStretchedDescendant && Box.UsesParentPercentageBlockSize)
            || Style.LogicalHeight.HasStretch
            || Style.LogicalMinHeight.HasStretch
            || Style.LogicalMaxHeight.HasStretch
            || (Space.IsOrthogonalRoot && HasVariableWidth);

    // The length of vertical lines is a height for a container with horizontal ones, and with "auto" it depends on the height of the
    // container.
    private bool HasVariableWidth => Style.LogicalWidth.HasAuto
        || Style.LogicalWidth.HasFitContent
        || Style.LogicalWidth.HasPercentageOrStretch
        || Style.LogicalMinWidth.HasPercentageOrStretch
        || Style.LogicalMaxWidth.HasPercentageOrStretch;

    public BoxFragmentBuilder(LayoutBox box, ConstraintSpace space, BoxGeometry geometry)
        : base(box, box.Style, space, space.Direction)
    {
        Box = box;
        Border = geometry.Border;
        Padding = geometry.Padding;
        InitialSize = geometry.BorderBoxSize;
        Size = geometry.BorderBoxSize;
        IsInitialBlockSizeIndefinite = geometry.BorderBoxSize.Block.IsIndefinite;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry.BorderBoxSize, geometry.BorderPadding);
    }

    // A part of a line. Its coordinates always start on the left side.
    public BoxFragmentBuilder(LayoutInline node, ComputedStyle style, ConstraintSpace space, BoxGeometry geometry)
        : base(node, style, space, style.Direction.LineDirection)
    {
        Border = geometry.Border;
        Padding = geometry.Padding;
        InitialSize = geometry.BorderBoxSize;
        Size = geometry.BorderBoxSize;
    }

    // Every calculation counts, as in Chromium, because this saves a look at its parts.
    private static bool DependsOnPercentage(StyleLength length)
    {
        return length.HasPercentage || length.Calculation is not null;
    }

    // The offset does not contain the distance for "position: relative".
    public void AddResult(LayoutResult result, LogicalOffset offset)
    {
        AddChild(result.Fragment, offset, _childAvailableSize);
    }

    // The last argument is the size that percentages in this distance relate to.
    public void AddResult(LayoutResult result, LogicalOffset offset, LogicalSize areaSize)
    {
        AddChild(result.Fragment, offset, areaSize);
    }

    public void AddChild(Fragment child, LogicalOffset offset)
    {
        AddChild(child, offset, _childAvailableSize);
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
        var link = new LogicalChild(child, offset + relativeOffset);
        if (child.Node is LayoutBox { Kind: LayoutBoxKind.ListMarker })
        {
            // The marker belongs behind the content of the list item.
            _children.Insert(0, link);
            return;
        }

        _children.Add(link);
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

        for (var i = 0; i < OutOfFlowCandidates.Count; i++)
        {
            OutOfFlowCandidates[i] = OutOfFlowCandidates[i].Move(distance);
        }
    }

    public LayoutResult Build()
    {
        if (Node is LayoutInline { ContainsAbsoluteBoxes: true } inline)
        {
            // Absolute boxes in a positioned inline element relate to the element, not to the block around it.
            for (var i = 0; i < OutOfFlowCandidates.Count; i++)
            {
                if (OutOfFlowCandidates[i] is { InlineContainer: null } candidate && !candidate.Box.Style.IsFixed)
                {
                    OutOfFlowCandidates[i] = candidate.SetInlineContainer(inline);
                }
            }
        }

        return new LayoutResult(this, LayoutStatus.Success, new BoxFragment(this));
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
