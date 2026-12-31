// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Absolute;

// Finds the size and the place of an absolute box, after the size of its container is known.
internal sealed class AbsoluteBoxLayout
{
    private readonly AbsoluteContainer _container;
    private readonly OutOfFlowBox _candidate;
    private readonly LayoutBox _box;
    private readonly ComputedStyle _style;
    private readonly CssWritingDirection _direction;
    private readonly bool _isParallel;

    // The direction of the box or inline element that the position relates to
    private readonly CssWritingDirection _containerDirection;

    // What an anchor changes, or null if the box does not have one
    private readonly AnchoredPosition? _position;

    // Whether the box still needs a layout on its page, so that everything here only serves to find
    // its size.
    private readonly bool _isMeasuring;

    // The area in the direction of the box
    private readonly LogicalSize _percentageSize;
    private readonly AutoSizeBehavior _blockBehavior;

    // The final width, and the height that is available or already known
    private readonly LogicalSize _size;
    private LayoutResult? _result;

    // The number of changes before the last measurement of the content, or null if the width does
    // not depend on the content.
    private int? _measuredScrollbarChangeCount;

    // The place in the container, including its border
    public LogicalOffset Offset { get; }

    // The size in the direction of the container. On a page, a break can still make the box higher.
    public LogicalSize Size { get; }

    // What matters about the container for breaks in the box
    public FragmentainerTraits Traits { get; }

    // Whether the box with its margins stays in its area.
    public bool Fits { get; }

    // The size of the area that the box can use
    public PhysicalSize AreaSize { get; }

    // Whether the width is wrong now, because scroll bars in the box have appeared or disappeared
    // after its measurement.
    private bool HasWrongWidth => _measuredScrollbarChangeCount is { } count && count != _box.ScrollbarChangeCount;

    private AbsoluteBoxLayout(AbsoluteContainer container, OutOfFlowBox candidate, AnchoredPosition? position, bool isMeasuring)
    {
        Traits = candidate.RequiresContentBeforeBreaking
            ? FragmentainerTraits.RequiresContentBeforeBreaking
            : FragmentainerTraits.None;
        _container = container;
        _candidate = candidate;
        _box = candidate.Box;
        _style = _box.Style;
        _direction = _style.Direction;
        _isParallel = container.Direction.IsParallelTo(_direction);
        _isMeasuring = isMeasuring;
        _position = position;
        _containerDirection = candidate.InlineContainer?.Style.Direction ?? container.Direction;
        var rect = position is null
            ? container.FindArea(candidate)
            : FindAnchoredArea(position, candidate.InlineContainerOffset);
        var space = CreateAreaSpace(rect.Size);
        _percentageSize = space.AvailableSize;
        var inlineAxis = CreateAxis(candidate, rect, true, out var inlineAlignment);
        var blockAxis = CreateAxis(candidate, rect, false, out var blockAlignment);
        SetLimits(candidate, ref inlineAxis, ref blockAxis);
        var inlineBehavior = FindAutoBehavior(inlineAlignment, inlineAxis.HasAutoInset);
        _blockBehavior = FindAutoBehavior(blockAlignment, blockAxis.HasAutoInset);
        var borderPadding = BoxEdges.ComputeBorders(space, _box) + BoxEdges.ComputePadding(space, _style);
        var areaSize = new LogicalSize(inlineAxis.Size, blockAxis.Size);
        AreaSize = _direction.ToPhysical(new LogicalSize(inlineAxis.OriginalSize, blockAxis.OriginalSize));
        LogicalSize size;
        if (_box is LayoutReplaced replaced)
        {
            var replacedSpace = CreateOwnSpace(areaSize, _percentageSize, _blockBehavior);
            replacedSpace.InlineAutoBehavior = inlineBehavior;
            size = ReplacedSizes.Compute(replaced, replacedSpace, borderPadding);
            _size = size;
        }
        else
        {
            var inlineSize = ComputeInlineSize(space, borderPadding, areaSize, inlineBehavior);
            _size = new LogicalSize(inlineSize, areaSize.Block);
            size = new LogicalSize(inlineSize, ComputeBlockSize(space, borderPadding));
        }

        Place(space, inlineAxis, blockAxis, size, out var inlinePlace, out var blockPlace);
        Fits = inlineAxis.Contains(inlinePlace) && blockAxis.Contains(blockPlace);
        var distances = new BoxStrut(inlinePlace.Start, inlinePlace.End, blockPlace.Start, blockPlace.End);
        Offset = rect.Offset + container.Direction.ToLogical(_direction.ToPhysical(distances)).StartOffset + candidate.InlineContainerOffset;
        Size = _isParallel
            ? size
            : new LogicalSize(size.Block, size.Inline);
    }

