// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Layout.Blocks;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// Finds out whether an earlier result is also the result for another space.
internal static class CacheRules
{
    public static bool HasSameSize(LayoutBox box, LayoutResult result, ConstraintSpace space, ref BoxGeometry? geometry)
    {
        var oldSpace = result.Space;
        if (!space.HasSameContext(oldSpace))
        {
            return false;
        }

        if (space.HasSameInlineRules(oldSpace) && space.HasSameBlockRules(oldSpace))
        {
            // A width that depends on the content needs a measurement.
            var isMeasured = !space.IsInlineStretched
                || box.Style.LogicalWidth.HasContent
                || box.Style.LogicalMinWidth.HasContent
                || box.Style.LogicalMaxWidth.HasContent;
            if (isMeasured)
            {
                geometry ??= BoxSizes.ComputeInitialGeometry(space, box);
                if (geometry.Value.BorderBoxSize.Inline != result.Fragment.GetSize(space.Direction).Inline)
                {
                    return false;
                }
            }

            if (space.HasSameSizes(oldSpace) || !CanSizeChange(box, result, space, oldSpace))
            {
                return true;
            }
        }

        geometry ??= BoxSizes.ComputeInitialGeometry(space, box);
        return HasSameSize(box, result, space, geometry.Value);
    }

    // Whether the result can depend on the order of the measurements before it. The rules of Chromium overlook some dependencies, and Chrome
    // displays the results of this. A single layout has to do the same. But a page after a change must look like a new one, so a later layout
    // cannot use such a result again.
    public static bool DependsOnOrder(LayoutBox box, LayoutResult result)
    {
        if (result.HasStretchedDescendant || result.Fragment.DependsOnAvailableBlockSize)
        {
            return true;
        }

        // These percentages relate to the width of the container, also if the lines of the box are vertical.
        var space = result.Space;
        return (space.IsOrthogonalRoot || space.IsBlockStretched) && (HasPercentageMargin(box.Style) || HasPercentagePadding(box.Style));
    }

    // Whether the box can keep its layout and just move, although something before it changed.
    public static bool CanMove(
        LayoutBox box,
        LayoutResult result,
        ConstraintSpace space,
        ref LayoutUnit? blockOffset,
        ref LayoutUnit distance,
        ref MarginStrut endMargins)
    {
        var oldSpace = result.Space;
        var hasSameMargins = space.MarginStrut == oldSpace.MarginStrut;
        if ((oldSpace.HasFloats || space.HasFloats) && box.ContainsClearance)
        {
            // Chromium overlooks that something inside can move below other floating boxes now.
            return false;
        }

        if (result.IsPushedByFloats)
        {
            var oldDistance = oldSpace.ClearanceOffset - oldSpace.FlowOffset.Block;
            var newDistance = space.ClearanceOffset - space.FlowOffset.Block;
            if (!hasSameMargins || result.BlockOffset != oldSpace.ClearanceOffset || oldDistance > newDistance)
            {
                return false;
            }
        }

        if (result.HasModifiedMarginStrut && !hasSameMargins)
        {
            return false;
        }

        if (result.Fragment.MayHaveDescendantAboveStart && (oldSpace.HasFloats || space.HasFloats))
        {
            return false;
        }

        var oldFloatEnd = oldSpace.ExclusionSpace.GetClearance(FloatSides.Both);
        var newFloatEnd = space.ExclusionSpace.GetClearance(FloatSides.Both);
        if (result.IsSelfCollapsing)
        {
            if (result.IsPushedByFloats)
            {
                return false;
            }

            var oldOffset = oldSpace.ExpectedBlockOffset;
            var newOffset = space.ExpectedBlockOffset;
            if (result.Fragment.HasAdjoiningDescendants && (oldOffset < oldFloatEnd || newOffset < newFloatEnd))
            {
                return false;
            }

            // Margins inside of the box gave each floating box a height of its own, but the final position is the same for all.
            var isNewlyForced = space.ForcedBlockOffset is not null && oldSpace.ForcedBlockOffset is null;
            if (isNewlyForced && result.HasModifiedMarginStrut && result.Fragment.HasAdjoiningDescendants)
            {
                return false;
            }

            distance = newOffset - oldOffset;
            blockOffset = space.ForcedBlockOffset;
            if (!result.HasModifiedMarginStrut)
            {
                endMargins = space.MarginStrut;
            }

            return true;
        }

        var offset = blockOffset!.Value;
        if (!space.HasAncestorClearancePastFloats && oldSpace.ForcedBlockOffset != space.ForcedBlockOffset)
        {
            return false;
        }

        // Floating boxes beside the old position could have changed the layout.
        if (offset < oldFloatEnd)
        {
            return false;
        }

        if (result.IsPushedByFloats || space.HasAncestorClearancePastFloats)
        {
            distance = space.ClearanceOffset - oldSpace.ClearanceOffset;
            blockOffset = space.ClearanceOffset;
        }
        else if (space.ForcedBlockOffset is not null)
        {
            // An earlier layout found the position, so the place of the container does not matter. Chromium moves the box in this case.
            distance = LayoutUnit.Zero;
        }
        else if (hasSameMargins)
        {
            distance = space.FlowOffset.Block - oldSpace.FlowOffset.Block;
            blockOffset = offset + distance;
        }
        else
        {
            var newOffset = space.FlowOffset.Block + space.MarginStrut.Sum;
            distance = newOffset - offset;
            blockOffset = newOffset;
        }

        return blockOffset.Value >= newFloatEnd;
    }

