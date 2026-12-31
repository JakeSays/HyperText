// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css;
using HyperText.Layout.Balancing;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Ruby;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;

namespace HyperText.Layout.Inline;

// Lays out one line: finds a place beside the floating boxes, fills it with content, and aligns the
// content.
internal sealed class LineLayoutAlgorithm
{
    private readonly InlineContent _content;
    private readonly LayoutBlock _block;
    private readonly ConstraintSpace _space;
    private readonly LineLayoutContext _context;
    private readonly bool _isRightToLeft;

    // Decides where the lines end if the block has balanced lines, or null
    private readonly LineBalancer? _balancer;

    // These two exist as soon as the content of the line is known. Each new attempt replaces them.
    private LineFragmentBuilder _builder = null!;
    private LineBoxStack _boxes = null!;

    // The floating boxes at the start of the line that depend on the position of the block
    private AdjoiningObjects _leadingObjects;

    // The place of the line before floating boxes push it down
    private LayoutUnit StartOffset => _space.ForcedBlockOffset ?? (_space.FlowOffset.Block + _space.MarginStrut.Sum);

    public LineLayoutAlgorithm(InlineContent content, ConstraintSpace space, LineLayoutContext context)
    {
        _content = content;
        _block = content.Block;
        _space = space;
        _context = context;
        _isRightToLeft = space.Direction.IsRightToLeft;
        _balancer = context.SpannerPath is null && context.Start is not { IsInParallelFlow: true }
            ? context.GetBalancer(content)
            : null;
    }

    public LayoutResult Layout()
    {
        var canUseCache = CanUseCache();
        if (canUseCache && _content.LineCache.Find(_context.Start!, _space, _block.Tree.LayoutNumber) is { } knownLine)
        {
            _context.UseLine(knownLine.Fragment);
            return new LayoutResult(knownLine.Fragment, _space, knownLine.LineOffset, StartOffset);
        }

        var result = LayoutLine();
        _balancer?.CancelLine();
        if (canUseCache && IsOnlyText(result))
        {
            _content.LineCache.Add(_context.Start!, result);
        }

        return result;
    }

    // Whether an earlier attempt to find the height of the columns can have created the same line.
    private bool CanUseCache()
    {
        if (_space.Fragmentainer is not { Kind: FragmentainerKind.Column }
            || _balancer is not null
            || _context is not { SpannerPath: null, Start: { IsInParallelFlow: false, BlockToken: null, Ruby: null } }
            || _block.Tree.HasAnnotations
            || LineTruncator.IsNecessary(_block))
        {
            return false;
        }

        return _space is { HasClearanceOffset: false, AdjoiningObjects: AdjoiningObjects.None, RemainingLines: null, TextBoxTrims: TextBoxTrims.None }
            && _space.MarginStrut == default
            && _space.ExclusionSpace.GetFullClearance() <= StartOffset;
    }

    // Whether the line does not contain anything that could look different in a column with another
    // height.
    private bool IsOnlyText(LayoutResult result)
    {
        return result is { Status: LayoutStatus.Success, SpaceShortage: null, ClearanceAfterLine: null, IsPushedByFloats: false }
            && result.Fragment is LineFragment { IsIndependent: true }
            && _context.ParallelTokens is null or { Count: 0 }
            && _builder.Children.TrueForAll(static child => child.Result is null or { Fragment: BoxFragment { IsInlineBox: true } });
    }

