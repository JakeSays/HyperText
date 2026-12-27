// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Floats;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;

namespace Std.Html.Layout.Blocks;

internal sealed partial class BlockLayoutAlgorithm
{
    // Measures the smallest and the largest useful width of the content.
    public MinMaxSizesResult ComputeMinMaxSizes(LayoutUnit floatLeftSize, LayoutUnit floatRightSize)
    {
        if (BoxSizes.FindContentIndependentSizes(_box, _borderPadding) is { } independentSizes)
        {
            return independentSizes;
        }

        var measurement = new WidthMeasurement(floatLeftSize, floatRightSize);
        if (_box.HasLines)
        {
            MeasureLines(ref measurement);
        }
        else
        {
            foreach (var child in _box.Children)
            {
                MeasureChild(child, ref measurement);
            }
        }

        var sizes = measurement.Sizes;
        sizes.Add(_borderPadding.InlineSum);
        return new MinMaxSizesResult(sizes, measurement.DependsOnBlockConstraints);
    }

    private static bool HasStretch(ComputedStyle style, bool isHorizontal)
    {
        return isHorizontal
            ? style.Box.Height.HasStretch || style.Box.MinHeight.HasStretch || style.Box.MaxHeight.HasStretch
            : style.Box.Width.HasStretch || style.Box.MinWidth.HasStretch || style.Box.MaxWidth.HasStretch;
    }

    private void MeasureLines(ref WidthMeasurement measurement)
    {
        var builder = new ConstraintSpaceBuilder(_style, _style, _box.Tree, false, true)
        {
            AvailableBlockSize = _childAvailableSize.Block,
            PercentageBlockSize = _percentageSize.Block,
        };
        builder.ReplacedChildPercentageBlockSize = _replacedPercentageSize.Block;
        var result = _box.InlineContent.ComputeMinMaxSizes(builder.Build(), measurement.LeftSize, measurement.RightSize);
        measurement.Add(result, result.Sizes.Maximum, LayoutUnit.Zero);
    }

    private void MeasureChild(LayoutNode node, ref WidthMeasurement measurement)
    {
        if (node is LayoutInline inline)
        {
            foreach (var item in inline.Children)
            {
                MeasureChild(item, ref measurement);
            }

            return;
        }

        if (node is not LayoutBox child || child.IsAbsolute || child.Kind is LayoutBoxKind.ListMarker)
        {
            return;
        }

        var style = child.Style;
        var isNewContext = child.IsFloating || child.CreatesFormattingContext;
        if (isNewContext)
        {
            measurement.Clear(style.GetClearSides(_isRightToLeft));
        }

        var builder = new ConstraintSpaceBuilder(_style, style, _box.Tree, isNewContext, true)
        {
            AvailableBlockSize = _childAvailableSize.Block,
            PercentageBlockSize = FindPercentageSize(child).Block,
        };
        if (child.IsAnonymousBlock)
        {
            builder.ReplacedChildPercentageBlockSize = _replacedPercentageSize.Block;
        }

        var space = builder.Build();
        var result = child.IsAnonymousBlock
            ? BoxSizes.ComputeContribution(_style, child, space, measurement.LeftSize, measurement.RightSize)
            : BoxSizes.ComputeContribution(_style, child, space);
        var margins = BoxEdges.ComputeMargins(space, style, _space.Direction);
        if (child.IsFloating)
        {
            var isLeft = style.GetFloatSide(_isRightToLeft) is FloatSide.Left;
            measurement.AddFloat(result, margins.InlineSum, isLeft);
            return;
        }

        var maximum = result.Sizes.Maximum;
        if (isNewContext)
        {
            // The box is beside the floating boxes, and its margins can overlap them.
            maximum += GetInset(measurement.LeftSize, margins.GetLineLeft(_isRightToLeft))
                + GetInset(measurement.RightSize, margins.GetLineRight(_isRightToLeft));
        }
        else
        {
            maximum += margins.InlineSum;
        }

        measurement.Add(result, maximum, margins.InlineSum);
    }

    private static LayoutUnit GetInset(LayoutUnit floatSize, LayoutUnit margin)
    {
        return margin > LayoutUnit.Zero
            ? LayoutUnit.Max(floatSize, margin)
            : floatSize + margin;
    }

