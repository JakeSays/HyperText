// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Layout.Text;

namespace Std.Html.Layout.Inline;

// Lays out one line: finds a place beside the floating boxes, fills it with content, and aligns the content.
internal sealed partial class LineLayoutAlgorithm
{
    private readonly InlineContent _content;
    private readonly LayoutBlock _block;
    private readonly ConstraintSpace _space;
    private readonly LineLayoutContext _context;
    private readonly bool _isRightToLeft;
    private readonly bool _isQuirky;
    private LineFragmentBuilder _builder;
    private LineBoxStack _boxes;

    // The floating boxes at the start of the line that depend on the position of the block
    private AdjoiningObjects _leadingObjects;
    private bool _hasFloats;
    private bool _hasAbsoluteBoxes;
    private bool _hasRelativeBoxes;

    public LineLayoutAlgorithm(InlineContent content, ConstraintSpace space, LineLayoutContext context)
    {
        _content = content;
        _block = content.Block;
        _space = space;
        _context = context;
        _isRightToLeft = space.Direction.IsRightToLeft;
        _isQuirky = _block.Tree.HasQuirkyLines;
        _builder = new LineFragmentBuilder(_block, _block.Style, space);
        _boxes = new LineBoxStack(content.Fonts, _block.Style.HasCentralBaseline);
    }

    public LayoutResult Layout()
    {
        var exclusionSpace = _space.ExclusionSpace;
        var leadingFloats = PlaceLeadingFloats(ref exclusionSpace);
        var isPushedByFloats = false;
        var blockOffset = _space.ForcedBlockOffset ?? (_space.FlowOffset.Block + _space.MarginStrut.Sum);
        if (_space.HasClearanceOffset && blockOffset < _space.ClearanceOffset)
        {
            blockOffset = _space.ClearanceOffset;
            isPushedByFloats = true;
        }

        // The line goes down until it fits beside the floating boxes. The last area always has the full width.
        var origin = new FlowOffset(_space.FlowOffset.Line, blockOffset);
        var areas = exclusionSpace.FindOpportunities(origin, _space.AvailableSize.Inline, _isRightToLeft);
        for (var i = 0; i < areas.Count; i++)
        {
            var isLast = i == areas.Count - 1;
            var opportunity = new LineOpportunity(areas[i], _space.FlowOffset.Line, _space.AvailableSize.Inline, _isRightToLeft);
            var breaker = new LineBreaker(
                _content,
                LineBreakMode.Content,
                _space,
                opportunity,
                leadingFloats,
                _context.Start,
                exclusionSpace);
            var line = breaker.NextLine();
            StartBuilder(line, breaker.ExclusionSpace);
            if (line.BlockInInline is { } blockResult)
            {
                if (blockResult.Status is not LayoutStatus.Success)
                {
                    return blockResult;
                }

                _builder.IsPushedByFloats = blockResult.IsPushedByFloats;
                _builder.HasModifiedMarginStrut = !blockResult.IsPushedByFloats && blockResult.HasModifiedMarginStrut;
            }

            if (!line.IsEmpty)
            {
                SetPosition(line, blockOffset, isPushedByFloats);
                if (_builder.AdjoiningObjects is not AdjoiningObjects.None && blockOffset != _space.ExpectedBlockOffset)
                {
                    return _builder.Abort(LayoutStatus.BlockOffsetResolved);
                }
            }

            var isLimited = !opportunity.IsUnlimited(_space.AvailableSize.Inline);
            if (line.HasOverflow && isLimited && _block.Style.WrapsLines && !isLast)
            {
                continue;
            }

            CreateLine(line, opportunity);
            if (_builder.LineHeight > areas[i].BlockSize && !isLast)
            {
                continue;
            }

            _builder.IsIndependent = _space.ExclusionSpace.GetClearance(FloatSides.Both) <= blockOffset
                && !isPushedByFloats
                && !_hasFloats
                && !_hasAbsoluteBoxes
                && !LineTruncator.IsNecessary(_block);
            return Finish(line);
        }

        throw new InvalidOperationException("The last area always has the full width.");
    }

    private void StartBuilder(LineInfo line, ExclusionSpace exclusionSpace)
    {
        _builder = new LineFragmentBuilder(_block, line.Style, _space)
        {
            ExclusionSpace = exclusionSpace,
            AdjoiningObjects = _space.AdjoiningObjects,
            EndMarginStrut = _space.MarginStrut,
            BlockInInline = line.BlockInInline,
            HasNextLine = line.Next is not null,
            IsEmpty = line.IsEmpty,
        };
        _builder.AddAdjoiningObjects(_leadingObjects);
        _hasFloats = false;
        _hasAbsoluteBoxes = false;
        _hasRelativeBoxes = false;
    }

    private void SetPosition(LineInfo line, LayoutUnit blockOffset, bool isPushedByFloats)
    {
        if (line.BlockInInline?.BlockOffset is { } resultOffset)
        {
            _builder.BlockOffset = resultOffset;
            _builder.LineBlockOffset = resultOffset;
            return;
        }

        _builder.BlockOffset = blockOffset;
        _builder.LineBlockOffset = line.Offset.Block;
        _builder.IsPushedByFloats |= isPushedByFloats;
    }

