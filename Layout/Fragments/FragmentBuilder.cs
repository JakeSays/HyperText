// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Std.Html.Css.Properties;
using Std.Html.Layout.Blocks;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Fragments;

// Collects the result of a layout while it is running. A line uses the same object again if it has to start over.
internal abstract class FragmentBuilder
{
    public LayoutNode Node { get; }

    public ComputedStyle Style { get; }

    public ConstraintSpace Space { get; }

    // The direction of all logical positions
    public CssWritingDirection Direction { get; }

    // The direction for the positions of absolute boxes. In lines it can be another one, because these positions start where the
    // block starts, and not at the top of the letters.
    private CssWritingDirection OutOfFlowDirection => new(Style.Text.WritingMode, Direction.IsRightToLeft);

    public LogicalSize Size { get; set; }

    public LayoutUnit LineOffset { get; set; }

    public LayoutUnit? BlockOffset { get; set; }

    public LayoutUnit? LineBlockOffset { get; set; }

    public MarginStrut EndMarginStrut { get; set; }

    public ExclusionSpace ExclusionSpace { get; set; } = ExclusionSpace.Empty;

    public AdjoiningObjects AdjoiningObjects { get; set; }

    public LayoutUnit IntrinsicBlockSize { get; set; }

    public bool IsSelfCollapsing { get; set; }

    public bool IsPushedByFloats { get; set; }

    public bool HasModifiedMarginStrut { get; set; }

    public bool HasPercentageDescendant { get; set; }

    public bool HasStretchedDescendant { get; set; }

    public bool HasAdjoiningDescendants { get; private set; }

    public bool MayHaveDescendantAboveStart { get; set; }

    public bool IsInitialBlockSizeIndefinite { get; protected set; }

    public LayoutUnit? ClearanceAfterLine { get; set; }

    public int TableColumnCount { get; set; }

    public virtual bool DependsOnPercentageBlockSize => HasPercentageDescendant;

    public virtual bool DependsOnAvailableBlockSize => HasStretchedDescendant;

    // The absolute boxes in the content that do not have their place yet
    public List<OutOfFlowBox> OutOfFlowCandidates { get; } = [];

    protected FragmentBuilder(LayoutNode node, ComputedStyle style, ConstraintSpace space, CssWritingDirection direction)
    {
        Node = node;
        Style = style;
        Space = space;
        Direction = direction;
    }

    public void AddAdjoiningObjects(AdjoiningObjects objects)
    {
        AdjoiningObjects |= objects;
        HasAdjoiningDescendants |= objects is not AdjoiningObjects.None;
    }

    public void ResetAdjoiningObjects()
    {
        AdjoiningObjects = AdjoiningObjects.None;
        HasAdjoiningDescendants = false;
    }

    // Ends the layout before a fragment exists.
    public LayoutResult Abort(LayoutStatus status)
    {
        return new LayoutResult(this, status, null);
    }

    public ImmutableArray<OutOfFlowBox> CreateOutOfFlowBoxes(PhysicalSize size)
    {
        // The next user can have another direction, so the coordinates have to be complete.
        return OutOfFlowCandidates.Count == 0
            ? []
            : [.. OutOfFlowCandidates];
    }

    // Collects the absolute boxes from a part of a line. The origin is the position of this fragment in the line.
    public void AddLineChild(LineChild child, LogicalOffset origin, LayoutUnit lineHeight)
    {
        var offset = child.Rect.Offset - origin;
        if (child.IsAbsolute)
        {
            AddAbsoluteBox(child.Item!, offset, lineHeight);
        }
        else if (child.Result is { } result)
        {
            var relativeOffset = RelativePositions.GetLineOffset(result.Fragment.Style, Space.Direction, Space.AvailableSize);
            var absoluteOffset = Space.Direction.HasFlippedLines
                ? new LogicalOffset(relativeOffset.Inline, -relativeOffset.Block)
                : relativeOffset;
            PropagateFrom(result.Fragment, offset - relativeOffset, absoluteOffset);
        }
    }

    // The static position of an absolute box depends on its display type: a block would start a new line, for example.
    private void AddAbsoluteBox(InlineItem item, LogicalOffset offset, LayoutUnit lineHeight)
    {
        var box = item.Box;
        var direction = box.Style.Box.OriginalDisplay.IsInline
            ? new CssWritingDirection(Space.Direction.WritingMode, item.IsRightToLeft)
            : Space.Direction;
        var inlineEdge = StaticPositions.FindInlineEdge(box.Style, null, direction, direction.IsRightToLeft);
        var blockEdge = StaticPositions.FindBlockEdge(box.Style, null, direction);
        offset.Block += blockEdge switch
        {
            StaticEdge.Start => LayoutUnit.Zero,
            StaticEdge.Center => lineHeight / 2,
            StaticEdge.End => lineHeight,
            _ => throw new InvalidOperationException("The edge is not defined."),
        };
        OutOfFlowCandidates.Add(new OutOfFlowBox(box, new StaticPosition(offset, inlineEdge, blockEdge), OutOfFlowDirection));
    }

    // Collects what matters from the content of a child. The relative offset is a part of the position that does not matter
    // for the layout, but for absolute boxes.
    protected void PropagateFrom(Fragment child, LogicalOffset offset, LogicalOffset relativeOffset)
    {
        foreach (var item in child.OutOfFlowBoxes)
        {
            OutOfFlowCandidates.Add(item.Convert(OutOfFlowDirection, child.Size).Propagate(offset, relativeOffset));
        }

        var isAbsolute = child is BoxFragment && child.Style.IsAbsolute;
        if (child.DependsOnPercentageBlockSize && !isAbsolute)
        {
            HasPercentageDescendant = true;
        }

        if (child.DependsOnAvailableBlockSize && !isAbsolute)
        {
            HasStretchedDescendant = true;
        }

        if (child is BoxFragment && child.Style.IsRelative)
        {
            var (start, end) = Style.Direction.IsHorizontal
                ? (child.Style.Box.Top, child.Style.Box.Bottom)
                : (child.Style.Box.Left, child.Style.Box.Right);
            HasPercentageDescendant |= start.HasPercentage || end.HasPercentage;
        }

        if (!child.IsFormattingContextRoot && child.HasAdjoiningDescendants)
        {
            HasAdjoiningDescendants = true;
        }
    }

    protected void ResetAdjoiningDescendants()
    {
        HasAdjoiningDescendants = false;
    }
}