    public static AbsoluteBoxLayout Create(AbsoluteContainer container, OutOfFlowBox candidate, AnchoredPosition? position, bool isMeasuring)
    {
        // The height can need a layout, which can add scroll bars. Then, the width is wrong.
        var scrollbars = candidate.Box.Scrollbars;
        var layout = new AbsoluteBoxLayout(container, candidate, position, isMeasuring);
        return candidate.Box.Scrollbars == scrollbars
            ? layout
            : layout.Repeat(scrollbars, false, out _);
    }

    // Lays out the box. The width is fixed then, so the box cannot start again with another one if
    // scroll bars appear.
    public LayoutResult Layout(out LogicalOffset offset)
    {
        var scrollbars = _box.Scrollbars;
        var layout = this;
        var result = LayoutOnce();
        if (HasWrongWidth)
        {
            layout = Repeat(scrollbars, true, out var newResult);
            result = newResult!;
        }

        offset = layout.Offset;
        return result;
    }

    // Starts over until all scroll bars that are necessary have appeared. The result is only there
    // if the box also needs its final layout.
    private AbsoluteBoxLayout Repeat(Scrollbars previousScrollbars, bool isFinal, out LayoutResult? result)
    {
        var freezer = _box.Tree.ScrollbarFreezer;
        var finalScrollbars = _container.IsOwnMeasurement
            ? Scrollbars.Both
            : Scrollbars.None;

        var ignoredScrollbar = Scrollbars.None;
        if (isFinal && !_container.IsOwnMeasurement && _box.Scrollbars is Scrollbars.Both)
        {
            // The width that was too small can be the only reason for the scroll bar along the
            // lines.
            ignoredScrollbar = _direction.IsHorizontal
                ? Scrollbars.Horizontal
                : Scrollbars.Vertical;
        }

        AbsoluteBoxLayout layout;
        do
        {
            finalScrollbars |= _box.Scrollbars & ~previousScrollbars;
            finalScrollbars &= ~ignoredScrollbar;
            ignoredScrollbar = Scrollbars.None;
            previousScrollbars = _box.Scrollbars;
            var isFrozen = freezer.Start(_box, finalScrollbars);
            try
            {
                layout = new AbsoluteBoxLayout(_container, _candidate, _position, _isMeasuring);
                result = isFinal
                    ? layout.LayoutOnce()
                    : null;
            }
            finally
            {
                if (isFrozen)
                {
                    freezer.End();
                }
            }
        }
        while (_box.Scrollbars != previousScrollbars);

        return layout;
    }

    private LayoutResult LayoutOnce()
    {
        return _result ?? _box.Layout(CreateSpace());
    }

    // The space for the final layout of the box
    public ConstraintSpace CreateSpace()
    {
        var space = CreateOwnSpace(_size, _percentageSize, _blockBehavior);
        space.IsFixedInlineSize = true;
        space.IsFixedBlockSize = _box.Kind is LayoutBoxKind.Replaced;
        space.SharesAnnotationSpace = _container.SharesAnnotationSpace;
        if (!_box.IsMonolithic)
        {
            space.Fragmentainer = _container.Column?.CreateForChild(
                _box,
                LayoutUnit.Indefinite,
                LayoutUnit.Zero,
                FragmentainerTraits.IgnoresForcedBreaks);
        }

        return space;
    }

    // An automatic distance is zero if the box is beside an anchor.
    private static LayoutUnit? ResolveInset(StyleLength length, LayoutUnit availableSize, bool isAnchored)
    {
        if (!length.IsAuto)
        {
            return length.ToLayoutUnit(availableSize);
        }

        return isAnchored
            ? LayoutUnit.Zero
            : null;
    }

    private static LayoutUnit? ResolveMargin(StyleLength length, LayoutUnit percentageBase)
    {
        return length.IsAuto
            ? null
            : length.ToLayoutUnit(percentageBase);
    }

    // The offset of the inline container is separate from that of the area.
    private LogicalRect FindAnchoredArea(AnchoredPosition position, LogicalOffset inlineOffset)
    {
        var rect = _container.Direction.ToLogical(position.Area, _container.Direction.ToPhysical(_container.Size));
        rect.Offset -= inlineOffset;
        return rect;
    }

    private BoxAlignment FindAlignment(bool isContainerInline)
    {
        var value = isContainerInline
            ? _style.Flex.JustifySelf
            : _style.Flex.AlignSelf;
        var alignment = BoxAlignment.Create(value);
        if (!alignment.IsNormal)
        {
            return alignment;
        }

        return _position?.FindNormalAlignment(_style, isContainerInline, _containerDirection) ?? new BoxAlignment(CssValueKeyword.Normal);
    }