    private LogicalSize FindPercentageSize(LayoutBox? child)
    {
        return child?.Kind is LayoutBoxKind.Replaced
            ? _replacedPercentageSize
            : _percentageSize;
    }

    private InflowChildData ComputeChildData(InflowPosition position, LayoutBox? child, bool isNewContext)
    {
        var lineOffset = LayoutUnit.Zero;
        var margins = child is null
            ? default
            : ComputeChildMargins(child, isNewContext, out lineOffset);
        var marginStrut = position.MarginStrut;
        if (child is not null)
        {
            marginStrut.Append(margins.BlockStart, child.Style.HasQuirkyMargin(CssLogicalSide.BlockStart));
            if (!child.Style.GetMarginBlockStart(child.Style).IsZeroPixels)
            {
                NotifyMarginStrutModified();
            }
        }

        var offset = new FlowOffset(
            _space.FlowOffset.Line
                + _borderPadding.GetLineLeft(_isRightToLeft)
                + lineOffset
                + margins.GetLineLeft(_isRightToLeft),
            FlowBlockOffset + position.BlockOffset);
        return new InflowChildData(offset, marginStrut, margins);
    }

    // The margins of a child, and the free space beside it. For a new formatting context, both depend on the floating boxes, and
    // the caller finds them.
    private BoxStrut ComputeChildMargins(LayoutBox child, bool isNewContext, out LayoutUnit lineOffset)
    {
        lineOffset = LayoutUnit.Zero;
        var childStyle = child.Style;
        var margins = BoxEdges.ComputeMargins(childStyle, _percentageSize.Inline, _space.Direction);
        if (isNewContext)
        {
            return margins;
        }

        // The size is only necessary if the child is not simply as wide as this block.
        LayoutUnit? size = null;
        var alignmentOffset = LayoutUnit.Zero;
        if (childStyle.GetMarginInlineStart(_style).IsAuto || childStyle.GetMarginInlineEnd(_style).IsAuto)
        {
            size = ComputeChildInlineSize(child);
            margins = BoxEdges.ResolveAutoMargins(margins, childStyle, _style, _childAvailableSize.Inline, size.Value);
        }
        else if (IsAligned(child))
        {
            size = ComputeChildInlineSize(child);
            alignmentOffset = GetAlignmentOffset(child, _childAvailableSize.Inline, margins, size.Value);
        }

        if (!_isRightToLeft)
        {
            lineOffset = alignmentOffset;
            return margins;
        }

        size ??= ComputeChildInlineSize(child);
        lineOffset = _childAvailableSize.Inline - alignmentOffset - size.Value - margins.InlineSum;
        return margins;
    }

    private LayoutUnit ComputeChildInlineSize(LayoutBox child)
    {
        var builder = new ConstraintSpaceBuilder(_style, child.Style, _box.Tree, false)
        {
            AvailableSize = _childAvailableSize,
            PercentageSize = _percentageSize,
            InlineAutoBehavior = FindAutoBehavior(child, false),
        };
        var space = builder.Build();
        var borderPadding = BoxEdges.ComputeBorders(space, child) + BoxEdges.ComputePadding(space, child.Style);
        return BoxSizes.ComputeInlineSize(space, child, borderPadding);
    }

    // Whether the child can be somewhere else than at the start of the line. The old attribute "align" of the container results
    // in special values of "text-align".
    private bool IsAligned(LayoutBox child)
    {
        return !child.Style.ResolveJustifySelf(_style, CssValueKeyword.Normal).IsNormal
            || _style.Text.TextAlign is CssValueKeyword.WebkitLeft or CssValueKeyword.WebkitCenter or CssValueKeyword.WebkitRight;
    }

