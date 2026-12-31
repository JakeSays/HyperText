// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Css.Properties;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Grids;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Absolute;

// The box that the size and the position of an absolute box relate to. On paper, it can have
// several fragments.
internal sealed class AbsoluteContainer
{
    private readonly BoxFragmentBuilder? _builder;

    // The border together with the room for scroll bars
    private readonly BoxStrut _border;

    // The areas in a grid, or null if everything relates to the whole box
    private readonly AbsoluteAreas? _areas;

    // The anchors on all pages together, or null if they come from the builder or from the parts of
    // the box
    private readonly Func<AnchorCollector, ImmutableArray<AnchorPlace>>? _findAnchors;

    // The sides where the box has content outside of its area that the user can scroll to
    private readonly LogicalSides _scrollableSides;

    public LayoutBox Box { get; }

    public CssWritingDirection Direction { get; }

    // The size with the border, of all fragments together
    public LogicalSize Size { get; }

    // The column around the container while its height is not known, or null. The absolute boxes
    // also count for this height.
    public FragmentainerSpace? Column { get; }

    // See ConstraintSpace.
    public bool SharesAnnotationSpace { get; }

    // See ConstraintSpace.
    public bool IsOwnMeasurement => _builder is { Space.IsOwnMeasurement: true };

    public AbsoluteContainer(BoxFragmentBuilder builder)
    {
        _builder = builder;
        Column = builder.Space.Fragmentainer is { HasKnownSize: false } column
            ? column
            : null;
        SharesAnnotationSpace = builder.Space.SharesAnnotationSpace;
        _border = builder.Border + builder.ScrollbarRoom;
        _areas = builder.AbsoluteAreas;
        Box = builder.Box!;
        Direction = builder.Direction;
        Size = builder.Size;
        _scrollableSides = Box.ScrollableSides;
    }

    // This is for a box on paper, after the layout of all of its fragments. One of them contains
    // the absolute box.
    public AbsoluteContainer(LayoutBox box, BoxFragment part)
    {
        Box = box;
        SharesAnnotationSpace = box.Tree.HasAnnotations;
        Direction = box.Style.Direction;
        Size = new LogicalSize(part.GetSize(Direction).Inline, box.GetTotalBlockSize(Direction));

        // The border at the start is only on the first page, and that at the end only on the last
        // one.
        var parts = box.GetParts();
        _border = Direction.ToLogical(parts[0].Box.Borders);
        _border.BlockEnd = Direction.ToLogical(box.GetEndPart().Borders).BlockEnd;
        _areas = part.AbsoluteAreas;
    }

    // This is for boxes that relate to the paper itself. The size is that of the first page. The
    // function adds the anchors on all pages.
    public AbsoluteContainer(LayoutTree tree, Func<AnchorCollector, ImmutableArray<AnchorPlace>> findAnchors)
    {
        _findAnchors = findAnchors;
        Box = tree.Root;
        SharesAnnotationSpace = tree.HasAnnotations;
        Direction = Box.Style.Direction;
        Size = Direction.ToLogical(tree.WindowSize);
    }

    // The area that the position and the size of the box relate to
    public LogicalRect FindArea(OutOfFlowBox candidate)
    {
        if (candidate.InlineContainer is not null)
        {
            return FindInlineRect(candidate, candidate.InlineContainer);
        }

        return FindGridArea(candidate.Box, FindPaddingBox());
    }

    // The object that finds the anchors of a box
    public AnchorResolver CreateResolver(OutOfFlowBox candidate)
    {
        // Relative positions of the inline container also move the anchors in it.
        var size = Direction.ToPhysical(Size);
        var move = candidate.InlineContainerOffset;
        var area = Move(FindArea(candidate));
        ContainerAreas areas;
        if (candidate.InlineContainer is not null)
        {
            areas = new ContainerAreas(area, area, area, area);
        }
        else
        {
            var limitArea = Move(FindPaddingBox());
            var content = _scrollableSides is LogicalSides.None
                ? FindPaddingBox()
                : FindScrollableArea();

            // The window does not scroll fixed boxes.
            var anchoredArea = candidate.Box.Style.IsFixed && Box == Box.Tree.Root
                ? area
                : Move(FindGridArea(candidate.Box, content));
            areas = new ContainerAreas(area, anchoredArea, limitArea, Move(content));
        }

        return new AnchorResolver(candidate.Box, FindAnchors(size), candidate.InlineContainer?.Style.Direction ?? Direction, areas);

        PhysicalRect Move(LogicalRect rect)
        {
            rect.Offset += move;
            return Direction.ToPhysical(rect, size);
        }
    }