    private OutOfFlowAxis CreateAxis(OutOfFlowBox candidate, LogicalRect rect, bool isInline, out BoxAlignment alignment)
    {
        // The static position in the direction of the box
        var areaSize = _container.Direction.ToPhysical(rect.Size);
        var staticPosition = candidate.Position
            .Move(new LogicalOffset(-rect.Offset.Inline, -rect.Offset.Block))
            .Convert(_container.Direction, _direction, areaSize);
        var isContainerInline = isInline == _isParallel;
        alignment = FindAlignment(isContainerInline);

        // At the static position in a flexbox with a column, the property for the other direction
        // counts.
        var isStaticInline = isContainerInline != staticPosition.IsAlignedInline;
        var staticSafeBias = OutOfFlowAxis.FindSafeBias(FindAlignment(isStaticInline), isStaticInline, _direction, _containerDirection);
        var isTable = _box.Kind is LayoutBoxKind.Table;
        var isCentered = _position?.Center is not null && alignment.Position is CssValueKeyword.AnchorCenter;
        var isAnchored = isCentered || _position is { HasPositionArea: true };
        var axis = isInline
            ? OutOfFlowAxis.Create(
                _percentageSize.Inline,
                ResolveInset(FindInset(CssLogicalSide.InlineStart), _percentageSize.Inline, isAnchored),
                ResolveInset(FindInset(CssLogicalSide.InlineEnd), _percentageSize.Inline, isAnchored),
                staticPosition.Offset.Inline,
                staticPosition.InlineEdge,
                staticSafeBias,
                alignment,
                isContainerInline,
                _direction,
                _containerDirection,
                isTable)
            : OutOfFlowAxis.Create(
                _percentageSize.Block,
                ResolveInset(FindInset(CssLogicalSide.BlockStart), _percentageSize.Block, isAnchored),
                ResolveInset(FindInset(CssLogicalSide.BlockEnd), _percentageSize.Block, isAnchored),
                staticPosition.Offset.Block,
                staticPosition.BlockEdge,
                staticSafeBias,
                alignment,
                isContainerInline,
                _direction,
                _containerDirection,
                isTable);
        if (isCentered)
        {
            var center = _direction.ToLogical(_position!.Center!.Value, areaSize, default);
            var axisCenter = isInline
                ? center.Inline
                : center.Block;
            axis.SetAnchorCenter(axisCenter);
        }

        return axis;
    }

    private StyleLength FindInset(CssLogicalSide side)
    {
        return _style.FindInset(_direction.Resolve(side));
    }

    private void SetLimits(OutOfFlowBox candidate, ref OutOfFlowAxis inlineAxis, ref OutOfFlowAxis blockAxis)
    {
        var limits = _direction.ToLogical(_container.Direction.ToPhysical(_container.FindOverflowLimits(candidate, _position)));
        inlineAxis.SetLimits(limits.InlineStart, limits.InlineEnd);
        blockAxis.SetLimits(limits.BlockStart, limits.BlockEnd);
    }

    private AutoSizeBehavior FindAutoBehavior(BoxAlignment alignment, bool hasAutoInset)
    {
        if (hasAutoInset)
        {
            return AutoSizeBehavior.FitContent;
        }

        if (alignment.Position is CssValueKeyword.Stretch)
        {
            return AutoSizeBehavior.StretchExplicit;
        }

        return alignment.IsNormal && _box.Kind is not LayoutBoxKind.Table and not LayoutBoxKind.Replaced
            ? AutoSizeBehavior.StretchImplicit
            : AutoSizeBehavior.FitContent;
    }

    private bool NeedsLayoutForBlockSize()
    {
        if (_box.Kind is LayoutBoxKind.Table
            || _style.LogicalHeight.HasContent
            || _style.LogicalMinHeight.HasContent
            || _style.LogicalMaxHeight.HasContent)
        {
            return true;
        }

        if (!_style.LogicalHeight.HasAuto)
        {
            return false;
        }

        return _blockBehavior switch
        {
            AutoSizeBehavior.FitContent => true,
            AutoSizeBehavior.StretchExplicit => false,
            AutoSizeBehavior.StretchImplicit => _style.LogicalAspectRatio is not null,
            _ => throw new InvalidOperationException("The behavior is not defined."),
        };
    }