    private LayoutUnit GetAlignmentOffset(LayoutBox child, LayoutUnit availableSize, BoxStrut margins, LayoutUnit size)
    {
        var alignment = child.Style.ResolveJustifySelf(_style, CssValueKeyword.Normal);
        var position = alignment.Position;
        var isSafe = true;
        if (alignment.IsNormal)
        {
            position = _style.Text.TextAlign switch
            {
                CssValueKeyword.WebkitLeft => CssValueKeyword.Left,
                CssValueKeyword.WebkitCenter => CssValueKeyword.Center,
                CssValueKeyword.WebkitRight => CssValueKeyword.Right,
                _ => CssValueKeyword.Normal,
            };
        }
        else
        {
            isSafe = alignment.Overflow is CssValueKeyword.Safe;
        }

        var freeSpace = availableSize - size - margins.InlineSum;
        if (isSafe)
        {
            freeSpace = freeSpace.ClampNegativeToZero();
        }

        switch (position)
        {
            case CssValueKeyword.Left:
                return _isRightToLeft
                    ? freeSpace
                    : LayoutUnit.Zero;
            case CssValueKeyword.Right:
                return _isRightToLeft
                    ? LayoutUnit.Zero
                    : freeSpace;
            case CssValueKeyword.Center:
                return freeSpace / 2;
            case CssValueKeyword.End:
            case CssValueKeyword.FlowEnd:
                return freeSpace;
            case CssValueKeyword.SelfStart:
            case CssValueKeyword.SelfEnd:
                var side = position is CssValueKeyword.SelfStart
                    ? LogicalSides.InlineStart
                    : LogicalSides.InlineEnd;
                var ownSide = child.Style.Direction.ToLogical(side, _style.Direction);
                return (ownSide & (LogicalSides.InlineEnd | LogicalSides.BlockEnd)) is LogicalSides.None
                    ? LayoutUnit.Zero
                    : freeSpace;
            default:
                return LayoutUnit.Zero;
        }
    }

    private AutoSizeBehavior FindAutoBehavior(LayoutBox child, bool checksKind = true)
    {
        if (child.IsAnonymousBlock)
        {
            return AutoSizeBehavior.StretchImplicit;
        }

        var alignment = child.Style.ResolveJustifySelf(_style, CssValueKeyword.Normal);
        if (alignment.Position is CssValueKeyword.Stretch)
        {
            return AutoSizeBehavior.StretchExplicit;
        }

        if (!alignment.IsNormal)
        {
            return AutoSizeBehavior.FitContent;
        }

        var stretches = !checksKind || (child.StretchesAutoSize && _space.Direction.IsParallelTo(child.Style.Direction));
        return stretches
            ? AutoSizeBehavior.StretchImplicit
            : AutoSizeBehavior.FitContent;
    }

    private ConstraintSpace CreateChildSpace(
        LayoutBox? child,
        InflowChildData childData,
        LogicalSize availableSize,
        bool isNewContext,
        LayoutUnit? childOffset = null,
        bool hasClearancePastFloats = false)
    {
        var childStyle = child?.Style ?? _style;
        var builder = new ConstraintSpaceBuilder(_style, childStyle, _box.Tree, isNewContext, _space.IsMeasuring)
        {
            InlineAutoBehavior = child is null
                ? AutoSizeBehavior.StretchImplicit
                : FindAutoBehavior(child),
            AvailableSize = availableSize,
            PercentageSize = FindPercentageSize(child),
        };
        if ((child is null || child.IsAnonymousBlock) && _replacedPercentageSize != _percentageSize)
        {
            builder.ReplacedChildPercentageBlockSize = _replacedPercentageSize.Block;
        }

        SetIgnoredMargins(child, childStyle, builder);
        var space = builder.Build();
        space.UsesInlineBlockBaseline = _space.UsesInlineBlockBaseline;
        space.IsPushedByFloats = childData.IsPushedByFloats;
        if (_space.TableCell is { } cell)
        {
            space.IsTableCellChild = true;
            space.IsRestrictedTableCellChild = cell.IsRestrictedBlockSize
                && child is { IsSemiReplaced: false }
                && _percentageSize.Block.IsIndefinite
                && childStyle.LogicalHeight.HasPercentage
                && childStyle.HasBlockScrollbar;
        }

        SetOffsets(child, childData, space, childOffset, hasClearancePastFloats);
        if (!isNewContext)
        {
            space.MarginStrut = childData.MarginStrut;
            space.FlowOffset = childData.EstimatedOffset;
            space.ExclusionSpace = _builder.ExclusionSpace;
            if (_builder.BlockOffset is null)
            {
                space.AdjoiningObjects = _builder.AdjoiningObjects;
            }
        }

        return space;
    }