    private static bool HasSameSize(LayoutBox box, LayoutResult result, ConstraintSpace space, BoxGeometry geometry)
    {
        var oldSpace = result.Space;
        var fragment = result.Box;
        var size = fragment.GetSize(space.Direction);
        if (geometry.BorderBoxSize.Inline != size.Inline || space.Direction.ToPhysical(geometry.Padding) != fragment.Padding)
        {
            return false;
        }

        if (box.Kind is LayoutBoxKind.Table)
        {
            return space.HasSameBlockRules(oldSpace) && !CanBlockSizeChange(box, result, space, oldSpace);
        }

        var blockSize = geometry.BorderBoxSize.Block;
        var isIndefinite = blockSize.IsIndefinite;
        if (isIndefinite)
        {
            var intrinsicSize = GetIntrinsicBlockSize(box, result, space, oldSpace);
            blockSize = BoxSizes.ComputeBlockSize(space, box, geometry.BorderPadding, intrinsicSize, geometry.BorderBoxSize.Inline);
            if (blockSize.IsIndefinite)
            {
                return false;
            }
        }

        if (blockSize != size.Block)
        {
            return false;
        }

        var isFlexOrGrid = box.Kind is LayoutBoxKind.Flex or LayoutBoxKind.Grid;
        if (result.IsInitialBlockSizeIndefinite != isIndefinite && (isFlexOrGrid || result.HasPercentageDescendant))
        {
            return false;
        }

        if (result.HasPercentageDescendant
            && isIndefinite
            && fragment.DependsOnPercentageBlockSize
            && space.PercentageSize.Block != oldSpace.PercentageSize.Block)
        {
            return false;
        }

        return space.TableCell is not { } cell
            || ContentAlignments.FindForTableCell(box.Style) is not ContentAlignment.Baseline
            || HasSameBaseline(cell.AlignmentBaseline, oldSpace.TableCell!.AlignmentBaseline, fragment);
    }