    private LayoutUnit ComputeInlineSize(
        ConstraintSpace space,
        BoxStrut borderPadding,
        LogicalSize areaSize,
        AutoSizeBehavior inlineBehavior)
    {
        var isBlockExplicit = inlineBehavior is AutoSizeBehavior.FitContent
            || !_style.LogicalHeight.HasAuto
            || _blockBehavior is AutoSizeBehavior.StretchExplicit;
        var usesAspectRatio = inlineBehavior is not AutoSizeBehavior.StretchExplicit
            && isBlockExplicit
            && _style.LogicalAspectRatio is not null
            && !ResolveBlockSize().IsIndefinite;
        var autoKeyword = inlineBehavior is AutoSizeBehavior.FitContent || usesAspectRatio
            ? SizeKeyword.FitContent
            : SizeKeyword.Stretch;
        var overflow = _direction.IsHorizontal
            ? _style.Box.OverflowX
            : _style.Box.OverflowY;
        SizeKeyword? minimumKeyword = usesAspectRatio && overflow is CssValueKeyword.Visible
            ? SizeKeyword.MinIntrinsic
            : null;
        var resolver = new InlineSizeResolver(space, _style, borderPadding, Measure);
        var size = resolver.ResolveMain(_style.LogicalWidth, autoKeyword, false, areaSize.Inline);
        var limits = BoxSizes.ComputeMinMaxInlineSizes(
            space,
            _box,
            borderPadding,
            minimumKeyword,
            Measure,
            false,
            FitContentMode.Normal,
            areaSize.Inline);
        return limits.Clamp(size);

        LayoutUnit ResolveBlockSize()
        {
            SizeKeyword? keyword = _blockBehavior is AutoSizeBehavior.FitContent
                ? SizeKeyword.FitContent
                : SizeKeyword.Stretch;
            return new BlockSizeResolver(space, _style, borderPadding, areaSize.Block).ResolveMain(_style.LogicalHeight, keyword);
        }

        MinMaxSizesResult Measure(ContentSizeKind kind)
        {
            var measureSpace = CreateOwnSpace(areaSize, space.PercentageSize, _blockBehavior);
            measureSpace.IsMeasuring = true;
            measureSpace.IsOwnMeasurement = true;
            _measuredScrollbarChangeCount = _box.ScrollbarChangeCount;
            return _box.ComputeMinMaxSizes(_direction, kind, measureSpace);
        }
    }

    private LayoutUnit ComputeBlockSize(ConstraintSpace space, BoxStrut borderPadding)
    {
        if (!NeedsLayoutForBlockSize())
        {
            var resolver = new BlockSizeResolver(space, _style, borderPadding, _size.Block);
            var size = resolver.ResolveMain(_style.LogicalHeight, SizeKeyword.Stretch);
            return BoxSizes.ComputeInitialMinMaxBlockSizes(space, _box, borderPadding, _size.Block).Clamp(size);
        }

        var ownSpace = CreateSpace();
        ownSpace.IsMeasuring = _isMeasuring;
        ownSpace.SharesAnnotationSpace = false;
        var result = _box.Layout(ownSpace);
        if (!_isMeasuring)
        {
            _result = result;
        }

        return result.Fragment.GetSize(_direction).Block;
    }

    // Finds the place in the area, in the direction of the box.
    private void Place(
        ConstraintSpace space,
        OutOfFlowAxis inlineAxis,
        OutOfFlowAxis blockAxis,
        LogicalSize size,
        out AxisPlace inlinePlace,
        out AxisPlace blockPlace)
    {
        var percentageBase = space.MarginPercentageBase;
        var startSides = _containerDirection.ToLogical(LogicalSides.InlineStart | LogicalSides.BlockStart, _direction);
        var hasPositionArea = _position is { HasPositionArea: true };
        inlinePlace = inlineAxis.Place(
            size.Inline,
            ResolveMargin(_style.GetMarginInlineStart(_style), percentageBase),
            ResolveMargin(_style.GetMarginInlineEnd(_style), percentageBase),
            startSides.HasFlag(LogicalSides.InlineStart),
            !_isParallel,
            hasPositionArea);
        blockPlace = blockAxis.Place(
            size.Block,
            ResolveMargin(_style.GetMarginBlockStart(_style), percentageBase),
            ResolveMargin(_style.GetMarginBlockEnd(_style), percentageBase),
            startSides.HasFlag(LogicalSides.BlockStart),
            _isParallel,
            hasPositionArea);
    }

    // The space in the direction of the container
    private ConstraintSpace CreateAreaSpace(LogicalSize size)
    {
        var builder = new ConstraintSpaceBuilder(_container.Box.Style, _style, _box.Tree, true)
        {
            AvailableSize = size,
        };
        return builder.Build();
    }

    // The space in the direction of the box itself
    private ConstraintSpace CreateOwnSpace(LogicalSize availableSize, LogicalSize percentageSize, AutoSizeBehavior blockBehavior)
    {
        var builder = new ConstraintSpaceBuilder(_direction, true)
        {
            AvailableSize = availableSize,
            PercentageSize = percentageSize,
            BlockAutoBehavior = blockBehavior,
        };
        var space = builder.Build();
        space.IsOrthogonalRoot = !_isParallel;
        return space;
    }
}
