// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Anchors;
using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Ruby;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Fragments;

// Collects the result of a layout while it is running. A line uses the same object again if it has
// to start over.
internal abstract class FragmentBuilder
{
    // The parts of the content that are or contain anchors, or null
    private List<LogicalChild>? _anchorSources;

    private List<OutOfFlowBox>? _outOfFlowCandidates;

    public LayoutNode Node { get; }

    public ComputedStyle Style { get; }

    public ConstraintSpace Space { get; }

    // The direction of all logical positions
    public CssWritingDirection Direction { get; }

    // The direction for the positions of absolute boxes. In lines it can be another one, because
    // these positions start where the block starts, and not at the top of the letters.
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

    // Whether absolute boxes in the content wait for the end of all pages or columns, or would do
    // so if the height of the columns were known.
    public bool HasPostponedBoxes { get; set; }

    // Whether this or something in the content can scroll, or gets its final place from a scroll
    // position.
    public bool DependsOnScrolling { get; set; }

    public bool IsInitialBlockSizeIndefinite { get; protected set; }

    public LayoutUnit? ClearanceAfterLine { get; set; }

    public LayoutUnit? EndTrim { get; set; }

    public LayoutUnit AnnotationOverflow { get; set; }

    public LayoutUnit AnnotationSpace { get; set; }

    public LayoutUnit AnnotationOffset { get; set; }

    public int TableColumnCount { get; set; }

    public int? RemainingLines { get; set; }

    public virtual bool DependsOnPercentageBlockSize => HasPercentageDescendant;

    public virtual bool DependsOnAvailableBlockSize => HasStretchedDescendant;

    // The height that was missing for a part of the content in a column, or null
    public abstract LayoutUnit? SpaceShortage { get; }

    // The height of the highest part of the content that must not break, but only in the first
    // layout of columns
    public abstract LayoutUnit UnbreakableSize { get; }

    // Whether the content has absolute boxes that do not have their place yet.
    public bool HasOutOfFlowCandidates => _outOfFlowCandidates is { Count: > 0 };

    // The absolute boxes in the content that do not have their place yet. Most boxes do not contain
    // any, so the list only exists on demand.
    public List<OutOfFlowBox> OutOfFlowCandidates => _outOfFlowCandidates ??= [];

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

    // Ends the layout because the end of a page requires another one.
    public LayoutResult Abort(BreakStatus status)
    {
        return status switch
        {
            BreakStatus.NeedsEarlierBreak => Abort(LayoutStatus.NeedsEarlierBreak),
            BreakStatus.DisablesFragmentation => Abort(LayoutStatus.DisablesFragmentation),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "The layout can go on."),
        };
    }

    public ImmutableArray<OutOfFlowBox> CreateOutOfFlowBoxes(PhysicalSize size)
    {
        // The next user can have another direction, so the coordinates have to be complete.
        return HasOutOfFlowCandidates
            ? [.. OutOfFlowCandidates]
            : [];
    }

    // The anchors in the content, after the size is known
    public ImmutableArray<AnchorPlace> FindAnchors()
    {
        if (_anchorSources is null)
        {
            return [];
        }

        var size = Direction.ToPhysical(Size);
        var collector = new AnchorCollector(Node, size);
        foreach (var source in _anchorSources)
        {
            collector.Add(source.Fragment, Direction.ToPhysical(source.Offset, size, source.Fragment.Size));
        }

        return collector.Finish();
    }

    // Collects the absolute boxes from some parts of a line. The origin is the position of this
    // fragment in the line.
    public void AddLineChildren(List<LineChild> children, int start, int end, LogicalOffset origin, LayoutUnit lineHeight)
    {
        var index = start;
        while (index < end)
        {
            // Everything in an element is already a part of its box.
            var child = children[index];
            AddLineChild(child, origin, lineHeight);
            index += Math.Max(child.Count, 1);
        }
    }

    // The same for annotations, unless another box contains them
    public void AddAnnotations(List<PlacedRubyColumn> columns, LogicalOffset origin, LayoutUnit lineHeight)
    {
        foreach (var column in columns)
        {
            if (column.IsCollected)
            {
                continue;
            }

            AddLineChildren(column.Children, 0, column.Children.Count, origin, lineHeight);
            column.IsCollected = true;
            AddAnnotations(column.InnerColumns, origin, lineHeight);
        }
    }

    private void AddLineChild(LineChild child, LogicalOffset origin, LayoutUnit lineHeight)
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
            AddAnchors(result.Fragment, offset);
        }
    }

    // Remembers a part of the content for the boxes that relate to it.
    protected void AddAnchors(Fragment child, LogicalOffset offset)
    {
        // A column can still get absolute boxes later.
        if (Node.Tree.HasAnchors && (AnchorCollector.HasAnchors(child) || child.Node is LayoutBlock { IsColumnContent: true }))
        {
            _anchorSources ??= [];
            _anchorSources.Add(new LogicalChild(child, offset));
        }
    }

    protected void MoveOutOfFlowCandidates(LogicalOffset distance)
    {
        for (var i = 0; i < _outOfFlowCandidates?.Count; i++)
        {
            _outOfFlowCandidates[i] = _outOfFlowCandidates[i].Move(distance);
        }
    }

    protected void MoveAnchors(LogicalOffset distance)
    {
        for (var i = 0; i < _anchorSources?.Count; i++)
        {
            _anchorSources[i] = new LogicalChild(_anchorSources[i].Fragment, _anchorSources[i].Offset + distance);
        }
    }

    // The static position of an absolute box depends on its display type: a block would start a new
    // line, for example.
    private void AddAbsoluteBox(InlineItem item, LogicalOffset offset, LayoutUnit lineHeight)
    {
        var box = item.Box;
        var direction = box.Style.Box.OriginalDisplay.IsInline
            ? new CssWritingDirection(Space.Direction.WritingMode, item.IsRightToLeft)
            : Space.Direction;
        var inlineEdge = StaticPositions.FindInlineEdge(box.OriginalStyle, null, direction, direction.IsRightToLeft);
        var blockEdge = StaticPositions.FindBlockEdge(box.OriginalStyle, null, direction);
        offset.Block += blockEdge switch
        {
            StaticEdge.Start => LayoutUnit.Zero,
            StaticEdge.Center => lineHeight / 2,
            StaticEdge.End => lineHeight,
            _ => throw new InvalidOperationException("The edge is not defined."),
        };
        OutOfFlowCandidates.Add(new OutOfFlowBox(box, new StaticPosition(offset, inlineEdge, blockEdge), OutOfFlowDirection));
    }

    // Collects what matters from the content of a child. The relative offset is a part of the
    // position that does not matter for the layout, but for absolute boxes.
    protected void PropagateFrom(Fragment child, LogicalOffset offset, LogicalOffset relativeOffset)
    {
        foreach (var item in child.OutOfFlowBoxes)
        {
            OutOfFlowCandidates.Add(item.Convert(OutOfFlowDirection, child.Size).Propagate(offset, relativeOffset));
        }

        DependsOnScrolling |= child.DependsOnScrolling;
        HasPostponedBoxes |= child.HasPostponedBoxes && Space.Fragmentainer is not null;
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
