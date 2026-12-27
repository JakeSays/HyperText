// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Dom.Svg;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Inline;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Absolute;

// Lays out absolute boxes, after the size of their container is known.
internal readonly struct OutOfFlowLayout
{
    private readonly BoxFragmentBuilder _builder;
    private readonly LayoutBox _container;

    private OutOfFlowLayout(BoxFragmentBuilder builder)
    {
        _builder = builder;
        _container = builder.Box!;
    }

    // Whether the position of an absolute box relates to this container, and not to an ancestor of it.
    public static bool IsContainer(LayoutBox container, LayoutBox box)
    {
        if (container == container.Tree.Root || container.Source is SvgForeignObjectElement)
        {
            return true;
        }

        // The content of a "fieldset" element contains the boxes that relate to the element.
        var style = container.Parent is LayoutFieldset fieldset && fieldset.Content == container
            ? fieldset.Style
            : container.Style;
        return box.Style.IsFixed
            ? style.HasTransform
            : style.IsPositioned;
    }

    // Adds all absolute boxes that relate to the box of the builder. The others remain for its ancestors.
    public static void Run(BoxFragmentBuilder builder)
    {
        if (builder.OutOfFlowCandidates.Count == 0)
        {
            return;
        }

        var remaining = new List<OutOfFlowBox>();
        new OutOfFlowLayout(builder).Run(remaining);
        builder.OutOfFlowCandidates.AddRange(remaining);
    }

    private static LayoutUnit? ResolveInset(StyleLength length, LayoutUnit availableSize)
    {
        return length.IsAuto
            ? null
            : length.ToLayoutUnit(availableSize);
    }

    private static LayoutUnit? ResolveMargin(StyleLength length, LayoutUnit percentageBase)
    {
        return length.IsAuto
            ? null
            : length.ToLayoutUnit(percentageBase);
    }

    private static AutoSizeBehavior FindAutoBehavior(LayoutBox box, BoxAlignment alignment, bool hasAutoInset)
    {
        if (hasAutoInset)
        {
            return AutoSizeBehavior.FitContent;
        }

        if (alignment.Position is CssValueKeyword.Stretch)
        {
            return AutoSizeBehavior.StretchExplicit;
        }

        return alignment.IsNormal && box.Kind is not LayoutBoxKind.Table and not LayoutBoxKind.Replaced
            ? AutoSizeBehavior.StretchImplicit
            : AutoSizeBehavior.FitContent;
    }

    private static bool NeedsLayoutForBlockSize(LayoutBox box, AutoSizeBehavior behavior)
    {
        var style = box.Style;
        if (box.Kind is LayoutBoxKind.Table
            || style.LogicalHeight.HasContent
            || style.LogicalMinHeight.HasContent
            || style.LogicalMaxHeight.HasContent)
        {
            return true;
        }

        if (!style.LogicalHeight.HasAuto)
        {
            return false;
        }

        return behavior switch
        {
            AutoSizeBehavior.FitContent => true,
            AutoSizeBehavior.StretchExplicit => false,
            AutoSizeBehavior.StretchImplicit => style.LogicalAspectRatio is not null,
            _ => throw new ArgumentOutOfRangeException(nameof(behavior), behavior, "The behavior is not defined."),
        };
    }

    // A box can contain further absolute boxes that also relate to this container.
    private void Run(List<OutOfFlowBox> remaining)
    {
        while (_builder.OutOfFlowCandidates.Count > 0)
        {
            var candidates = _builder.OutOfFlowCandidates.ToArray();
            _builder.OutOfFlowCandidates.Clear();
            foreach (var candidate in candidates)
            {
                if (IsContainer(candidate))
                {
                    Layout(candidate);
                    Run(remaining);
                }
                else
                {
                    remaining.Add(candidate);
                }
            }
        }
    }

    private bool IsContainer(OutOfFlowBox candidate)
    {
        return candidate.InlineContainer is { } inline
            ? inline.FindContainingBox() == _container
            : IsContainer(_container, candidate.Box);
    }

    // The area that the position and the size of the box relate to
    private LogicalRect FindArea(LayoutBox box)
    {
        var paddingBox = new LogicalRect(_builder.Border.StartOffset, _builder.Size.Shrink(_builder.Border));
        return _builder.AbsoluteAreas?.GetArea(box, paddingBox) ?? paddingBox;
    }

    private void Layout(OutOfFlowBox candidate)
    {
        var box = candidate.Box;
        var style = box.Style;
        var direction = style.Direction;
        var isParallel = _builder.Direction.IsParallelTo(direction);
        var containerDirection = candidate.InlineContainer?.Style.Direction ?? _builder.Direction;
        var rect = candidate.InlineContainer is null
            ? FindArea(box)
            : FindInlineRect(candidate);
        var space = CreateSpace(style, rect.Size);
        var availableSize = space.AvailableSize;
        var insets = GetInsets(style, availableSize);

        // The static position in the direction of the box
        var outerSize = _builder.Direction.ToPhysical(rect.Size);
        var staticPosition = candidate.Position
            .Move(new LogicalOffset(-rect.Offset.Inline, -rect.Offset.Block))
            .Convert(_builder.Direction, direction, outerSize);
        var justify = style.ResolveJustifySelf(null, CssValueKeyword.Normal);
        var align = style.ResolveAlignSelf(null, CssValueKeyword.Normal);
        var inlineAlignment = isParallel
            ? justify
            : align;
        var blockAlignment = isParallel
            ? align
            : justify;
        var isTable = box.Kind is LayoutBoxKind.Table;
        var inlineAxis = OutOfFlowAxis.Create(
            availableSize.Inline,
            insets.InlineStart,
            insets.InlineEnd,
            staticPosition.Offset.Inline,
            staticPosition.InlineEdge,
            inlineAlignment,
            isParallel,
            direction,
            containerDirection,
            isTable);
        var blockAxis = OutOfFlowAxis.Create(
            availableSize.Block,
            insets.BlockStart,
            insets.BlockEnd,
            staticPosition.Offset.Block,
            staticPosition.BlockEdge,
            blockAlignment,
            !isParallel,
            direction,
            containerDirection,
            isTable);
        var inlineBehavior = FindAutoBehavior(box, inlineAlignment, inlineAxis.HasAutoInset);
        var blockBehavior = FindAutoBehavior(box, blockAlignment, blockAxis.HasAutoInset);
        var borderPadding = BoxEdges.ComputeBorders(space, box) + BoxEdges.ComputePadding(space, style);
        var areaSize = new LogicalSize(inlineAxis.Size, blockAxis.Size);
        LayoutUnit inlineSize;
        LayoutUnit blockSize;
        LayoutResult? result = null;
        if (box is LayoutReplaced replaced)
        {
            var replacedSpace = CreateOwnSpace(direction, isParallel, areaSize, availableSize, blockBehavior);
            replacedSpace.InlineAutoBehavior = inlineBehavior;
            var size = ReplacedSizes.Compute(replaced, replacedSpace, borderPadding);
            inlineSize = size.Inline;
            blockSize = size.Block;
        }
        else
        {
            inlineSize = ComputeInlineSize(box, space, borderPadding, areaSize, inlineBehavior, blockBehavior);
            if (NeedsLayoutForBlockSize(box, blockBehavior))
            {
                result = LayoutBox(box, direction, isParallel, new LogicalSize(inlineSize, areaSize.Block), availableSize, blockBehavior);
                blockSize = result.Fragment.GetSize(direction).Block;
            }
            else
            {
                var resolver = new BlockSizeResolver(space, style, borderPadding, areaSize.Block);
                blockSize = resolver.ResolveMain(style.LogicalHeight, SizeKeyword.Stretch);
                blockSize = BoxSizes.ComputeInitialMinMaxBlockSizes(space, box, borderPadding, areaSize.Block).Clamp(blockSize);
            }
        }

        if (box.Kind is LayoutBoxKind.Replaced)
        {
            var fixedSpace = CreateOwnSpace(direction, isParallel, new LogicalSize(inlineSize, blockSize), availableSize, blockBehavior);
            fixedSpace.IsFixedInlineSize = true;
            fixedSpace.IsFixedBlockSize = true;
            result = box.Layout(fixedSpace);
        }

        result ??= LayoutBox(box, direction, isParallel, new LogicalSize(inlineSize, areaSize.Block), availableSize, blockBehavior);
        Add(candidate, result, rect, space, inlineAxis, blockAxis, new LogicalSize(inlineSize, blockSize), isParallel, containerDirection);
    }

    private void Add(
        OutOfFlowBox candidate,
        LayoutResult result,
        LogicalRect rect,
        ConstraintSpace space,
        OutOfFlowAxis inlineAxis,
        OutOfFlowAxis blockAxis,
        LogicalSize size,
        bool isParallel,
        CssWritingDirection containerDirection)
    {
        var style = candidate.Box.Style;
        var direction = style.Direction;
        var percentageBase = space.MarginPercentageBase;
        var startSides = containerDirection.ToLogical(LogicalSides.InlineStart | LogicalSides.BlockStart, direction);
        inlineAxis.Place(
            size.Inline,
            ResolveMargin(style.GetMarginInlineStart(style), percentageBase),
            ResolveMargin(style.GetMarginInlineEnd(style), percentageBase),
            startSides.HasFlag(LogicalSides.InlineStart),
            !isParallel,
            out var inlineStart,
            out var inlineEnd);
        blockAxis.Place(
            size.Block,
            ResolveMargin(style.GetMarginBlockStart(style), percentageBase),
            ResolveMargin(style.GetMarginBlockEnd(style), percentageBase),
            startSides.HasFlag(LogicalSides.BlockStart),
            isParallel,
            out var blockStart,
            out var blockEnd);
        var distances = new BoxStrut(inlineStart, inlineEnd, blockStart, blockEnd);
        var offset = rect.Offset + _builder.Direction.ToLogical(direction.ToPhysical(distances)).StartOffset;
        _builder.AddResult(result, offset + candidate.InlineContainerOffset);
    }

    private OptionalInsets GetInsets(ComputedStyle style, LogicalSize availableSize)
    {
        var direction = style.Direction;
        return new OptionalInsets(
            ResolveInset(GetInset(style, direction.Resolve(CssLogicalSide.InlineStart)), availableSize.Inline),
            ResolveInset(GetInset(style, direction.Resolve(CssLogicalSide.InlineEnd)), availableSize.Inline),
            ResolveInset(GetInset(style, direction.Resolve(CssLogicalSide.BlockStart)), availableSize.Block),
            ResolveInset(GetInset(style, direction.Resolve(CssLogicalSide.BlockEnd)), availableSize.Block));
    }

    private static StyleLength GetInset(ComputedStyle style, CssLogicalSide side)
    {
        return side switch
        {
            CssLogicalSide.Top => style.Box.Top,
            CssLogicalSide.Right => style.Box.Right,
            CssLogicalSide.Bottom => style.Box.Bottom,
            CssLogicalSide.Left => style.Box.Left,
            _ => throw new ArgumentOutOfRangeException(nameof(side), side, "The side is not one of the screen."),
        };
    }

    // An inline element contains absolute boxes from its start in the first line to its end in the last one.
    private LogicalRect FindInlineRect(OutOfFlowBox candidate)
    {
        var inline = candidate.InlineContainer!;
        var physicalSize = _builder.Direction.ToPhysical(_builder.Size);
        LogicalRect? first = null;
        LogicalRect? last = null;
        var firstLine = -1;
        var lastLine = -1;
        var line = -1;
        var isBlock = false;
        var isEmpty = false;
        foreach (var item in _builder.CreateLines(physicalSize))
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

            var rect = _builder.Direction.ToLogical(item.Rect, physicalSize);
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

        // Without such a part, Chromium uses the corner of the block.
        var corner = _builder.Direction.ToLogical(default(PhysicalRect), physicalSize);
        first ??= corner;
        last ??= corner;
        var borders = BoxEdges.ComputeBorders(inline.Style);
        if (inline.Style.Direction != _builder.Direction)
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

    private LayoutUnit ComputeInlineSize(
        LayoutBox box,
        ConstraintSpace space,
        BoxStrut borderPadding,
        LogicalSize areaSize,
        AutoSizeBehavior inlineBehavior,
        AutoSizeBehavior blockBehavior)
    {
        var style = box.Style;
        var isParallel = !space.IsOrthogonalRoot;
        var isBlockExplicit = inlineBehavior is AutoSizeBehavior.FitContent
            || !style.LogicalHeight.HasAuto
            || blockBehavior is AutoSizeBehavior.StretchExplicit;
        var usesAspectRatio = inlineBehavior is not AutoSizeBehavior.StretchExplicit
            && isBlockExplicit
            && style.LogicalAspectRatio is not null
            && !ResolveBlockSize().IsIndefinite;
        var autoKeyword = inlineBehavior is AutoSizeBehavior.FitContent || usesAspectRatio
            ? SizeKeyword.FitContent
            : SizeKeyword.Stretch;
        SizeKeyword? minimumKeyword = usesAspectRatio && !style.IsScrollableInline
            ? SizeKeyword.MinIntrinsic
            : null;
        var resolver = new InlineSizeResolver(space, style, borderPadding, Measure);
        var size = resolver.ResolveMain(style.LogicalWidth, autoKeyword, false, areaSize.Inline);
        var limits = BoxSizes.ComputeMinMaxInlineSizes(
            space,
            box,
            borderPadding,
            minimumKeyword,
            Measure,
            false,
            FitContentMode.Normal,
            areaSize.Inline);
        return limits.Clamp(size);

        LayoutUnit ResolveBlockSize()
        {
            SizeKeyword? keyword = blockBehavior is AutoSizeBehavior.FitContent
                ? SizeKeyword.FitContent
                : SizeKeyword.Stretch;
            return new BlockSizeResolver(space, style, borderPadding, areaSize.Block).ResolveMain(style.LogicalHeight, keyword);
        }

        MinMaxSizesResult Measure(ContentSizeKind kind)
        {
            var measureSpace = CreateOwnSpace(style.Direction, isParallel, areaSize, space.PercentageSize, blockBehavior);
            measureSpace.IsMeasuring = true;
            return box.ComputeMinMaxSizes(style.Direction, kind, measureSpace);
        }
    }

    private LayoutResult LayoutBox(
        LayoutBox box,
        CssWritingDirection direction,
        bool isParallel,
        LogicalSize size,
        LogicalSize percentageSize,
        AutoSizeBehavior blockBehavior)
    {
        var space = CreateOwnSpace(direction, isParallel, size, percentageSize, blockBehavior);
        space.IsFixedInlineSize = true;
        return box.Layout(space);
    }

    // The space in the direction of the container
    private ConstraintSpace CreateSpace(ComputedStyle style, LogicalSize size)
    {
        var builder = new ConstraintSpaceBuilder(_container.Style, style, _container.Tree, true)
        {
            AvailableSize = size,
        };
        return builder.Build();
    }

    // The space in the direction of the box itself
    private static ConstraintSpace CreateOwnSpace(
        CssWritingDirection direction,
        bool isParallel,
        LogicalSize availableSize,
        LogicalSize percentageSize,
        AutoSizeBehavior blockBehavior)
    {
        var builder = new ConstraintSpaceBuilder(direction, true)
        {
            AvailableSize = availableSize,
            PercentageSize = percentageSize,
            BlockAutoBehavior = blockBehavior,
        };
        var space = builder.Build();
        space.IsOrthogonalRoot = !isParallel;
        return space;
    }

    private readonly struct OptionalInsets
    {
        public LayoutUnit? InlineStart { get; }

        public LayoutUnit? InlineEnd { get; }

        public LayoutUnit? BlockStart { get; }

        public LayoutUnit? BlockEnd { get; }

        public OptionalInsets(LayoutUnit? inlineStart, LayoutUnit? inlineEnd, LayoutUnit? blockStart, LayoutUnit? blockEnd)
        {
            InlineStart = inlineStart;
            InlineEnd = inlineEnd;
            BlockStart = blockStart;
            BlockEnd = blockEnd;
        }
    }
}