    private void SetOffsets(
        LayoutBox? child,
        InflowChildData childData,
        ConstraintSpace space,
        LayoutUnit? childOffset,
        bool hasClearancePastFloats)
    {
        var isResolved = _builder.BlockOffset is not null;
        if (!isResolved)
        {
            space.ForcedBlockOffset = _space.ForcedBlockOffset;
            space.OptimisticBlockOffset = _space.OptimisticBlockOffset;
        }
        else if (child?.LastResult?.Space is { } oldSpace && (oldSpace.ForcedBlockOffset ?? oldSpace.OptimisticBlockOffset) is { } oldOffset)
        {
            // The margins of the content are probably the same as last time.
            space.OptimisticBlockOffset = oldOffset + childData.EstimatedOffset.Block - oldSpace.FlowOffset.Block;
        }

        if (childOffset is not null && !space.IsNewFormattingContext)
        {
            space.ForcedBlockOffset = childOffset;
        }

        space.HasAncestorClearancePastFloats = hasClearancePastFloats || (!isResolved && _space.HasAncestorClearancePastFloats);
        if (space.IsNewFormattingContext)
        {
            return;
        }

        var clearance = _space.IsNewFormattingContext
            ? LayoutUnit.Minimum
            : _space.ClearanceOffset;
        if (child is not null)
        {
            var childClearance = _builder.ExclusionSpace.GetClearance(child.Style.GetClearSides(_isRightToLeft));
            clearance = LayoutUnit.Max(clearance, childClearance);
        }

        space.ClearanceOffset = clearance;
    }

    // Margins that leave this block do not reduce the size of a child with "height: stretch".
    private void SetIgnoredMargins(LayoutBox? child, ComputedStyle childStyle, ConstraintSpaceBuilder builder)
    {
        if (_space.IsNewFormattingContext)
        {
            return;
        }

        if (_box.IsAnonymousBlock)
        {
            builder.SetIgnoredMarginsForStretch(_space.Direction, _space.IgnoredMarginsForStretch);
            return;
        }

        if (child is not null && !child.IsAnonymousBlock && !HasStretch(childStyle, _space.Direction.IsHorizontal))
        {
            return;
        }

        var sides = LogicalSides.None;
        if (_borderPadding.BlockStart.IsZero)
        {
            sides |= LogicalSides.BlockStart;
        }

        if (_borderPadding.BlockEnd.IsZero)
        {
            sides |= LogicalSides.BlockEnd;
        }

        builder.SetIgnoredMarginsForStretch(_space.Direction, sides);
    }

    // Goes over the children and adds up what is side by side.
    private struct WidthMeasurement
    {
        private MinMaxSizes _sizes;

        public readonly MinMaxSizes Sizes => _sizes;

        public LayoutUnit LeftSize { get; private set; }

        public LayoutUnit RightSize { get; private set; }

        public bool DependsOnBlockConstraints { get; private set; }

        public WidthMeasurement(LayoutUnit leftSize, LayoutUnit rightSize)
        {
            LeftSize = leftSize;
            RightSize = rightSize;
        }

        public void Clear(FloatSides sides)
        {
            if (sides is FloatSides.None)
            {
                return;
            }

            _sizes.Maximum = LayoutUnit.Max(_sizes.Maximum, LeftSize + RightSize);
            if (sides.HasFlag(FloatSides.Left))
            {
                LeftSize = LayoutUnit.Zero;
            }

            if (sides.HasFlag(FloatSides.Right))
            {
                RightSize = LayoutUnit.Zero;
            }
        }

        public void AddFloat(MinMaxSizesResult result, LayoutUnit margins, bool isLeft)
        {
            var size = (result.Sizes.Maximum + margins).ClampNegativeToZero();
            if (isLeft)
            {
                LeftSize += size;
            }
            else
            {
                RightSize += size;
            }

            _sizes.Maximum = LayoutUnit.Max(_sizes.Maximum, LeftSize + RightSize);
            _sizes.Minimum = LayoutUnit.Max(_sizes.Minimum, result.Sizes.Minimum + margins);
            DependsOnBlockConstraints |= result.DependsOnBlockConstraints;
        }

        public void Add(MinMaxSizesResult result, LayoutUnit maximum, LayoutUnit margins)
        {
            _sizes.Maximum = LayoutUnit.Max(_sizes.Maximum, maximum);
            _sizes.Minimum = LayoutUnit.Max(_sizes.Minimum, result.Sizes.Minimum + margins);
            DependsOnBlockConstraints |= result.DependsOnBlockConstraints;
            LeftSize = LayoutUnit.Zero;
            RightSize = LayoutUnit.Zero;
        }
    }
}