    private LayoutResult LayoutLine()
    {
        // The layout of the same line can happen several times.
        _context.ClearParallelTokens();
        var exclusionSpace = _space.ExclusionSpace;
        var leadingFloats = PlaceLeadingFloats(ref exclusionSpace);
        var isPushedByFloats = false;
        var blockOffset = StartOffset;
        if (_space.HasClearanceOffset && blockOffset < _space.ClearanceOffset)
        {
            blockOffset = _space.ClearanceOffset;
            isPushedByFloats = true;
        }

        if (_context.Start is null && FindInitialLetterClearance() is var letterEnd && letterEnd > blockOffset)
        {
            blockOffset = letterEnd;
            isPushedByFloats = true;
        }

        // The line goes down until it fits beside the floating boxes. The last area always has the
        // full width.
        var origin = new FlowOffset(_space.FlowOffset.Line, blockOffset);
        var areas = exclusionSpace.FindOpportunities(origin, _space.AvailableSize.Inline, _isRightToLeft);
        var place = new LinePlace(_space, areas);
        while (!place.IsPastEnd)
        {
            var isLast = place.IsLast;
            var opportunity = place.CreateOpportunity();
            _balancer?.Prepare(_space, areas, place.Index, opportunity, leadingFloats, _context.Start, exclusionSpace);
            var line = CreateLine(opportunity, leadingFloats, exclusionSpace);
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
                place.MoveDown(opportunity, _block.Tree.CancellationToken);
                continue;
            }

            if (_space.Fragmentainer is not null)
            {
                ReportFloats(line);
                AddParallelTokens(line);
            }

            if (_block.IsInitialLetter)
            {
                line.Width = InitialLetters.MeasureWidth(line);
            }

            var content = PlaceLine(line, opportunity);
            if (!line.BlockStartAdjustment.IsZero)
            {
                _builder.LineBlockOffset = line.Offset.Block + line.BlockStartAdjustment;
                _builder.AnnotationOffset = line.AnnotationOffset;
            }

            var height = LayoutUnit.Max(_builder.LineHeight + line.AnnotationAdjustment + _builder.AnnotationOverflow, line.InitialLetterBlockSize);
            if ((!line.IsEmpty && place.ChangeLineHeight(opportunity, height)) || (!isLast && place.LeaveIfTooHigh(height)))
            {
                _context.ClearParallelTokens();
                continue;
            }

            _builder.IsIndependent = _space.ExclusionSpace.GetFullClearance() <= blockOffset
                && !isPushedByFloats
                && content is { InitialLetter: null, HasFloats: false, HasAbsoluteBoxes: false }
                && !_block.Tree.HasAnnotations
                && line.Content == _content
                && _space.RemainingLines is null
                && _space.TextBoxTrims is TextBoxTrims.None
                && !LineTruncator.IsNecessary(_block);
            return Finish(line);
        }