    // The height of the content, if the box would use it again. A flexbox or a "fieldset" can distribute a fixed height to its content,
    // and then its intrinsic size is not the right one for another space.
    private static LayoutUnit GetIntrinsicBlockSize(LayoutBox box, LayoutResult result, ConstraintSpace space, ConstraintSpace oldSpace)
    {
        var isFlexOrGrid = box.Kind is LayoutBoxKind.Flex or LayoutBoxKind.Grid;
        var hadFixedSize = oldSpace.IsFixedBlockSize || (oldSpace.IsBlockStretched && box.Style.LogicalHeight.HasAuto);
        var hasNewPercentages = result.Fragment.DependsOnPercentageBlockSize && space.PercentageSize.Block != oldSpace.PercentageSize.Block;
        return (hadFixedSize && (isFlexOrGrid || box is LayoutFieldset)) || (hasNewPercentages && isFlexOrGrid)
            ? LayoutUnit.Indefinite
            : result.IntrinsicBlockSize;
    }

    private static bool HasSameBaseline(LayoutUnit? baseline, LayoutUnit? oldBaseline, BoxFragment fragment)
    {
        if (baseline is null)
        {
            return oldBaseline is null;
        }

        return oldBaseline is null
            ? baseline == fragment.FirstLineBaseline
            : baseline == oldBaseline;
    }

    private static bool CanSizeChange(LayoutBox box, LayoutResult result, ConstraintSpace space, ConstraintSpace oldSpace)
    {
        var style = box.Style;
        if (space.IsFixedInlineSize)
        {
            if (space.AvailableSize.Inline != oldSpace.AvailableSize.Inline)
            {
                return true;
            }
        }
        else if (CanInlineLengthChange(style, style.LogicalWidth, true, space, oldSpace)
            || CanInlineLengthChange(style, style.LogicalMinWidth, false, space, oldSpace)
            || CanInlineLengthChange(style, style.LogicalMaxWidth, true, space, oldSpace))
        {
            return true;
        }

        return (HasPercentagePadding(style) && space.PercentageSize.Inline != oldSpace.PercentageSize.Inline)
            || CanBlockSizeChange(box, result, space, oldSpace);
    }

    private static bool CanInlineLengthChange(
        ComputedStyle style,
        StyleLength length,
        bool isAutoFlexible,
        ConstraintSpace space,
        ConstraintSpace oldSpace)
    {
        var hasNewPercentageSize = space.PercentageSize.Inline != oldSpace.PercentageSize.Inline;
        if ((length.HasAuto && isAutoFlexible) || length.HasFitContent || length.HasStretch)
        {
            if ((hasNewPercentageSize && HasPercentageMargin(style)) || space.AvailableSize.Inline != oldSpace.AvailableSize.Inline)
            {
                return true;
            }
        }

        return length.HasPercentage && hasNewPercentageSize;
    }

    private static bool HasPercentageMargin(ComputedStyle style)
    {
        return style.Edge.MarginTop.HasPercentage
            || style.Edge.MarginRight.HasPercentage
            || style.Edge.MarginBottom.HasPercentage
            || style.Edge.MarginLeft.HasPercentage;
    }

    private static bool HasPercentagePadding(ComputedStyle style)
    {
        return style.Edge.PaddingTop.HasPercentage
            || style.Edge.PaddingRight.HasPercentage
            || style.Edge.PaddingBottom.HasPercentage
            || style.Edge.PaddingLeft.HasPercentage;
    }

    private static bool CanBlockSizeChange(LayoutBox box, LayoutResult result, ConstraintSpace space, ConstraintSpace oldSpace)
    {
        if (box.FillsWindow)
        {
            return true;
        }

        var hasNewSize = space.AvailableSize.Block != oldSpace.AvailableSize.Block;
        if (space.IsFixedBlockSize)
        {
            return hasNewSize;
        }

        var style = box.Style;
        var dependsOnSize = IsStretched(style.LogicalHeight, space)
            || IsStretched(style.LogicalMinHeight, space)
            || IsStretched(style.LogicalMaxHeight, space);
        return (dependsOnSize && hasNewSize)
            || (result.Fragment.DependsOnPercentageBlockSize && space.PercentageSize.Block != oldSpace.PercentageSize.Block);
    }

    private static bool IsStretched(StyleLength length, ConstraintSpace space)
    {
        return length.HasStretch || (length.HasAuto && space.IsBlockStretched);
    }
}
