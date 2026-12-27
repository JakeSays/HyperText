// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Lists;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;

namespace Std.Html.Layout.Blocks;

internal sealed partial class BlockLayoutAlgorithm
{
    // Remembers where an absolute box would be. Its containing block lays it out later.
    private void HandleAbsolute(InflowPosition position, LayoutBox child)
    {
        var offset = new LogicalOffset(_borderPadding.InlineStart, position.BlockOffset);
        if (_builder.BlockOffset is not null)
        {
            offset.Block += position.MarginStrut.Sum;
        }

        StaticPosition staticPosition;
        if (child.Style.Box.OriginalDisplay.IsInline)
        {
            // The box would be at the start of a line. Floating boxes can move that.
            if (_builder.BlockOffset is null)
            {
                _builder.AddAdjoiningObjects(AdjoiningObjects.InlineAbsolute);
                _abortsOnNewOffset = true;
            }

            var origin = new FlowOffset(
                _space.FlowOffset.Line + _borderPadding.GetLineLeft(_isRightToLeft),
                (_builder.BlockOffset ?? _space.ExpectedBlockOffset) + offset.Block);
            offset.Inline += StaticPositions.GetLineOffset(_style, origin, _builder.ExclusionSpace, _childAvailableSize.Inline);
            staticPosition = new StaticPosition(offset);
        }
        else
        {
            var inlineEdge = StaticPositions.FindInlineEdge(child.Style, _style, _space.Direction);
            var blockEdge = StaticPositions.FindBlockEdge(child.Style, null, _space.Direction);
            offset.Inline += inlineEdge switch
            {
                StaticEdge.Start => LayoutUnit.Zero,
                StaticEdge.Center => _childAvailableSize.Inline / 2,
                StaticEdge.End => _childAvailableSize.Inline,
                _ => throw new InvalidOperationException("The edge is not defined."),
            };
            staticPosition = new StaticPosition(offset, inlineEdge, blockEdge);
        }

        _builder.OutOfFlowCandidates.Add(new OutOfFlowBox(child, staticPosition, _builder.Direction));
    }

    private void HandleFloat(InflowPosition position, LayoutBox child)
    {
        var origin = new FlowOffset(
            _space.FlowOffset.Line + _borderPadding.GetLineLeft(_isRightToLeft),
            _builder.BlockOffset is null
                ? _space.ExpectedBlockOffset
                : GetNextBorderEdge(position));
        if (_builder.BlockOffset is null)
        {
            var isLeft = child.Style.GetFloatSide(_isRightToLeft) is FloatSide.Left;
            _builder.AddAdjoiningObjects(isLeft
                ? AdjoiningObjects.LeftFloat
                : AdjoiningObjects.RightFloat);
            if (_space.ForcedBlockOffset is null)
            {
                _abortsOnNewOffset = true;
            }
        }

        var exclusionSpace = _builder.ExclusionSpace;
        var floating = FloatPlacement.Place(
            child,
            _box,
            _space.Direction,
            origin,
            _childAvailableSize,
            FindPercentageSize(child),
            ref exclusionSpace);
        _builder.ExclusionSpace = exclusionSpace;
        var blockOffset = _builder.BlockOffset ?? _space.ExpectedBlockOffset;
        var size = floating.Result.Fragment.GetSize(_space.Direction);
        var offset = new LogicalOffset(
            GetInlineOffset(floating.Offset.Line, _space.FlowOffset.Line, size.Inline),
            floating.Offset.Block - blockOffset);
        _builder.AddResult(floating.Result, offset);
    }