    // How far a box that is too large can go beyond its area. A side that the user can scroll to
    // does not have a limit. The other argument contains the changes because of the anchor, or
    // null.
    public BoxStrut FindOverflowLimits(OutOfFlowBox candidate, AnchoredPosition? position)
    {
        BoxStrut limits;
        if (position is not null)
        {
            limits = Direction.ToLogical(new PhysicalStrut(
                position.LimitArea.Top - position.Area.Top,
                position.Area.Right - position.LimitArea.Right,
                position.Area.Bottom - position.LimitArea.Bottom,
                position.LimitArea.Left - position.Area.Left));
        }
        else if (_areas is null || candidate.InlineContainer is not null)
        {
            limits = default;
        }
        else
        {
            // The area can be a part of the grid, but the box can overlap all of it.
            var paddingBox = FindPaddingBox();
            var area = FindGridArea(candidate.Box, paddingBox);
            limits = new BoxStrut(
                paddingBox.Offset.Inline - area.Offset.Inline,
                area.InlineEnd - paddingBox.InlineEnd,
                paddingBox.Offset.Block - area.Offset.Block,
                area.BlockEnd - paddingBox.BlockEnd);
        }

        var isInWindow = candidate.Box.Style.IsFixed && Box == Box.Tree.Root;
        if (_scrollableSides is LogicalSides.None || isInWindow || candidate.InlineContainer is not null)
        {
            return limits;
        }

        return new BoxStrut(
            Limit(limits.InlineStart, LogicalSides.InlineStart),
            Limit(limits.InlineEnd, LogicalSides.InlineEnd),
            Limit(limits.BlockStart, LogicalSides.BlockStart),
            Limit(limits.BlockEnd, LogicalSides.BlockEnd));

        LayoutUnit Limit(LayoutUnit limit, LogicalSides side)
        {
            return _scrollableSides.HasFlag(side)
                ? LayoutUnit.Minimum
                : limit;
        }
    }

    private LogicalRect FindPaddingBox()
    {
        return new LogicalRect(_border.StartOffset, Size.Shrink(_border));
    }

    private LogicalRect FindGridArea(LayoutBox box, LogicalRect paddingBox)
    {
        return _areas?.GetArea(box, paddingBox) ?? paddingBox;
    }

    // The padding box together with all content that the user can scroll to
    private LogicalRect FindScrollableArea()
    {
        var area = FindPaddingBox();
        if (_builder?.ContentArea is not { } content)
        {
            return area;
        }

        var padding = _builder.Padding;
        var inlineStart = area.Offset.Inline;
        var inlineEnd = area.InlineEnd;
        var blockStart = area.Offset.Block;
        var blockEnd = area.BlockEnd;
        if (_scrollableSides.HasFlag(LogicalSides.InlineStart))
        {
            inlineStart = LayoutUnit.Min(inlineStart, content.Offset.Inline - padding.InlineStart);
        }
        else
        {
            inlineEnd = LayoutUnit.Max(inlineEnd, content.InlineEnd + padding.InlineEnd);
        }

        if (_scrollableSides.HasFlag(LogicalSides.BlockStart))
        {
            blockStart = LayoutUnit.Min(blockStart, content.Offset.Block - padding.BlockStart);
        }
        else
        {
            blockEnd = LayoutUnit.Max(blockEnd, content.BlockEnd + padding.BlockEnd);
        }

        return new LogicalRect(new LogicalOffset(inlineStart, blockStart), new LogicalSize(inlineEnd - inlineStart, blockEnd - blockStart));
    }

