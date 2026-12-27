// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using Std.Html.Css.Properties;
using Std.Html.Layout.Absolute;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Blocks;

// Lays out a block with other blocks or lines, from the top to the bottom.
//
// The position of a block in its formatting context is not known at first, because its margin can collapse with those of its
// first child, and so on. Floating boxes need the position, however. The layout therefore assumes one. When the position
// turns out to be different, the layout stops and starts again with the right one.
internal sealed partial class BlockLayoutAlgorithm
{
    private readonly LayoutBlock _box;
    private readonly ComputedStyle _style;
    private readonly ConstraintSpace _space;
    private readonly BoxFragmentBuilder _builder;
    private readonly BoxStrut _borderPadding;
    private readonly LogicalSize _childAvailableSize;
    private readonly LogicalSize _percentageSize;
    private readonly LogicalSize _replacedPercentageSize;
    private readonly bool _isRightToLeft;
    private LayoutUnit _intrinsicBlockSize;

    // Where the lines start, if a later layout can use them again
    private List<LineStart>? _lineStarts;

    // Whether something already relied on the assumed position of the block.
    private bool _abortsOnNewOffset;

    // The position of the block in its formatting context, or that of its container as long as the own one is not known.
    private LayoutUnit FlowBlockOffset => _builder.BlockOffset ?? _space.FlowOffset.Block;

    public BlockLayoutAlgorithm(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry)
    {
        _box = box;
        _style = box.Style;
        _space = space;
        _builder = new BoxFragmentBuilder(box, space, geometry) { ExclusionSpace = space.ExclusionSpace };
        _borderPadding = geometry.BorderPadding;
        _childAvailableSize = BoxSizes.ComputeChildAvailableSize(space, box, geometry.BorderBoxSize, _borderPadding);
        _percentageSize = BoxSizes.ComputeChildPercentageSize(space, box, _childAvailableSize);
        _replacedPercentageSize = BoxSizes.ComputeReplacedChildPercentageSize(space, box, _childAvailableSize, _borderPadding);
        _isRightToLeft = space.Direction.IsRightToLeft;
        if (box.IsListItem && !space.IsAnonymous)
        {
            _builder.ListMarker = box.Marker;
        }
    }

    public static LayoutResult Layout(LayoutBlock box, ConstraintSpace space, BoxGeometry geometry)
    {
        return new BlockLayoutAlgorithm(box, space, geometry).Layout();
    }

    private LayoutResult Layout()
    {
        _builder.LineOffset = _space.FlowOffset.Line;
        if (_space.AdjoiningObjects is not AdjoiningObjects.None)
        {
            // Boxes before this one rely on the assumed position. If it is wrong, they have to move too.
            _abortsOnNewOffset = true;
            _builder.AddAdjoiningObjects(_space.AdjoiningObjects);
        }

        var contentStart = _borderPadding.BlockStart;
        var position = new InflowPosition(LayoutUnit.Zero, _space.MarginStrut, false);

        // A border or padding separates the margins of the block from those of its content, so its position is known now.
        if (!contentStart.IsZero || _space.IsNewFormattingContext)
        {
            if (!ResolveBlockOffset(ref position))
            {
                return _builder.Abort(LayoutStatus.BlockOffsetResolved);
            }

            position = new InflowPosition(contentStart, position.MarginStrut, false);
        }

        if (_box.IsQuirkyContainer)
        {
            var margins = position.MarginStrut;
            margins.IsQuirkyContainerStart = true;
            position = new InflowPosition(position.BlockOffset, margins, false);
        }

        var isComplete = _box.HasLines
            ? LayoutLines(ref position)
            : LayoutBlocks(ref position);
        if (!isComplete)
        {
            return _builder.Abort(LayoutStatus.BlockOffsetResolved);
        }

        _intrinsicBlockSize = contentStart;
        return Finish(ref position);
    }

    private bool LayoutLines(ref InflowPosition position)
    {
        var content = _box.InlineContent;
        content.Prepare();
        var context = new LineLayoutContext();
        var widths = GetLineWidths();
        var unchangedLines = UnchangedLines.Create(content, widths);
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

            if (!HandleInflow(null, context, ref position))
            {
                return false;
            }

            _lineStarts?.Add(new LineStart(context.Start, _builder.Children[^1].Fragment is LineFragment { IsIndependent: true }));
        }
        while (context.MoveToNextLine());