    // A child whose content is independent of everything outside. It has to fit beside the floating boxes.
    private bool HandleNewFormattingContext(LayoutBox child, ref InflowPosition position)
    {
        var childData = ComputeChildData(position, child, true);
        var originLine = _space.FlowOffset.Line + _borderPadding.GetLineLeft(_isRightToLeft);

        // If the child is the first one, its margin can collapse with that of this block. This is only possible if the child is
        // not below a floating box, however.
        var adjoiningOffset = childData.EstimatedOffset.Block + childData.MarginStrut.Sum;
        var separateOffset = childData.EstimatedOffset.Block + position.MarginStrut.Sum;
        var estimatedOffset = adjoiningOffset;
        var isAlreadyResolved = false;
        var hasDefinedOffset = false;
        var isMarginSeparated = false;
        var hasAdjoiningFloats = false;
        if (_builder.BlockOffset is null)
        {
            hasAdjoiningFloats = (_builder.AdjoiningObjects & AdjoiningObjects.Floats) is not AdjoiningObjects.None;
            if (_space.HasAncestorClearancePastFloats || HasClearancePastFloats(child))
            {
                estimatedOffset = GetNextBorderEdge(position);
                isMarginSeparated = true;
            }
            else if (_space.ForcedBlockOffset is { } forcedOffset)
            {
                // An earlier layout found the position.
                isAlreadyResolved = true;
                estimatedOffset = forcedOffset;
                isMarginSeparated = estimatedOffset != adjoiningOffset;
            }

            hasDefinedOffset = true;
            if (!isMarginSeparated && !child.Style.GetMarginBlockStart(_style).IsZeroPixels)
            {
                NotifyMarginStrutModified();
            }

            if (!ResolveBlockOffset(ref position, estimatedOffset, _space.ForcedBlockOffset))
            {
                return false;
            }

            estimatedOffset = _builder.BlockOffset!.Value;
        }

        // If the child does not fit beside the floating boxes, its margin does not collapse. The first attempt stops then.
        var stopsIfCleared = !childData.Margins.BlockStart.IsZero && !isMarginSeparated && hasDefinedOffset;
        var placed = PlaceNewFormattingContext(child, childData, new FlowOffset(originLine, estimatedOffset), stopsIfCleared);
        if (placed is null)
        {
            if (hasDefinedOffset)
            {
                var oldOffset = _builder.BlockOffset;
                _builder.BlockOffset = null;
                ResolveBlockOffset(ref position, separateOffset, null);
                if ((isAlreadyResolved || hasAdjoiningFloats) && oldOffset != _builder.BlockOffset)
                {
                    return false;
                }
            }

            placed = PlaceNewFormattingContext(child, childData, new FlowOffset(originLine, separateOffset), false);
        }

        var result = placed!.Value.Result;
        var size = result.Fragment.GetSize(_space.Direction);
        var offset = new LogicalOffset(
            GetInlineOffset(placed.Value.Offset.Line, _builder.LineOffset, size.Inline),
            placed.Value.Offset.Block - _builder.BlockOffset!.Value);
        if (!PlaceMarkerBeside(result, ref offset, ref position))
        {
            return false;
        }

        PropagateBaseline(result.Box, placed.Value.Margins, offset.Block);
        _builder.AddResult(result, offset);
        position = ComputePosition(position, child, childData, placed.Value.Offset.Block, offset, result, false);
        return true;
    }