        throw new InvalidOperationException("The last area always has the full width.");
    }

    // The first line of a block with a large first letter is below the letter of an earlier block.
    // For all other blocks, the property "clear" has the same effect.
    private LayoutUnit FindInitialLetterClearance()
    {
        var sides = _content.HasInitialLetter
            ? FloatSides.Both
            : _block.Style.GetClearSides(_isRightToLeft);
        return _space.ExclusionSpace.GetInitialLetterClearance(sides);
    }

    // Fills the line with content. With balanced lines, it can already exist.
    private LineInfo CreateLine(LineOpportunity opportunity, LeadingFloats leadingFloats, ExclusionSpace exclusionSpace)
    {
        if (_balancer?.DequeueLine(_context.Start) is { } knownLine)
        {
            knownLine.Offset = new FlowOffset(opportunity.Left, opportunity.BlockOffset);
            StartBuilder(knownLine, exclusionSpace);
            return knownLine;
        }

        var breaker = new LineBreaker(
            _content,
            LineBreakMode.Content,
            _space,
            opportunity,
            leadingFloats,
            _context.Start,
            exclusionSpace)
        {
            SpannerPath = _context.SpannerPath,
        };
        _balancer?.SetEnd(breaker, _context.Start);
        var line = breaker.NextLine();
        StartBuilder(line, breaker.ExclusionSpace);
        return line;
    }

    private void StartBuilder(LineInfo line, ExclusionSpace exclusionSpace)
    {
        _builder = new LineFragmentBuilder(_block, line.Style, _space)
        {
            ExclusionSpace = exclusionSpace,
            AdjoiningObjects = _space.AdjoiningObjects,
            EndMarginStrut = _space.MarginStrut,
            BlockInInline = line.BlockInInline,
            Next = line.Next,
            IsInParallelFlow = _context.Start is { IsInParallelFlow: true },
            IsEmpty = line.IsEmpty,
            RemainingLines = line.BlockInInline is { } block
                ? block.RemainingLines
                : _space.RemainingLines,
        };
        _builder.AddAdjoiningObjects(_leadingObjects);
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
            if (!AddClearanceAfterLine(line))
            {
                return _builder.Abort(LayoutStatus.OutOfSpace);
            }

            _builder.Size = new LogicalSize(_builder.Size.Inline, _builder.LineHeight);
            if (!line.IsBlockInInline)
            {
                _builder.EndMarginStrut = default;
                _builder.RemainingLines--;
            }

            _builder.ResetAdjoiningObjects();
        }

        _context.Next = line.Next;
        _balancer?.FinishLine(line);
        if (line.Content == _content)
        {
            // The elements have other styles after the first line.
            _context.KeepBoxes(_boxes, line.EndItem);
        }

        return _builder.Build();
    }

    // The height of columns also depends on the floating boxes in their lines.
    private void ReportFloats(LineInfo line)
    {
        foreach (var part in line.Parts)
        {
            if (part.Float is { } box)
            {
                _builder.ReportFloat(box);
            }
        }
    }

    // Finds the floating boxes and blocks that continue on the next page while the text goes on
    // here.
    private void AddParallelTokens(LineInfo line)
    {
        foreach (var part in line.Parts)
        {
            var token = part.Float?.Token ?? part.Result?.FindBlockToken();
            if (token is null || part.Item.Kind is InlineItemKind.Atomic or InlineItemKind.InitialLetter)
            {
                continue;
            }

            if (part.Item.Kind is InlineItemKind.Float || token.IsAtBlockEnd || _builder.IsInParallelFlow)
            {
                _context.AddParallelToken(new LineContinuation(line.Content.GetUsualPosition(part.StartPosition), _block.Style, token));
            }
        }
    }

    // The attribute "clear" of the element "br". Returns false if the floating box continues on the
    // next page.
    private bool AddClearanceAfterLine(LineInfo line)
    {
        if (line.Parts.Count == 0 || line.Parts[^1].Item is not { Node: LayoutText { Kind: LayoutTextKind.LineBreak } } lineBreak)
        {
            return true;
        }

        var sides = lineBreak.Style.GetClearSides(_isRightToLeft);
        if (sides is FloatSides.None)
        {
            return true;
        }

        var end = _builder.LineBlockOffset!.Value + _builder.LineHeight - (_builder.EndTrim ?? LayoutUnit.Zero);
        _builder.ClearanceAfterLine = (_builder.ExclusionSpace.GetClearance(sides) - end).ClampNegativeToZero();

        // The next page does not matter in a box that cannot break, for example with "contain:
        // size".
        return _space.Fragmentainer is null || !_builder.ExclusionSpace.NeedsClearancePastPage(sides);
    }

    private PlacedFloat PlaceFloat(LayoutBox box, LayoutUnit blockOffset, ref ExclusionSpace exclusionSpace)
    {
        return LineBreaker.CreateFloatPlacement(_block, box, _space, blockOffset).Place(ref exclusionSpace);
    }

    // Floating boxes before any text get their place first, because they reduce the room for the
    // line.
    private LeadingFloats PlaceLeadingFloats(ref ExclusionSpace exclusionSpace)
    {
        if (_context.Start is { IsInParallelFlow: true } or { Ruby: not null })
        {
            return LeadingFloats.None;
        }

        // Floating boxes in ruby text find their place when the line is complete.
        LeadingFloats? floats = null;
        var index = _context.Start?.Position.Item ?? 0;
        while (index < _content.Items.Count && _content.Items[index] is { IsEmpty: true, Kind: not InlineItemKind.OpenRubyColumn })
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
            floats ??= new LeadingFloats();
            floats.Floats.Add(PlaceFloat(item.Box, _space.ExpectedBlockOffset, ref exclusionSpace));
            floats.LastItem = item.Index;
        }

        if (floats is null)
        {
            return LeadingFloats.None;
        }

        floats.EndItem = index;
        return floats;
    }

    private LineContentBuilder PlaceLine(LineInfo line, LineOpportunity opportunity)
    {
        var alignmentOffset = AlignText(line);
        var children = _builder.Children;
        var boxes = _context.RemoveBoxes();
        _boxes = boxes ?? new LineBoxStack(_content.Fonts, _block.Style.HasCentralBaseline);
        var content = new LineContentBuilder(_content, _space, _boxes, children);
        if (boxes is null && _context.Start is { } start)
        {
            content.RestoreBoxes(line, 0, start.Position.Item);
        }

        content.Build(line);
        if (line.IsBlockInInline)
        {
            AddBlockResult(line.Parts[^1].Result!);
        }

        // In text from right to left, the spaces at the end hang on the left side.
        var position = line.IsRightToLeft
            ? -line.HangingWidth
            : LayoutUnit.Zero;
        var inlineSize = _boxes.ComputeInlinePositions(children, position, line.IsBlockInInline);
        if (!line.IsRightToLeft)
        {
            inlineSize -= line.HangingWidth;
        }

        if (line.HasHeightIfEmpty || _boxes.HasRubyColumns)
        {
            _boxes.Line.EnsureTextMetrics();
        }

        var metrics = _boxes.Line.Metrics;
        if (content.InitialLetter is not null && metrics.IsEmpty)
        {
            metrics = default;
        }

        if (!line.IsEmpty && (_content.HasAnnotations || (line.IsLastLine && _space.SharesAnnotationSpace)))
        {
            line.AnnotationAdjustment = PlaceAnnotations(line, inlineSize, metrics);
        }

        var isClamped = _space.RemainingLines == 1;
        if (!line.IsBlockInInline && (isClamped || (line.HasOverflow && LineTruncator.IsNecessary(_block))))
        {
            inlineSize = LineTruncator.Truncate(line, _block, _content.Fonts, children, _boxes, inlineSize, isClamped);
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

        if (content.InitialLetter is { } initialLetter)
        {
            var lineOffset = new FlowOffset(_builder.LineOffset, line.Offset.Block);
            _builder.ExclusionSpace = _builder.ExclusionSpace.Add(InitialLetters.Place(line, initialLetter, children, metrics, _space, lineOffset));
        }

        if (content.HasAbsoluteBoxes)
        {
            PlaceAbsoluteBoxes(line, metrics);
        }

        if (content.HasFloats)
        {
            PlaceFloats(children, line, opportunity, metrics);
        }

        if (content.HasRelativeBoxes)
        {
            MoveRelativeBoxes(children);
        }

        if (_builder.Annotations is { } annotations)
        {
            foreach (var annotation in annotations)
            {
                if (content.HasFloats)
                {
                    PlaceFloats(annotation.Children, line, opportunity, metrics);
                }

                MoveRelativeBoxes(annotation.Children);
            }
        }

        var lineHeight = metrics.IsEmpty
            ? LayoutUnit.Zero
            : metrics.Height;
        _boxes.ApplyRelativePositions(_space, children);
        _boxes.CreateFragments(_space, children, lineHeight, line.IsBlockInInline);
        if (_boxes.HasRubyColumns)
        {
            _boxes.RubyColumns.Clear();
        }

        _builder.HasHangingSpaces = !line.HangingWidth.IsZero;
        if (line.IsEmpty)
        {
            return content;
        }

        if (!metrics.IsEmpty)
        {
            _builder.Metrics = metrics;
        }

        if (line.IsBlockInInline)
        {
            return content;
        }

        if (_space.TextBoxTrims is not TextBoxTrims.None)
        {
            TrimEdges(line, isClamped);
        }

        if (_block.IsInitialLetter)
        {
            metrics = InitialLetters.AdjustText(children, _content.Fonts);
            if (metrics.IsEmpty)
            {
                return content;
            }

            _builder.Metrics = metrics;
        }

        if (_block.IsCombinedText)
        {
            _builder.Size = new LogicalSize(LayoutUnit.Min(inlineSize, _block.CombinedTextSize), _builder.Size.Block);
            return content;
        }

        // Until now, the vertical positions started at the baseline.
        var distance = new LogicalOffset(LayoutUnit.Zero, metrics.Ascent);
        foreach (var child in children)
        {
            child.Move(distance);
        }

        if (_builder.Annotations is not null)
        {
            foreach (var annotation in _builder.Annotations)
            {
                annotation.MoveParts(distance);
            }
        }

        _builder.Size = new LogicalSize(inlineSize, _builder.Size.Block);
        return content;
    }

    // The results of a block that is the only content of the line are also those of the line.
    private void AddBlockResult(LayoutResult result)
    {
        _builder.Size = new LogicalSize(result.Fragment.GetSize(_space.Direction).Inline, _builder.Size.Block);
        _builder.EndMarginStrut = result.EndMarginStrut;
        _builder.ExclusionSpace = result.ExclusionSpace;
        _builder.AdjoiningObjects = result.AdjoiningObjects;
        _builder.MayHaveDescendantAboveStart |= result.Fragment.MayHaveDescendantAboveStart;
    }

    // Finds the places of all annotations and emphasis marks. The result is the distance that the
    // line has to move down because of them, or up if the annotations of the line before can use
    // free space of this one.
    private LayoutUnit PlaceAnnotations(LineInfo line, LayoutUnit inlineSize, LineMetrics metrics)
    {
        var children = _builder.Children;
        var extents = new AnnotationExtents(_content.Fonts);
        LineMetrics? annotationMetrics = null;
        if (_content.HasAnnotations)
        {
            var columns = _boxes.RubyColumns;
            if (columns.Count > 0)
            {
                var placement = RubyLinePlacement.Place(extents, children, inlineSize, metrics, columns);
                annotationMetrics = placement.Metrics;
                _builder.Annotations = placement.Columns;
            }

            extents.PlaceMarks(children, columns);
        }

        var room = extents.FindRoom(children, metrics, line.Style, annotationMetrics).Flip(_space.Direction.HasFlippedLines);
        _builder.AnnotationOverflow = room.OverflowBelow;
        _builder.AnnotationSpace = room.OverflowBelow.IsZero
            ? room.SpaceBelow
            : LayoutUnit.Zero;

        // The space at the end of the line before, or the overflow of its annotations as a negative
        // number
        var previousSpace = _space.AnnotationSpace;
        if (previousSpace < LayoutUnit.Zero && !room.SpaceAbove.IsZero)
        {
            return -LayoutUnit.Min(room.SpaceAbove, -previousSpace);
        }

        return previousSpace > LayoutUnit.Zero
            ? (room.OverflowAbove - previousSpace).ClampNegativeToZero()
            : room.OverflowAbove;
    }

    // Applies the property "text-box-trim". The line itself keeps its height, but starts earlier,
    // and the block ends before the end of the line.
    private void TrimEdges(LineInfo line, bool isClamped)
    {
        var requested = _space.TextBoxTrims;
        var trims = TextBoxTrims.None;
        if (requested.HasFlag(TextBoxTrims.ColumnStart) || (requested.HasFlag(TextBoxTrims.Start) && line.IsFirstLine))
        {
            trims |= TextBoxTrims.Start;
        }

        if (requested.HasFlag(TextBoxTrims.LineEnd)
            || (requested.HasFlag(TextBoxTrims.End) && line.Next is null)
            || (requested.HasFlag(TextBoxTrims.LimitEnd) && isClamped))
        {
            trims |= TextBoxTrims.End;
        }

        if (trims is TextBoxTrims.None)
        {
            return;
        }

        var lineMetrics = _builder.Metrics;
        var textMetrics = _boxes.TrimText(lineMetrics, line.Style, trims);
        var over = lineMetrics.Ascent - textMetrics.Ascent;
        var under = lineMetrics.Descent - textMetrics.Descent;
        var hasFlippedLines = _space.Direction.HasFlippedLines;
        if (trims.HasFlag(TextBoxTrims.Start))
        {
            // The place of the first letters is more important than the room for a large one, or
            // for annotations.
            line.InitialLetterAdjustment = LayoutUnit.Zero;
            line.AnnotationAdjustment = LayoutUnit.Zero;
            _builder.LineBlockOffset -= hasFlippedLines
                ? under
                : over;
        }

        if (trims.HasFlag(TextBoxTrims.End))
        {
            _builder.EndTrim = hasFlippedLines
                ? over
                : under;
        }
    }

    // The distance of the text from the left side of the free area
    private LayoutUnit AlignText(LineInfo line)
    {
        var freeSpace = line.AvailableWidth - line.VisibleWidth;
        var textAlign = line.TextAlign;
        if (textAlign is CssValueKeyword.Justify)
        {
            if (Justification.Justify(line, freeSpace))
            {
                return LayoutUnit.Zero;
            }

            textAlign = CssValueKeyword.Start;
        }

        return BoxEdges.GetLineOffset(textAlign, line.IsRightToLeft, freeSpace);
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

    private void PlaceFloats(List<LineChild> children, LineInfo line, LineOpportunity opportunity, LineMetrics lineMetrics)
    {
        var metrics = line.IsEmpty
            ? default
            : lineMetrics;
        var blockOffset = line.IsEmpty
            ? _space.ExpectedBlockOffset
            : line.Offset.Block + line.BlockStartAdjustment;
        foreach (var child in children)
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
                _builder.ReportFloat(place);
                if (place.Token is { } token)
                {
                    var item = child.Item;
                    var position = line.Content.GetUsualPosition(new InlinePosition(item.Index, item.Start));
                    _context.AddParallelToken(new LineContinuation(position, item.Style, token));
                }

                if (place.IsOnNextPage)
                {
                    continue;
                }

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
    private void MoveRelativeBoxes(List<LineChild> children)
    {
        foreach (var child in children)
        {
            if (child.Result?.Fragment is BoxFragment { IsInlineBox: false } box)
            {
                child.Move(RelativePositions.GetLineOffset(box.Style, _space.Direction, _space.AvailableSize));
            }
        }
    }
}