    // On paper, the anchors in all parts of the box count, as if the parts were below each other.
    private ImmutableArray<AnchorPlace> FindAnchors(PhysicalSize size)
    {
        if (_builder is not null)
        {
            return _builder.FindAnchors();
        }

        var collector = new AnchorCollector(Box, size);
        if (_findAnchors is not null)
        {
            return _findAnchors(collector);
        }

        foreach (var part in Box.GetParts())
        {
            var rect = new LogicalRect(new LogicalOffset(LayoutUnit.Zero, part.Box.Part!.PreviousBlockSize), part.Box.GetSize(Direction));
            collector.AddAll(part.Box, Direction.ToPhysical(rect, size).Offset);
        }

        return collector.Finish();
    }

    // An inline element contains absolute boxes from its start in the first line to its end in the
    // last one.
    private LogicalRect FindInlineRect(OutOfFlowBox candidate, LayoutInline inline)
    {
        LogicalRect? first = null;
        LogicalRect? last = null;
        var firstLine = -1;
        var lastLine = -1;
        var line = -1;
        var isBlock = false;
        var isEmpty = false;
        foreach (var part in FindLineParts())
        {
            foreach (var item in part.Lines)
            {
                if (item.Kind is LineItemKind.Line)
                {
                    line++;
                    isBlock = item.IsBlockInInline;
                    isEmpty = item.IsEmptyLine;
                }

                // Only the parts of the element around text count, and not those around a block.
                if (item.Kind is not LineItemKind.Box || item.Node != inline || isBlock)
                {
                    continue;
                }

                var rect = Direction.ToLogical(item.Rect, part.Size);
                rect.Offset += new LogicalOffset(LayoutUnit.Zero, part.BlockOffset);
                if (firstLine < 0)
                {
                    firstLine = line;
                    lastLine = line;
                }

                if (firstLine == line)
                {
                    first = first?.Unite(rect) ?? rect;
                }

                if (lastLine == line)
                {
                    last = last?.Unite(rect) ?? rect;
                }
                else if (!isEmpty)
                {
                    last = rect;
                    lastLine = line;
                }
            }
        }

        // If such a part is missing, Chromium uses the corner of the block.
        var corner = Direction.ToLogical(default(PhysicalRect), Direction.ToPhysical(Size));
        first ??= corner;
        last ??= corner;
        var borders = BoxEdges.ComputeBorders(inline.Style);
        if (inline.Style.Direction != Direction)
        {
            borders.InlineStart = LayoutUnit.Zero;
            borders.InlineEnd = LayoutUnit.Zero;
        }

        var start = first.Value.Offset + borders.StartOffset;
        var size = new LogicalSize(
            (last.Value.InlineEnd - borders.InlineEnd - start.Inline).ClampNegativeToZero(),
            (last.Value.BlockEnd - borders.BlockEnd - start.Block).ClampNegativeToZero());
        var relativeOffset = candidate.InlineContainerOffset;
        return new LogicalRect(new LogicalOffset(start.Inline - relativeOffset.Inline, start.Block - relativeOffset.Block), size);
    }

    private List<LinePart> FindLineParts()
    {
        if (_builder is not null)
        {
            var size = Direction.ToPhysical(Size);
            return [new LinePart(_builder.CreateLines(size), size, LayoutUnit.Zero)];
        }

        var parts = new List<LinePart>();
        foreach (var part in Box.GetParts())
        {
            parts.Add(new LinePart(part.Box.OriginalLines, part.Box.Size, part.Box.Part!.PreviousBlockSize));
        }

        return parts;
    }

    private readonly struct LinePart
    {
        public ImmutableArray<LineItem> Lines { get; }

        public PhysicalSize Size { get; }

        public LayoutUnit BlockOffset { get; }

        public LinePart(ImmutableArray<LineItem> lines, PhysicalSize size, LayoutUnit blockOffset)
        {
            Lines = lines;
            Size = size;
            BlockOffset = blockOffset;
        }
    }
}