    // Tries the areas beside and below the floating boxes, one after the other.
    private PlacedChild? PlaceNewFormattingContext(LayoutBox child, InflowChildData childData, FlowOffset origin, bool stopsIfCleared)
    {
        var childStyle = child.Style;
        origin = origin.MoveBelow(_builder.ExclusionSpace.GetClearance(childStyle.GetClearSides(_isRightToLeft)));
        var margins = childData.Margins;
        var leftMargin = margins.GetLineLeft(_isRightToLeft);
        var rightMargin = margins.GetLineRight(_isRightToLeft);
        var lineEnd = origin.Line + _childAvailableSize.Inline;
        foreach (var opportunity in _builder.ExclusionSpace.FindOpportunities(origin, _childAvailableSize.Inline, _isRightToLeft))
        {
            if (stopsIfCleared && origin.Block < opportunity.BlockStart)
            {
                return null;
            }

            // The margins can overlap floating boxes. Negative margins only count if there are none.
            var hasFloatsLeft = opportunity.LineStart != origin.Line;
            var hasFloatsRight = opportunity.LineEnd != lineEnd;
            var isFree = !hasFloatsLeft && !hasFloatsRight;
            var left = isFree
                ? opportunity.LineStart + leftMargin
                : LayoutUnit.Max(opportunity.LineStart, origin.Line + leftMargin.ClampNegativeToZero());
            var right = isFree
                ? opportunity.LineEnd - rightMargin
                : LayoutUnit.Min(opportunity.LineEnd, lineEnd - rightMargin.ClampNegativeToZero());
            var opportunitySize = (right - left).ClampNegativeToZero();
            var availableSize = (opportunitySize + margins.InlineSum).ClampNegativeToZero();
            var space = CreateChildSpace(child, childData, new LogicalSize(availableSize, _childAvailableSize.Block), true);
            var result = child.Layout(space);
            var size = result.Fragment.GetSize(_space.Direction);
            if (size.Block > opportunity.BlockSize)
            {
                continue;
            }

            var resolvedMargins = margins;
            var alignmentOffset = LayoutUnit.Zero;
            var isStartAuto = childStyle.GetMarginInlineStart(_style).IsAuto;
            var isEndAuto = childStyle.GetMarginInlineEnd(_style).IsAuto;
            if (isStartAuto || isEndAuto)
            {
                resolvedMargins = BoxEdges.ResolveAutoMargins(margins, childStyle, _style, availableSize, size.Inline);
            }
            else
            {
                alignmentOffset = GetAlignmentOffset(child, opportunity.InlineSize, margins, size.Inline);
            }

            var line = _isRightToLeft
                ? right - alignmentOffset - (resolvedMargins.GetLineRight(true) - rightMargin) - size.Inline
                : left + (resolvedMargins.GetLineLeft(false) - leftMargin) + alignmentOffset;
            if ((hasFloatsLeft && line < opportunity.LineStart)
                || (hasFloatsRight && line + size.Inline > opportunity.LineEnd)
                || (!isFree && size.Inline > opportunity.InlineSize))
            {
                continue;
            }

            if (isStartAuto || isEndAuto)
            {
                var offset = GetInlineOffset(line, _builder.LineOffset, size.Inline) - _borderPadding.InlineStart;
                resolvedMargins = margins;
                if (isStartAuto)
                {
                    resolvedMargins.InlineStart = offset;
                }

                if (isEndAuto)
                {
                    resolvedMargins.InlineEnd = _childAvailableSize.Inline - offset - size.Inline;
                }
            }

            return new PlacedChild(result, new FlowOffset(line, opportunity.BlockStart), resolvedMargins);
        }

        throw new InvalidOperationException("The last area always has the full width.");
    }

    // A block in the same formatting context, or a line. The child is null for a line.
    private bool HandleInflow(LayoutBox? child, LineLayoutContext? lineContext, ref InflowPosition position)
    {
        // If the child moves below floating boxes that depend on the position of this block, the position is final now.
        var hasClearancePastFloats = _builder.BlockOffset is null && child is not null && HasClearancePastFloats(child);
        LayoutUnit? forcedOffset = null;
        if (hasClearancePastFloats)
        {
            if (!ResolveBlockOffset(ref position))
            {
                return false;
            }

            forcedOffset = _builder.ExclusionSpace.GetClearance(child!.Style.GetClearSides(_isRightToLeft));
        }

        var childData = ComputeChildData(position, child, false);
        childData.IsPushedByFloats = hasClearancePastFloats;
        var space = CreateChildSpace(child, childData, _childAvailableSize, false, forcedOffset, hasClearancePastFloats);
        var result = LayoutInflow(child, space, lineContext);
        return FinishInflow(child, lineContext, space, hasClearancePastFloats, result, childData, ref position);
    }

    private LayoutResult LayoutInflow(LayoutBox? child, ConstraintSpace space, LineLayoutContext? lineContext)
    {
        return child is null
            ? _box.InlineContent.LayoutLine(space, lineContext!)
            : child.Layout(space);
    }