        return true;
    }

    private LineWidths GetLineWidths()
    {
        return new LineWidths(_builder.Size.Inline, _borderPadding.InlineStart, _childAvailableSize.Inline, _percentageSize.Inline);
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
            && _builder.ExclusionSpace.GetClearance(FloatSides.Both) <= lineOffset
            && _space.ClearanceOffset <= lineOffset;
    }

    // Adds lines from an earlier layout.
    private InflowPosition AddLines(LineGroup lines, InflowPosition position)
    {
        var builder = new LineFragmentBuilder(_box, _style, _space) { Size = new LogicalSize(_childAvailableSize.Inline, lines.BlockSize) };
        _builder.AddChild(new LineGroupFragment(builder, lines), new LogicalOffset(LayoutUnit.Zero, position.BlockOffset));
        _builder.FirstBaseline ??= position.BlockOffset + lines.FirstBaseline;
        _builder.LastBaseline = position.BlockOffset + lines.LastBaseline;
        for (var i = 0; i < lines.Count; i++)
        {
            _lineStarts?.Add(lines.GetStart(i));
        }

        return new InflowPosition(position.BlockOffset + lines.BlockSize, default, false);
    }

    // Returns false if the block has to start over with another position.
    private bool LayoutBlocks(ref InflowPosition position)
    {
        var placeholder = _box.Traits?.Placeholder;
        foreach (var node in _box.Children)
        {
            if (placeholder is not null && node == placeholder)
            {
                continue;
            }

            // Without lines, spaces between floating boxes do not have any effect.
            if (node is not LayoutBox child || child.Kind is LayoutBoxKind.ListMarker)
            {
                AddBoxesInside(node, position);
                continue;
            }

            if (!LayoutChild(child, ref position))
            {
                return false;
            }
        }

        if (placeholder is not null)
        {
            position = PlacePlaceholder(placeholder, position);
        }

        return true;
    }

    private bool LayoutChild(LayoutBox child, ref InflowPosition position)
    {
        if (child.IsAbsolute)
        {
            HandleAbsolute(position, child);
            return true;
        }

        if (child.IsFloating)
        {
            HandleFloat(position, child);
            return true;
        }

        return child.CreatesFormattingContext
            ? HandleNewFormattingContext(child, ref position)
            : HandleInflow(child, null, ref position);
    }

    // Finds floating and absolute boxes in an inline element without any text.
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
                    HandleFloat(position, box);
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
        if (!_box.HasLines && _box.HasLineIfEmpty)
        {
            _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, _borderPadding.BlockStart + _box.FindLineHeight());
            var baseline = FindEmptyLineBaseline();
            _builder.FirstBaseline = baseline;
            _builder.LastBaseline = baseline;
        }

        if (!_borderPadding.BlockEnd.IsZero || position.HadSelfCollapsingClearance || _space.IsNewFormattingContext)
        {
            // A formatting context contains its floating boxes.
            if (_space.IsNewFormattingContext)
            {
                _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, _builder.ExclusionSpace.GetClearance(FloatSides.Both));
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
                _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, position.BlockOffset + marginSum);
            }

            _intrinsicBlockSize += _borderPadding.BlockEnd;
            endMargins = default;
        }
        else
        {
            _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, position.BlockOffset);
        }

        var contentSize = _intrinsicBlockSize;
        _intrinsicBlockSize = BoxSizes.AdjustIntrinsicBlockSize(
            _space,
            _box,
            _borderPadding,
            _intrinsicBlockSize,
            FindQuirkyBodyMarginSum(endMargins));
        var blockSize = BoxSizes.ComputeBlockSize(_space, _box, _borderPadding, _intrinsicBlockSize, inlineSize);
        _builder.Size = new LogicalSize(inlineSize, blockSize);

        // An empty block with a height is not empty for its margins.
        var isEmptyWithHeight = _builder.BlockOffset is null && !blockSize.IsZero;
        if (isEmptyWithHeight && !ResolveBlockOffset(ref position))
        {
            return _builder.Abort(LayoutStatus.BlockOffsetResolved);
        }

        if (_builder.BlockOffset is not null)
        {
            // The margins at the end only leave the block if nothing but the content defines the height.
            var isFixed = blockSize != _intrinsicBlockSize
                || !BoxSizes.ComputeInitialBlockSize(_space, _box, _borderPadding, LayoutUnit.Indefinite, inlineSize).IsIndefinite;
            if (isFixed)
            {
                endMargins = default;
            }
            else if (isEmptyWithHeight)
            {
                // The margins before an empty editor count again after it, as in Chrome. With other ones, the cached result is wrong.
                _builder.HasModifiedMarginStrut = true;
            }
        }

        if (_builder.ListMarker is not null && !AddMarkerWithoutLines(ref position))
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

        if (_space.IsTableCell)
        {
            ContentAlignments.AlignTableCell(_builder, _intrinsicBlockSize);
        }
        else
        {
            ContentAlignments.Align(_builder, contentSize);
        }

        OutOfFlowLayout.Run(_builder);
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

    // Defines the position of the block in its formatting context. Returns false if the block has to start over, because
    // something relied on another position.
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

        // The margins so far are before the block now.
        position = new InflowPosition(LayoutUnit.Zero, default, position.HadSelfCollapsingClearance);
        return true;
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

    // In old documents, the body fills the window together with its margins, which can collapse with those of its content.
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
        return LayoutUnit.FromPixels((_borderPadding.BlockStart + offset + leading).ToInteger());
    }

    private void PropagateBaseline(LineFragment line, LayoutUnit blockOffset)
    {
        if (line.IsEmpty)
        {
            return;
        }

        if (line.BlockInInline is { } result)
        {
            PropagateBaseline(result.Box, default, blockOffset);
            return;
        }

        var baseline = blockOffset + (_style.Direction.HasFlippedLines
            ? line.Metrics.Descent
            : line.Metrics.Ascent);
        _builder.FirstBaseline ??= baseline;
        _builder.LastBaseline = baseline;
    }

    private void PropagateBaseline(BoxFragment child, BoxStrut margins, LayoutUnit blockOffset)
    {
        // The baseline of an "inline-block" never comes from a table inside.
        if (child.Node is LayoutTable && _space.UsesInlineBlockBaseline)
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
