// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HyperText.Css.Properties;
using HyperText.Layout.Absolute;
using HyperText.Layout.Boxes;
using HyperText.Layout.Columns;
using HyperText.Layout.Constraints;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Blocks;

// Lays out a block with other blocks or lines, from the top to the bottom.
//
// The position of a block in its formatting context is not known at first, because its margin can
// collapse with those of its first child, and so on. Floating boxes need the position, however. The
// layout therefore assumes one. When the position turns out to be different, the layout stops and
// starts again with the right one.
internal sealed partial class BlockLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly ComputedStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _edges;
    private readonly LogicalSize _childAvailableSize;
    private readonly LogicalSize _percentageSize;
    private readonly LogicalSize _replacedPercentageSize;
    private readonly bool _isRightToLeft;

    // The number of lines within the limit of "-webkit-line-clamp" at the start, or null
    private readonly int? _lineLimit;

    // Where the last line with content starts, if an earlier layout has found it.
    private readonly InlinePosition? _lastLine;
    private LayoutUnit _intrinsicBlockSize;

    // Where the lines start, if a later layout can use them again
    private List<LineStart>? _lineStarts;

    // Where the block continues, or null at its start
    private readonly BlockBreakToken? _token;

    // The place for the break, if an earlier layout has found it.
    private readonly EarlyBreak? _earlyBreak;

    // The way to the next element with "column-span: all", if it is in the block
    private readonly SpannerPath? _spannerPath;

    // Whether the block started on an earlier page.
    private readonly bool _isResuming;

    // Whether something separates the start of the block from the next child, so the page can end
    // between them.
    private bool _canBreakBeforeNext;

    // The number of lines before the first one that does not fit, or zero
    private int _firstOverflowingLine;

    // Whether enough lines for the next page follow after the first one that does not fit.
    private bool _hasEnoughWidows;

    // Whether something already relied on the assumed position of the block.
    private bool _abortsOnNewOffset;

    private LineClampState _lineClamp;
    private TextBoxTrimState _textTrims;
    private MarginTrimState _marginTrims;

    // The position of the block in its formatting context, or that of its container as long as the
    // own one is not known.
    private LayoutUnit FlowBlockOffset => _builder.BlockOffset ?? _space.FlowOffset.Block;

    public BlockLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input = default)
        : this(box, space, geometry, input, LineClampState.FindLimit(box.Style) ?? space.RemainingLines, null)
    {
    }

    private BlockLayoutAlgorithm(
        LayoutBlock box,
        ConstraintSpace space,
        BoxGeometry geometry,
        BreakInput input,
        int? remainingLines,
        InlinePosition? lastLine)
    {
        _lineLimit = remainingLines;
        _lastLine = lastLine;
        _lineClamp = new LineClampState(remainingLines);
        _box = box;
        _style = box.Style;
        _space = space;
        _token = input.Token;
        _earlyBreak = input.EarlyBreak;
        _spannerPath = input.SpannerPath;
        _isResuming = input.Token is { IsBreakInside: true };
        _builder = new BoxFragmentBuilder(box, space, geometry, input) { ExclusionSpace = space.ExclusionSpace };
        _textTrims = new TextBoxTrimState(box, _builder, _isResuming, lastLine);
        _marginTrims = new MarginTrimState(box.ContentStyle);
        _edges = geometry.Edges;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry);
        _percentageSize = BoxSizes.ComputeChildPercentageSize(space, box, _childAvailableSize);
        _replacedPercentageSize = BoxSizes.ComputeReplacedChildPercentageSize(space, box, _childAvailableSize, geometry);
        _isRightToLeft = space.Direction.IsRightToLeft;
        if (box.IsListItem && !space.IsAnonymous && _token is not { HasListMarker: false })
        {
            _builder.ListMarker = box.Marker;
        }
    }

    public static LayoutResult Layout(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        var algorithm = new BlockLayoutAlgorithm(box, space, geometry, input);
        var result = algorithm.Layout();

        // All repetitions remember their reason, so each of them happens once at most.
        while (result.Status is LayoutStatus.DisablesLineClamp or LayoutStatus.MissesEndTrim or LayoutStatus.MissesMarginTrim)
        {
            var marginTrims = result.Status is LayoutStatus.MissesMarginTrim
                ? algorithm._marginTrims.Repeat()
                : algorithm._marginTrims.Restart();
            if (result.Status is LayoutStatus.MissesMarginTrim)
            {
                algorithm = new BlockLayoutAlgorithm(box, space, geometry, input, algorithm._lineLimit, algorithm._lastLine);
            }
            else if (result.Status is LayoutStatus.DisablesLineClamp)
            {
                // As in Chrome, a line at the limit that already lost the space below its letters
                // gets it back.
                var hasEndTrim = algorithm._textTrims.HasEnd;
                algorithm = new BlockLayoutAlgorithm(box, space, geometry, input, null, algorithm._lastLine);
                if (!hasEndTrim)
                {
                    algorithm._textTrims.ClearEnd();
                }
            }
            else
            {
                algorithm = new BlockLayoutAlgorithm(box, space, geometry, input, algorithm._lineLimit, algorithm._textTrims.LastLine);
            }

            algorithm._marginTrims = marginTrims;
            result = algorithm.Layout();
        }

        return result;
    }

    private LayoutResult Layout()
    {
        _builder.LineOffset = _space.FlowOffset.Line;
        if (_space.AdjoiningObjects is not AdjoiningObjects.None)
        {
            // Boxes before this one rely on the assumed position. If it is wrong, they have to move
            // too.
            _abortsOnNewOffset = true;
            _builder.AddAdjoiningObjects(_space.AdjoiningObjects);
        }
        else if (_space.Fragmentainer is not null)
        {
            // The place on the page follows from the assumed position.
            _abortsOnNewOffset = true;
        }

        var contentStart = _builder.ContentEdges.BlockStart;
        var startMargins = _space.MarginStrut;
        startMargins.DiscardsMargins |= _isResuming && !_token!.IsCausedBySpanner;
        var position = new InflowPosition(LayoutUnit.Zero, startMargins, false, FindAnnotationSpace());

        // Content that hangs over from the page before is like a sibling before the first child.
        _canBreakBeforeNext = _token is { MonolithicOverflow.IsZero: false };

        // A border or padding separates the margins of the block from those of its content, so its
        // position is known now.
        if (!contentStart.IsZero || _space.IsNewFormattingContext || _isResuming)
        {
            if (!ResolveBlockOffset(ref position))
            {
                return _builder.Abort(LayoutStatus.BlockOffsetResolved);
            }

            var margins = position.MarginStrut;
            margins.DiscardsMargins = startMargins.DiscardsMargins && contentStart.IsZero;
            position = position.MoveTo(contentStart, margins);
        }

        if (_marginTrims.IsActive)
        {
            position = position.MoveTo(position.BlockOffset, _marginTrims.Start(position.MarginStrut));
        }

        if (_box.IsQuirkyContainer)
        {
            var margins = position.MarginStrut;
            margins.IsQuirkyContainerStart = true;
            position = position.MoveTo(position.BlockOffset, margins);
        }

        var status = _box.HasLines
            ? LayoutLines(ref position)
            : LayoutBlocks(ref position);
        if (status is not LayoutStatus.Success)
        {
            return _builder.Abort(status);
        }

        if (_space.IsNewFormattingContext && _lineClamp.HasUnnecessaryEllipsis)
        {
            return _builder.Abort(LayoutStatus.DisablesLineClamp);
        }

        if (_textTrims is { HasEnd: true, LastLine: not null } && _lineClamp.EndPosition is null)
        {
            return _builder.Abort(LayoutStatus.MissesEndTrim);
        }

        _intrinsicBlockSize = contentStart;
        return Finish(ref position);
    }

    private LayoutStatus LayoutLines(ref InflowPosition position)
    {
        var context = new LineLayoutContext(_token, _spannerPath);
        if (_builder.Breaks is { } breaks)
        {
            return LayoutLinesOnPage(context, breaks, ref position);
        }

        var content = _box.InlineContent;
        content.Prepare();
        var widths = GetLineWidths();
        var unchangedLines = _lineClamp.RemainingLines is null && !_textTrims.IsActive && !_marginTrims.IsActive
            ? UnchangedLines.Create(content, widths)
            : null;
        _lineStarts = _box.Tree.KeepsBoxes
            ? []
            : null;
        do
        {
            if (unchangedLines is not null && context.Start is { } start && CanAddLines(position) && unchangedLines.Find(start) is { } lines)
            {
                position = AddLines(lines, position);
                context.Next = lines.Next;
                continue;
            }

            var status = HandleInflow(null, null, context, ref position);
            if (status is not LayoutStatus.Success)
            {
                return status;
            }

            _lineStarts?.Add(new LineStart(context.Start, _builder.Children[^1].Fragment is LineFragment { IsIndependent: true }));
        }
        while (context.MoveToNextLine());

        return LayoutStatus.Success;
    }

    private LayoutStatus LayoutLinesOnPage(LineLayoutContext context, BreakBuilder breaks, ref InflowPosition position)
    {
        if (!context.IsFinished)
        {
            do
            {
                var status = IsBreakLine
                    ? BreakEarlier(null, ref position)
                    : HandleInflow(null, null, context, ref position);
                if (status is not LayoutStatus.Success || breaks.HasInflowBreakInside)
                {
                    return status;
                }
            }
            while (context.MoveToNextLine());
        }

        breaks.HasSeenAllChildren = true;
        return LayoutStatus.Success;
    }

    private LineWidths GetLineWidths()
    {
        return new LineWidths(_builder.Size.Inline, _edges.InlineStart, _childAvailableSize.Inline, _percentageSize.Inline);
    }

    // Whether the next line is directly below the last one, and nothing is beside it.
    private bool CanAddLines(InflowPosition position)
    {
        if (_builder.BlockOffset is not { } blockOffset || _builder.ListMarker is not null || position.MarginStrut != default)
        {
            return false;
        }

        var lineOffset = blockOffset + position.BlockOffset;
        return _builder.AdjoiningObjects is AdjoiningObjects.None
            && _builder.ExclusionSpace.GetFullClearance() <= lineOffset
            && _space.ClearanceOffset <= lineOffset;
    }

    // Adds lines from an earlier layout.
    private InflowPosition AddLines(LineGroup lines, InflowPosition position)
    {
        var builder = new LineFragmentBuilder(_box, _style, _space)
        {
            Size = new LogicalSize(_childAvailableSize.Inline, lines.BlockSize),
            DependsOnScrolling = lines.DependsOnScrolling,
        };
        _builder.AddLines(new LineGroupFragment(builder, lines), lines, position.BlockOffset);
        _builder.FirstBaseline ??= position.BlockOffset + lines.FirstBaseline;
        _builder.LastBaseline = position.BlockOffset + lines.LastBaseline;
        for (var i = 0; i < lines.Count; i++)
        {
            _lineStarts?.Add(lines.GetStart(i));
        }

        return new InflowPosition(position.BlockOffset + lines.BlockSize, default, false);
    }

    private LayoutStatus LayoutBlocks(ref InflowPosition position)
    {
        var breaks = _builder.Breaks;
        var placeholder = _box.Traits?.Placeholder;
        var children = new ChildIterator(_box, _token);
        while (children.MoveNext())
        {
            var node = children.Current;
            if (placeholder is not null && node == placeholder)
            {
                continue;
            }

            // If the block does not have lines, spaces between floating boxes do not have any
            // effect.
            if (node is not LayoutBox child || child.Kind is LayoutBoxKind.ListMarker)
            {
                AddBoxesInside(node, position);
                continue;
            }

            if (child.IsSpanner && _space.Fragmentainer is { AllowsSpanners: true } column)
            {
                BreakBeforeSpanner(child, column, ref children);
                break;
            }

            var status = LayoutChild(child, children.Token, ref position);
            if (status is not LayoutStatus.Success)
            {
                return status;
            }

            if (breaks is { HasInflowBreakInside: true })
            {
                break;
            }
        }

        if (placeholder is not null)
        {
            position = PlacePlaceholder(placeholder, position);
        }

        if (breaks is not null)
        {
            breaks.HasSeenAllChildren = !children.MoveNext();
        }

        return LayoutStatus.Success;
    }

    private LayoutStatus LayoutChild(LayoutBox child, BlockBreakToken? token, ref InflowPosition position)
    {
        if (child.IsAbsolute)
        {
            HandleAbsolute(position, child);
            return LayoutStatus.Success;
        }

        if (child.IsFloating)
        {
            HandleFloat(position, child, token);
            return LayoutStatus.Success;
        }

        if (_earlyBreak is not null && _earlyBreak.IsBefore(child))
        {
            return BreakEarlier(child, ref position);
        }

        return child.CreatesFormattingContext
            ? HandleNewFormattingContext(child, token, ref position)
            : HandleInflow(child, token, null, ref position);
    }

    // Finds floating and absolute boxes in an inline element that does not have any text.
    private void AddBoxesInside(LayoutNode node, InflowPosition position)
    {
        if (node is not LayoutInline inline)
        {
            return;
        }

        foreach (var child in inline.Children)
        {
            switch (child)
            {
                case LayoutBox { IsAbsolute: true } box:
                    HandleAbsolute(position, box);
                    break;
                case LayoutBox { IsFloating: true } box:
                    HandleFloat(position, box, null);
                    break;
                default:
                    AddBoxesInside(child, position);
                    break;
            }
        }
    }

    // Computes the height after the layout of the content.
    private LayoutResult Finish(ref InflowPosition position)
    {
        var inlineSize = _builder.InitialSize.Inline;
        var endMargins = position.MarginStrut;
        if (!_box.HasLines && _box.HasLineIfEmpty && _builder.Breaks is not { HasSeenAllChildren: false })
        {
            _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, _builder.ContentEdges.BlockStart + _box.FindLineHeight());
            if (_space.Fragmentainer is { HasKnownSize: false })
            {
                _builder.Breaks!.ReportUnbreakableSize(_intrinsicBlockSize);
            }

            var baseline = FindEmptyLineBaseline();
            _builder.FirstBaseline = baseline;
            _builder.LastBaseline = baseline;
        }

        if (position.AnnotationSpace < LayoutUnit.Zero)
        {
            // The annotations below the last line can be in the padding.
            var sharedSpace = LayoutUnit.Min(_builder.Padding.BlockEnd, -position.AnnotationSpace);
            position = position.MoveTo(position.BlockOffset - sharedSpace, position.MarginStrut);
        }

        if (!_marginTrims.Finish(ref endMargins))
        {
            return _builder.Abort(LayoutStatus.MissesMarginTrim);
        }

        if (_lineClamp.EndPosition is { } endPosition)
        {
            // Everything after the last line stays visible, unless the property "overflow" hides
            // it.
            _intrinsicBlockSize = endPosition.BlockOffset + _builder.ContentEdges.BlockEnd;
            endMargins = default;
        }
        else if (!_builder.ContentEdges.BlockEnd.IsZero || position.HadSelfCollapsingClearance || _space.IsNewFormattingContext)
        {
            // A formatting context contains its floating boxes. A limit for the number of lines
            // prevents this in Chrome.
            if (_space.IsNewFormattingContext && !_style.HasLineClamp)
            {
                _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, _builder.ExclusionSpace.GetFullClearance());
            }

            if (_builder.BlockOffset is null)
            {
                if (!ResolveBlockOffset(ref position))
                {
                    return _builder.Abort(LayoutStatus.BlockOffsetResolved);
                }
            }
            else
            {
                var marginSum = _box.IsQuirkyContainer
                    ? endMargins.QuirkyContainerSum
                    : endMargins.Sum;
                if (_space.Fragmentainer is not null)
                {
                    var limitedSum = BreakMargins.LimitEnd(_builder, position.BlockOffset, marginSum);
                    _builder.Breaks!.IsTruncated |= limitedSum != marginSum;
                    marginSum = limitedSum;
                }

                _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, position.BlockOffset + marginSum);
            }

            if (!BoxBreaks.HasEndEdge(_builder))
            {
                _builder.ClearEndEdge();
            }

            _intrinsicBlockSize += _builder.ContentEdges.BlockEnd;
            endMargins = default;
        }
        else
        {
            _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, position.BlockOffset);
            if (_space.TrimsEndMargins && _marginTrims.HasUnexpectedMargins(endMargins))
            {
                // It is not enough that the margins stay in this block, because they have already
                // moved empty children after the last one with content.
                return _builder.Abort(LayoutStatus.MissesMarginTrim);
            }
        }

        var contentSize = _intrinsicBlockSize;
        _intrinsicBlockSize = BoxSizes.AdjustIntrinsicBlockSize(
            _space,
            _box,
            _builder.ContentEdges,
            _intrinsicBlockSize,
            FindQuirkyBodyMarginSum(endMargins),
            _isResuming);

        // The height in the style is that of all fragments together.
        var totalSize = _isResuming && !_builder.IsPage
            ? _token!.ConsumedBlockSize + _intrinsicBlockSize
            : _intrinsicBlockSize;
        var totalBorderPadding = _builder.TotalBorderPadding;
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, totalBorderPadding, totalSize, inlineSize);
        _builder.Size = new LogicalSize(inlineSize, blockSize);
        _builder.AnnotationSpace = FindEndAnnotationSpace(position, blockSize);

        // An empty block with a height is not empty for its margins. Neither is one that waited for
        // this page, or that ends before an element with "column-span: all".
        var isEmptyWithHeight = _builder.BlockOffset is null
            && (!blockSize.IsZero || _token is not null || _builder.Breaks is { HasSpanner: true });
        if (isEmptyWithHeight && !ResolveBlockOffset(ref position))
        {
            return _builder.Abort(LayoutStatus.BlockOffsetResolved);
        }

        if (_builder.BlockOffset is not null)
        {
            // The margins at the end only leave the block if nothing but the content defines the
            // height.
            var isFixed = blockSize != totalSize
                || !BoxSizes.ComputeInitialBlockSize(_space, _box, totalBorderPadding, LayoutUnit.Indefinite, inlineSize).IsIndefinite;
            if (isFixed)
            {
                endMargins = default;
            }
            else if (isEmptyWithHeight)
            {
                // The margins before an empty editor count again after it, as in Chrome. With other
                // ones, the cached result is wrong.
                _builder.HasModifiedMarginStrut = true;
            }
        }

        // If the content continues on the next page, the marker can still find a line there.
        if (_builder.ListMarker is not null
            && _builder.Breaks is not { HasInflowBreakInside: true }
            && !AddMarkerWithoutLines(ref position))
        {
            return _builder.Abort(LayoutStatus.BlockOffsetResolved);
        }

        _builder.EndMarginStrut = endMargins;
        _builder.IntrinsicBlockSize = _intrinsicBlockSize;
        if (_builder.BlockOffset is not null)
        {
            _builder.ResetAdjoiningObjects();
        }
        else
        {
            _builder.IsSelfCollapsing = true;
            if (_space.ForcedBlockOffset is not null)
            {
                _builder.BlockOffset = _space.ForcedBlockOffset;
                _builder.IsPushedByFloats |= _space.IsPushedByFloats;
            }
        }

        if (BoxBreaks.IsInvolved(_space, _token))
        {
            var status = FinishPart();
            if (status is not BreakStatus.Continue)
            {
                return _builder.Abort(status);
            }

            _intrinsicBlockSize = _builder.IntrinsicBlockSize;
        }

        if (_space.TableCell is { } cell)
        {
            _builder.IsHidden = cell.IsHidden || (cell.HidesIfEmpty && _builder.Children.Count == 0);
            if (!_isResuming)
            {
                ContentAlignments.AlignTableCell(_builder, _intrinsicBlockSize);
            }
        }
        else if (!_isResuming && BoxBreaks.HasEndEdge(_builder))
        {
            ContentAlignments.Align(_builder, contentSize);
        }

        OutOfFlowLayout.Run(_builder);
        _builder.RemainingLines = _lineClamp.RemainingLines;
        _builder.UsesLastBaseline = _space.UsesInlineBlockBaseline;

        // The floating boxes of a formatting context do not matter outside.
        if (_space.IsNewFormattingContext)
        {
            _builder.ExclusionSpace = ExclusionSpace.Empty;
        }

        var result = _builder.Build();
        if (_lineStarts is not null)
        {
            var content = _box.InlineContent;
            content.FinishedLines = FinishedLines.Create(content, GetLineWidths(), [.. _lineStarts], result.Box);
        }

        return result;
    }

    private bool ResolveBlockOffset(ref InflowPosition position)
    {
        return ResolveBlockOffset(ref position, GetNextBorderEdge(position), _space.ForcedBlockOffset);
    }

    // Defines the position of the block in its formatting context. Returns false if the block has
    // to start over, because something relied on another position.
    private bool ResolveBlockOffset(ref InflowPosition position, LayoutUnit offset, LayoutUnit? forcedOffset)
    {
        _builder.IsPushedByFloats |= _space.IsPushedByFloats;
        if (_builder.BlockOffset is not null)
        {
            return true;
        }

        offset = forcedOffset ?? offset;
        if (ApplyClearance(_space, ref offset))
        {
            _builder.IsPushedByFloats = true;
        }

        _builder.BlockOffset = offset;
        if (_abortsOnNewOffset && offset != _space.ExpectedBlockOffset)
        {
            return false;
        }

        // The margins so far are before the block now. At the start of a page, they still collapse
        // with the next ones and disappear.
        var margins = _isResuming
            ? position.MarginStrut
            : default;
        position = position.MoveTo(LayoutUnit.Zero, margins);
        return true;
    }

    // The space above the first line for its annotations: the padding, and also the margins if
    // nothing separates them from the content.
    private LayoutUnit FindAnnotationSpace()
    {
        if (_isResuming)
        {
            return LayoutUnit.Zero;
        }

        var padding = _builder.Padding.BlockStart;
        if (!_space.SharesAnnotationSpace
            || _space.IsNewFormattingContext
            || _space.Fragmentainer is { IsBalanced: true }
            || !_builder.Border.BlockStart.IsZero)
        {
            return padding;
        }

        var margins = _space.MarginStrut;
        margins.Append(BoxEdges.ComputeOwnMargins(_space, _style).BlockStart, _style.HasQuirkyMargin(CssLogicalSide.BlockStart));
        return LayoutUnit.Max(padding, margins.Sum + padding + _space.AnnotationSpace);
    }

    // The space at the end of the block for the annotations of the next line after it.
    private LayoutUnit FindEndAnnotationSpace(InflowPosition position, LayoutUnit blockSize)
    {
        if (!_space.SharesAnnotationSpace
            || _space.IsNewFormattingContext
            || position.AnnotationSpace <= LayoutUnit.Zero
            || !_builder.Border.BlockEnd.IsZero)
        {
            return LayoutUnit.Zero;
        }

        // As in Chrome, the edges at the start count twice.
        var contentEnd = _builder.ContentEdges.BlockStart + position.BlockOffset;
        return (blockSize - contentEnd + position.AnnotationSpace).ClampNegativeToZero();
    }

    private static bool ApplyClearance(ConstraintSpace space, ref LayoutUnit offset)
    {
        if (!space.HasClearanceOffset || offset >= space.ClearanceOffset)
        {
            return false;
        }

        offset = space.ClearanceOffset;
        return true;
    }

    private LayoutUnit GetNextBorderEdge(InflowPosition position)
    {
        return FlowBlockOffset + position.BlockOffset + position.MarginStrut.Sum;
    }

    private void NotifyMarginStrutModified()
    {
        if (_builder.BlockOffset is null)
        {
            _builder.HasModifiedMarginStrut = true;
        }
    }

    // In old documents, the body fills the window together with its margins, which can collapse
    // with those of its content.
    private LayoutUnit? FindQuirkyBodyMarginSum(MarginStrut endMargins)
    {
        if (!_box.FillsWindow || !_style.LogicalHeight.IsAuto || _space.IsNewFormattingContext)
        {
            return null;
        }

        var endMargin = BoxEdges.ComputeOwnMargins(_space, _style).BlockEnd;
        if (_builder.BlockOffset is not { } offset)
        {
            return endMargins.Sum + endMargin;
        }

        endMargins.Append(endMargin, _style.HasQuirkyMargin(CssLogicalSide.BlockEnd));
        return offset - _space.FlowOffset.Block + endMargins.Sum;
    }

    private LayoutUnit FindEmptyLineBaseline()
    {
        var metrics = _box.Tree.Fonts.GetMetrics(_style).GetLineMetrics(_style.HasCentralBaseline);
        var offset = _style.Direction.HasFlippedLines
            ? metrics.Descent
            : metrics.Ascent;
        var leading = (_box.FindLineHeight() - metrics.Height) / 2;
        return LayoutUnit.FromPixels((_edges.BlockStart + offset + leading).ToInteger());
    }

    private void PropagateBaseline(LineFragment line, LayoutUnit blockOffset)
    {
        if (line.IsEmpty || _lineClamp.IsPastEnd)
        {
            return;
        }

        if (line.BlockInInline is { } result)
        {
            PropagateBaseline(result.Box, default, blockOffset);
            return;
        }

        var distance = _style.Direction.HasFlippedLines
            ? line.Metrics.Descent
            : line.Metrics.Ascent;
        var baseline = blockOffset + distance;
        _builder.FirstBaseline ??= baseline;
        _builder.LastBaseline = baseline;
    }

    private void PropagateBaseline(BoxFragment child, BoxStrut margins, LayoutUnit blockOffset)
    {
        // The baseline of an "inline-block" never comes from a table inside.
        if (_lineClamp.IsPastEnd || (child.Node is LayoutTable && _space.UsesInlineBlockBaseline))
        {
            return;
        }

        var isParallel = _space.Direction.WritingMode == child.Style.Text.WritingMode;
        if (isParallel && child.FirstBaseline is { } first)
        {
            _builder.FirstBaseline ??= blockOffset + first;
        }

        var last = !_space.UsesInlineBlockBaseline || child.UsesLastBaseline
            ? child.LastBaseline
            : child.FirstBaseline;
        if (_space.UsesInlineBlockBaseline && child.SynthesizesInlineBaseline)
        {
            last = child.GetSize(_space.Direction).Block + margins.BlockEnd;
        }

        if (isParallel && last is { } value)
        {
            _builder.LastBaseline = blockOffset + value;
        }
    }
}