    private bool FinishInflow(
        LayoutBox? child,
        LineLayoutContext? lineContext,
        ConstraintSpace space,
        bool hasClearancePastFloats,
        LayoutResult result,
        InflowChildData childData,
        ref InflowPosition position)
    {
        var childOffset = result.BlockOffset;
        var isSelfCollapsing = result.IsSelfCollapsing;
        var hasNormalClearance = result.IsPushedByFloats && !isSelfCollapsing;

        // The child found its position, which is also that of this block if nothing separates them.
        if (result.Status is LayoutStatus.BlockOffsetResolved && _builder.BlockOffset is null)
        {
            _abortsOnNewOffset = true;
            var offset = childOffset!.Value;
            if (hasNormalClearance)
            {
                // If the child has the property "clear" itself, this block does not move with the child.
                if (_space.ClearanceOffset == space.ClearanceOffset)
                {
                    _builder.IsPushedByFloats = true;
                }
                else
                {
                    offset = GetNextBorderEdge(position);
                }
            }

            if (!ResolveBlockOffset(ref position, offset, null))
            {
                return false;
            }
        }

        var hasSelfCollapsingClearance = isSelfCollapsing && hasClearancePastFloats;
        if (childOffset is null && space.HasClearanceOffset && child?.Style.Box.Clear is not null and not CssValueKeyword.None)
        {
            hasSelfCollapsingClearance |= FlowBlockOffset + result.EndMarginStrut.Sum < space.ClearanceOffset;
        }

        if (hasSelfCollapsingClearance || hasNormalClearance)
        {
            if (!ResolveBlockOffset(ref position))
            {
                return false;
            }
        }
        else if (result.HasModifiedMarginStrut)
        {
            NotifyMarginStrutModified();
        }

        var needsSecondLayout = false;
        if (childOffset is null)
        {
            // An empty child only finds its position through this block.
            if (_builder.BlockOffset is not null && result.Status is LayoutStatus.Success)
            {
                var offset = childData.EstimatedOffset.Block + result.EndMarginStrut.Sum;
                ApplyClearance(space, ref offset);
                childOffset = offset;
                needsSecondLayout = offset != space.ExpectedBlockOffset && result.Fragment.HasAdjoiningDescendants;
            }
        }
        else if (!hasSelfCollapsingClearance
            && !hasNormalClearance
            && !isSelfCollapsing
            && !ResolveBlockOffset(ref position, childOffset.Value, _space.ForcedBlockOffset))
        {
            return false;
        }

        if (hasSelfCollapsingClearance)
        {
            // The margins before the child do not collapse with its own ones.
            var margins = default(MarginStrut);
            margins.Append(childData.Margins.BlockStart, child!.Style.HasQuirkyMargin(CssLogicalSide.BlockStart));
            if (childData.MarginStrut != margins)
            {
                childData.MarginStrut = margins;
                needsSecondLayout = true;
            }
        }

        // The position is known now, so the layout of the child can be repeated with it. The second repetition is for a child
        // that finds out about a floating box only then.
        const int MaximumRepetitions = 2;
        for (var i = 0; i < MaximumRepetitions; i++)
        {
            if (childOffset is null || (result.Status is LayoutStatus.Success && !(i == 0 && needsSecondLayout)))
            {
                break;
            }

            childData.IsPushedByFloats = result.IsPushedByFloats;
            var newSpace = CreateChildSpace(child, childData, _childAvailableSize, false, childOffset);
            result = LayoutInflow(child, newSpace, lineContext);
            if (result.Status is LayoutStatus.BlockOffsetResolved)
            {
                childOffset = result.BlockOffset;
            }
        }

        _builder.ExclusionSpace = result.ExclusionSpace;
        _builder.AdjoiningObjects = result.AdjoiningObjects;
        if (_builder.BlockOffset is null)
        {
            _abortsOnNewOffset |= result.AdjoiningObjects is not AdjoiningObjects.None;
            _builder.IsPushedByFloats |= result.IsPushedByFloats;
        }

        childOffset = result.LineBlockOffset ?? childOffset;
        var logicalOffset = GetLogicalOffset(result, childOffset);
        if (child is LayoutBlock { Traits.ThumbPosition: { } thumbPosition })
        {
            var freeSpace = _childAvailableSize.Inline - result.Fragment.GetSize(_space.Direction).Inline;
            logicalOffset.Inline += LayoutUnit.FromPixels(thumbPosition * freeSpace.ToDouble());
        }

        if (!PlaceMarkerBeside(result, ref logicalOffset, ref position))
        {
            return false;
        }

        if (result.Fragment is LineFragment line)
        {
            PropagateBaseline(line, logicalOffset.Block);
        }
        else
        {
            PropagateBaseline(result.Box, childData.Margins, logicalOffset.Block);
        }

        _builder.AddResult(result, logicalOffset);
        position = ComputePosition(position, child, childData, childOffset, logicalOffset, result, hasSelfCollapsingClearance);
        return true;
    }