    private LayoutResult Finish(LineInfo line)
    {
        if (line.IsEmpty)
        {
            _builder.IsSelfCollapsing = true;
            if (_space.ForcedBlockOffset is { } forcedOffset)
            {
                _builder.BlockOffset = forcedOffset;
                _builder.LineBlockOffset = forcedOffset;
            }
        }
        else
        {
            AddClearanceAfterLine(line);
            _builder.Size = new LogicalSize(_builder.Size.Inline, _builder.LineHeight);
            if (!line.IsBlockInInline)
            {
                _builder.EndMarginStrut = default;
            }

            _builder.ResetAdjoiningObjects();
        }

        _context.Next = line.Next;
        _context.KeepBoxes(_boxes, line.EndItem);
        return _builder.Build();
    }

    // The attribute "clear" of the element "br"
    private void AddClearanceAfterLine(LineInfo line)
    {
        if (line.Parts.Count == 0 || line.Parts[^1].Item.Node is not LayoutText { Kind: LayoutTextKind.LineBreak } lineBreak)
        {
            return;
        }

        var sides = lineBreak.Style.GetClearSides(_isRightToLeft);
        if (sides is FloatSides.None)
        {
            return;
        }

        var end = _builder.LineBlockOffset!.Value + _builder.LineHeight;
        _builder.ClearanceAfterLine = (_builder.ExclusionSpace.GetClearance(sides) - end).ClampNegativeToZero();
    }

    private LogicalSize FindPercentageSize(LayoutBox box)
    {
        return box.Kind is LayoutBoxKind.Replaced
            ? _space.ReplacedChildPercentageSize
            : _space.PercentageSize;
    }

    private PlacedFloat PlaceFloat(LayoutBox box, LayoutUnit blockOffset, ref ExclusionSpace exclusionSpace)
    {
        return FloatPlacement.Place(
            box,
            _block,
            _space.Direction,
            new FlowOffset(_space.FlowOffset.Line, blockOffset),
            _space.AvailableSize,
            FindPercentageSize(box),
            ref exclusionSpace);
    }

    // Floating boxes before any text get their place first, because they reduce the room for the line.
    private LeadingFloats PlaceLeadingFloats(ref ExclusionSpace exclusionSpace)
    {
        var floats = new LeadingFloats();
        var index = _context.Start?.Position.Item ?? 0;
        while (index < _content.Items.Count && _content.Items[index].IsEmpty)
        {
            var item = _content.Items[index];
            index++;
            if (item.Kind is not InlineItemKind.Float)
            {
                continue;
            }

            _leadingObjects |= item.Style.GetFloatSide(_isRightToLeft) is FloatSide.Left
                ? AdjoiningObjects.LeftFloat
                : AdjoiningObjects.RightFloat;
            floats.Floats.Add(PlaceFloat(item.Box, _space.ExpectedBlockOffset, ref exclusionSpace));
        }

        floats.EndItem = index;
        return floats;
    }

    private void CreateLine(LineInfo line, LineOpportunity opportunity)
    {
        var alignmentOffset = AlignText(line);
        _boxes = _context.TakeBoxes() ?? RestoreBoxes(line);
        AddParts(line);
        var children = _builder.Children;

        // In text from right to left, the spaces at the end hang on the left side.
        var position = line.IsRightToLeft
            ? -line.HangingWidth
            : LayoutUnit.Zero;
        var inlineSize = _boxes.ComputeInlinePositions(children, position, line.IsBlockInInline);
        if (!line.IsRightToLeft)
        {
            inlineSize -= line.HangingWidth;
        }

        if (line.HasHeightIfEmpty)
        {
            _boxes.Line.EnsureTextMetrics();
        }

        var metrics = _boxes.Line.Metrics;
        if (line.HasOverflow && !line.IsBlockInInline && LineTruncator.IsNecessary(_block))
        {
            inlineSize = LineTruncator.Truncate(line, _block, _content.Fonts, children, _boxes, inlineSize);
        }

        inlineSize = inlineSize.ClampNegativeToZero();
        if (line.IsBlockInInline)
        {
            _builder.LineOffset = _space.FlowOffset.Line;
        }
        else
        {
            var indent = line.IsRightToLeft
                ? LayoutUnit.Zero
                : line.TextIndent;
            _builder.LineOffset = line.Offset.Line + alignmentOffset + indent;
        }

        if (_hasAbsoluteBoxes)
        {
            PlaceAbsoluteBoxes(line, metrics);
        }

        if (_hasFloats)
        {
            PlaceFloats(line, opportunity, metrics);
        }

        if (_hasRelativeBoxes)
        {
            MoveRelativeBoxes();
        }

        var lineHeight = metrics.IsEmpty
            ? LayoutUnit.Zero
            : metrics.Height;
        _boxes.ApplyRelativePositions(_space, children);
        _boxes.CreateFragments(_space, children, lineHeight, line.IsBlockInInline);
        if (line.IsEmpty)
        {
            return;
        }

        if (!metrics.IsEmpty)
        {
            _builder.Metrics = metrics;
        }

        if (line.IsBlockInInline)
        {
            return;
        }

        // Until now, the vertical positions started at the baseline.
        foreach (var child in children)
        {
            child.Move(new LogicalOffset(LayoutUnit.Zero, metrics.Ascent));
        }

        _builder.Size = new LogicalSize(inlineSize, _builder.Size.Block);
    }