    private InflowPosition ComputePosition(
        InflowPosition position,
        LayoutBox? child,
        InflowChildData childData,
        LayoutUnit? childOffset,
        LogicalOffset logicalOffset,
        LayoutResult result,
        bool hasSelfCollapsingClearance)
    {
        LayoutUnit blockOffset;
        if (result.IsSelfCollapsing)
        {
            // An empty child does not need any room, but the property "clear" can move the following ones.
            blockOffset = position.BlockOffset;
            if (hasSelfCollapsingClearance)
            {
                var clearance = childOffset!.Value - result.EndMarginStrut.Sum - GetNextBorderEdge(position);
                blockOffset += position.MarginStrut.Sum + clearance;
            }
        }
        else
        {
            var size = result.Fragment.GetSize(_space.Direction).Block;
            blockOffset = logicalOffset.Block + size + (result.ClearanceAfterLine ?? LayoutUnit.Zero).ClampNegativeToZero();
        }

        var margins = result.EndMarginStrut;
        if (child is not null)
        {
            var isQuirky = child.Style.HasQuirkyMargin(CssLogicalSide.BlockEnd)
                || (result.IsSelfCollapsing && child.Style.HasQuirkyMargin(CssLogicalSide.BlockStart));
            margins.Append(childData.Margins.BlockEnd, isQuirky);
            if (!child.Style.GetMarginBlockEnd(child.Style).IsZeroPixels)
            {
                NotifyMarginStrutModified();
            }
        }

        var hadClearance = hasSelfCollapsingClearance || (position.HadSelfCollapsingClearance && result.IsSelfCollapsing);
        return new InflowPosition(blockOffset, margins, hadClearance);
    }

    private bool HasClearancePastFloats(LayoutBox child)
    {
        var sides = child.Style.GetClearSides(_isRightToLeft);
        return (sides.HasFlag(FloatSides.Left) && _builder.AdjoiningObjects.HasFlag(AdjoiningObjects.LeftFloat))
            || (sides.HasFlag(FloatSides.Right) && _builder.AdjoiningObjects.HasFlag(AdjoiningObjects.RightFloat));
    }

    private LogicalOffset GetLogicalOffset(LayoutResult result, LayoutUnit? childOffset)
    {
        var size = result.Fragment.GetSize(_space.Direction).Inline;
        var inlineOffset = GetInlineOffset(result.LineOffset, _builder.LineOffset, size);
        return childOffset is { } offset && _builder.BlockOffset is { } ownOffset
            ? new LogicalOffset(inlineOffset, offset - ownOffset)
            : new LogicalOffset(inlineOffset, LayoutUnit.Zero);
    }

    private LayoutUnit GetInlineOffset(LayoutUnit childLine, LayoutUnit parentLine, LayoutUnit childSize)
    {
        var offset = childLine - parentLine;
        return _isRightToLeft
            ? _builder.Size.Inline - offset - childSize
            : offset;
    }

    // Puts the marker of a list item beside its first line.
    private bool PlaceMarkerBeside(LayoutResult result, ref LogicalOffset offset, ref InflowPosition position)
    {
        if (_builder.ListMarker is not { } marker || ListMarkers.FindBaseline(result.Fragment, _space.Direction) is not { } baseline)
        {
            return true;
        }

        _builder.ListMarker = null;
        var markerResult = ListMarkers.Layout(marker, _box, _space);
        if (!ResolveBlockOffset(ref position))
        {
            return false;
        }

        ListMarkers.Add(marker, markerResult, _borderPadding, _childAvailableSize, baseline, ref offset, _builder);
        return true;
    }

    private bool AddMarkerWithoutLines(ref InflowPosition position)
    {
        var marker = _builder.ListMarker!;
        _builder.ListMarker = null;
        var result = ListMarkers.Layout(marker, _box, _space);
        if (!ResolveBlockOffset(ref position))
        {
            return false;
        }

        var size = result.Fragment.GetSize(_space.Direction);
        _builder.AddResult(result, new LogicalOffset(ListMarkers.GetInlineOffset(marker, size.Inline), LayoutUnit.Zero));
        _intrinsicBlockSize = LayoutUnit.Max(_intrinsicBlockSize, size.Block);
        _builder.Size = new LogicalSize(_builder.Size.Inline, LayoutUnit.Max(_builder.Size.Block, size.Block));
        return true;
    }

    private readonly struct PlacedChild
    {
        public LayoutResult Result { get; }

        public FlowOffset Offset { get; }

        public BoxStrut Margins { get; }

        public PlacedChild(LayoutResult result, FlowOffset offset, BoxStrut margins)
        {
            Result = result;
            Offset = offset;
            Margins = margins;
        }
    }
}