    // The distance of the text from the left side of the free area
    private LayoutUnit AlignText(LineInfo line)
    {
        var freeSpace = line.AvailableWidth - line.VisibleWidth;
        var textAlign = line.TextAlign;
        if (textAlign is CssValueKeyword.Justify)
        {
            if (Justification.Justify(line, _content.Text, freeSpace))
            {
                return LayoutUnit.Zero;
            }

            textAlign = CssValueKeyword.Start;
        }

        return BoxEdges.GetLineOffset(textAlign, line.IsRightToLeft, freeSpace);
    }

    // Creates the state of the elements that are open at the start of the line.
    private LineBoxStack RestoreBoxes(LineInfo line)
    {
        var boxes = new LineBoxStack(_content.Fonts, _block.Style.HasCentralBaseline);
        if (_context.Start is null)
        {
            return boxes;
        }

        var children = new List<LineChild>();
        boxes.Begin(line.Style, line.IsEmpty, _isQuirky, children);
        foreach (var item in _content.FindOpenTags(_context.Start.Position.Item))
        {
            var part = new LinePart(item, item.Start, item.End, false, false, false);
            LineBreaker.ComputeEdges(item, _space, part);
            OpenElement(boxes, item, part, children);
        }

        return boxes;
    }

    private InlineBoxState OpenElement(LineBoxStack boxes, InlineItem item, LinePart part, List<LineChild> children)
    {
        var state = boxes.Open(item, part, children);
        if (!_isQuirky || !item.IsEmpty)
        {
            state.AddTextMetrics();
        }

        return state;
    }

    private void PlaceAbsoluteBoxes(LineInfo line, LineMetrics lineMetrics)
    {
        var metrics = line.IsEmpty
            ? default
            : lineMetrics;

        // The left or right edge of the block, in the coordinates of the line
        var blockEdge = _space.FlowOffset.Line - _builder.LineOffset;
        if (_isRightToLeft)
        {
            blockEdge += _space.AvailableSize.Inline;
        }

        var children = _builder.Children;
        var hasContent = false;
        for (var i = 0; i < children.Count; i++)
        {
            // A block would start below the line if something is before it.
            var child = line.IsRightToLeft
                ? children[children.Count - 1 - i]
                : children[i];
            if (!child.IsAbsolute)
            {
                hasContent |= child.HasInflowContent || child.HasVisibleStart;
                continue;
            }

            if (child.Item!.Style.Box.OriginalDisplay.IsInline)
            {
                child.Rect = new LogicalRect(new LogicalOffset(child.Rect.Offset.Inline, -metrics.Ascent), default);
                _builder.AddAdjoiningObjects(AdjoiningObjects.InlineAbsolute);
                continue;
            }

            var top = hasContent
                ? metrics.Descent
                : -metrics.Ascent;
            child.Rect = new LogicalRect(new LogicalOffset(blockEdge, top), default);
        }
    }

    private void PlaceFloats(LineInfo line, LineOpportunity opportunity, LineMetrics lineMetrics)
    {
        var metrics = line.IsEmpty
            ? default
            : lineMetrics;
        var blockOffset = line.IsEmpty
            ? _space.ExpectedBlockOffset
            : line.Offset.Block;
        foreach (var child in _builder.Children)
        {
            if (!child.IsFloat)
            {
                continue;
            }

            if (child.Result is null)
            {
                // The box did not fit beside the text, so its place is below the line.
                var exclusionSpace = _builder.ExclusionSpace;
                var place = PlaceFloat(child.Item!.Box, opportunity.BlockOffset + metrics.Height, ref exclusionSpace);
                _builder.ExclusionSpace = exclusionSpace;
                child.Result = place.Result;
                child.FlowOffset = place.Offset;
            }

            var block = _space.Direction.HasFlippedLines
                ? blockOffset + metrics.Descent - child.FlowOffset.Block - child.GetSize(_space).Block
                : child.FlowOffset.Block - blockOffset - metrics.Ascent;
            child.Rect = new LogicalRect(new LogicalOffset(child.FlowOffset.Line - _builder.LineOffset, block), default);
        }
    }

    // Moves images and other boxes with "position: relative". Elements follow later.
    private void MoveRelativeBoxes()
    {
        foreach (var child in _builder.Children)
        {
            if (child.Result?.Fragment is BoxFragment { IsInlineBox: false } box)
            {
                child.Move(RelativePositions.GetLineOffset(box.Style, _space.Direction, _space.AvailableSize));
            }
        }
    }
}
