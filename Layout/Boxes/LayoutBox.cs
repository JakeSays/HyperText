// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Runtime.CompilerServices;
using HyperText.Css;
using HyperText.Css.Properties;
using HyperText.Css.Selectors;
using HyperText.Css.Values;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Anchors;
using HyperText.Layout.Columns;
using HyperText.Layout.Constraints;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Anchors;
using HyperText.Style.Values;

namespace HyperText.Layout.Boxes;

// A box with a layout of its own.
internal abstract class LayoutBox : LayoutContainer
{
    private readonly LayoutCache _cache = new();
    private bool? _createsFormattingContext;
    private bool? _containsClearance;

    private Scrollbars? _scrollbars;

    // The number of the layout that the scroll bars belong to
    private int _scrollbarLayoutNumber;

    // The number of the layout that needed the smallest or the largest width. The value is zero if
    // another scroll bar has made the widths outdated.
    private int _measuredLayoutNumber;

    public LayoutBoxKind Kind { get; }

    // The current scroll bars. With "overflow: auto", only the layout of the content shows whether
    // they are necessary.
    public Scrollbars Scrollbars => _scrollbars ??= ScrollbarRules.FindUsual(this);

    // How often scroll bars in the box have appeared or disappeared. Each time, the smallest and
    // the largest width of the box can be another one.
    public int ScrollbarChangeCount { get; private set; }

    // The style before the layout replaced the lengths that depend on anchors
    public ComputedStyle OriginalStyle { get; }

    // What the last search for a position beside an anchor found out, or null for all other boxes
    public AnchoredState? Anchored { get; set; }

    // The index of the texts in the box, or null if it does not have one of its own. It stays valid
    // as long as the box exists.
    public PageTextSection? TextSection { get; set; }

    // How independent the content of the box is. The style can contain more than this kind of box
    // supports.
    public Containment Containment { get; }

    // Whether nothing in the box can be mixed with something outside.
    public bool IsIsolated => (Containment & (Containment.Layout | Containment.Paint)) != Containment.None;

    public override bool ContainsFixedBoxes => IsIsolated
        || Style.HasTransform
        || (Style.HasFilter && !IsDocumentElement)
        || IsForeignObject
        || WillChange.ContainsContainment(Style);

    // Whether the box contains the HTML in an SVG image. Nothing in it relates to the page around
    // the image.
    public bool IsForeignObject => Source is SvgForeignObjectElement && PseudoElement is null;

    public override bool ContainsAbsoluteBoxes => Style.IsPositioned || ContainsFixedBoxes;

    // The items of a flexbox or grid and the parts of a formula cannot float.
    public override bool IsFloating => Style.IsFloating && !IsFlexOrGridItem && !IsFormulaPart;

    public override bool IsAbsolute => Style.IsAbsolute;

    // Everything in a ruby element is a part of the line, for example an image with "display:
    // table-cell". Parts of a table get a table around them there.
    public override bool IsInlineLevel => !IsFloatingOrAbsolute && (Style.Box.Display.IsInline || (Style.IsInRuby && !IsTablePart));

    public bool IsTablePart => Kind is LayoutBoxKind.TableCaption
        or LayoutBoxKind.TableColumnGroup
        or LayoutBoxKind.TableColumn
        or LayoutBoxKind.TableSection
        or LayoutBoxKind.TableRow
        or LayoutBoxKind.TableCell;

    public bool IsFlexOrGridItem => Parent is LayoutBox { Kind: LayoutBoxKind.Flex or LayoutBoxKind.Grid };

    // Whether a formula arranges the box beside its other parts. In a text element of a formula,
    // there are usual lines instead.
    public bool IsFormulaPart => Parent is LayoutFormula { IsTextual: false };

    // Whether the box is just there to separate lines from blocks.
    public bool IsAnonymousBlock => IsAnonymous && Kind is LayoutBoxKind.Block && Style.Box.Display == StyleDisplay.Block;

    public bool IsDocumentElement => Source is not null && Source == Tree.Document.DocumentElement && PseudoElement is null;

    public bool IsBody => Source is not null && Source == Tree.Document.Body && PseudoElement is null;

    // Whether the content can be larger than the box and moves within it. If the element stands for
    // the whole page, the window does this instead.
    public bool IsScrollContainer => Style.IsScrollContainer
        && !IsWindowScroller
        && Kind is not (LayoutBoxKind.TableSection or LayoutBoxKind.TableRow);

    public bool IsWindowScroller => Source is not null && Source == Tree.WindowScroller && PseudoElement is null;

    // The sides that the user can scroll to, if the box is the window or a scroll container. The
    // ends of the content are there, except for flexboxes in reverse order.
    public LogicalSides ScrollableSides
    {
        get
        {
            var canScroll = IsScrollContainer || (this == Tree.Root && !Tree.IsPrint);
            if (!canScroll)
            {
                return LogicalSides.None;
            }

            var isInlineReversed = false;
            var isBlockReversed = false;
            if (Kind is LayoutBoxKind.Flex)
            {
                var direction = Style.Flex.FlexDirection;
                var isColumn = direction is CssValueKeyword.Column or CssValueKeyword.ColumnReverse;
                var isWrapReversed = AnchorNames.Contains(Style.Flex.FlexWrap, CssValueKeyword.WrapReverse);
                isInlineReversed = direction is CssValueKeyword.RowReverse || (isColumn && isWrapReversed);
                isBlockReversed = direction is CssValueKeyword.ColumnReverse || (!isColumn && isWrapReversed);
            }

            var inlineSide = isInlineReversed
                ? LogicalSides.InlineStart
                : LogicalSides.InlineEnd;
            var blockSide = isBlockReversed
                ? LogicalSides.BlockStart
                : LogicalSides.BlockEnd;
            return inlineSide | blockSide;
        }
    }

    public bool CreatesFormattingContext => _createsFormattingContext ??= FindFormattingContext();

    // Whether the box interrupts the columns around it, if it is in their formatting context.
    public bool IsSpanner => Style.Column.ColumnSpan is CssValueKeyword.All && !IsFloatingOrAbsolute && !IsInlineLevel;

    // The same as before the layout, from the boxes around this one.
    public bool IsSpannerInColumns
    {
        get
        {
            if (!IsSpanner)
            {
                return false;
            }

            var ancestor = Parent;
            while (ancestor is LayoutInline or LayoutBlock { IsColumnContent: false, CreatesFormattingContext: false, IsMonolithic: false, ContainsFixedBoxes: false })
            {
                ancestor = ancestor.Parent;
            }

            return ancestor is LayoutBlock { IsColumnContent: true };
        }
    }

    // Whether something in the same formatting context inside the box has the property "clear".
    public bool ContainsClearance => _containsClearance ??= FindClearance(this);

    // Whether this is an image or a form field, whose size does not depend on the document around
    // it.
    public bool IsSemiReplaced => Kind is LayoutBoxKind.Replaced || IsFormField || (PseudoElement is null && Source is ImageElement);

    public bool IsFormField => PseudoElement is null && Source is ButtonElement or InputElement or SelectElement or TextAreaElement;

    // Whether the box is as wide as its container if the style does not define a width.
    public bool StretchesAutoSize => Kind is not (LayoutBoxKind.Table or LayoutBoxKind.Replaced) && !IsFormField;

    // Whether the box cannot break. It moves to the next page as a whole then, or hangs over the
    // end of its page. On the screen, a box that can scroll must not break either, because each
    // part would need its own scroll bar.
    public bool IsMonolithic => !CanBreak
        || IsSemiReplaced
        || (IsScrollContainer && !Tree.IsPrint)
        || PseudoElement is CssPseudoElement.ScrollMarkerGroup
        || Containment.HasFlag(Containment.Size)
        || (IsInlineLevel && !IsFlexOrGridItem)
        || (Parent is not null && Parent.Style.Text.WritingMode != Style.Text.WritingMode)
        || Style.HasLineClamp;

    // Whether content below the end of the box is not visible.
    public bool HidesBlockOverflow => Style.Direction.IsHorizontal
        ? Style.ClipsVertically && !IsWindowScroller
        : Style.ClipsHorizontally && !IsWindowScroller;

    // Whether the size of the box matters for content that hangs over its end, because of a clip or
    // a transform.
    public bool ShapesOverflow => !IsWindowScroller
        && Kind is LayoutBoxKind.Block or LayoutBoxKind.Flex or LayoutBoxKind.Grid
        && (Style.HasTransform || Style.HasClippedOverflow || Style.HasGroupEffect);

    // Whether the layout of this kind of box can end at the end of a page.
    protected virtual bool CanBreak => false;

    // The result of the last layout that was not only a measurement
    public LayoutResult? LastResult => _cache.FinalResult;

    // The same, but a measurement also counts as long as nothing else exists.
    public LayoutResult? LatestResult => _cache.LatestResult;

    // In old documents, the first margin in these boxes can disappear.
    public virtual bool IsQuirkyContainer => Tree.IsQuirksMode && (IsBody || Kind is LayoutBoxKind.TableCell);

    // In old documents, the page is at least as high as the window.
    public bool FillsWindow => Tree.IsQuirksMode && !IsFloatingOrAbsolute && !IsInlineLevel && (IsDocumentElement || IsBody);

    // Whether percentages in the box relate to the height of its container, because the box itself
    // does not have a height.
    public bool UsesParentPercentageBlockSize
    {
        get
        {
            if (Parent is LayoutFieldset fieldset && fieldset.Content == this && !Tree.IsQuirksMode)
            {
                return false;
            }

            if (IsAnonymous)
            {
                return Style.Box.Display is { Outside: CssValueKeyword.Block or CssValueKeyword.Inline, Inside: CssValueKeyword.Flow or CssValueKeyword.FlowRoot };
            }

            return Tree.IsQuirksMode
                && Style.LogicalHeight.IsAuto
                && !FillsWindow
                && !IsAbsolute
                && Kind is not LayoutBoxKind.Replaced
                    and not LayoutBoxKind.TableCell
                    and not LayoutBoxKind.Grid
                    and not LayoutBoxKind.Flex;
        }
    }

    protected LayoutBox(LayoutTree tree, Node? source, ComputedStyle style, LayoutBoxKind kind, CssPseudoElement? pseudoElement)
        : base(tree, source, style, pseudoElement)
    {
        OriginalStyle = style;
        Kind = kind;
        Containment = FindContainment(style, kind);
        if (pseudoElement is CssPseudoElement.ScrollMarkerGroup)
        {
            // The size does not depend on the scroll marks, because these come from content that
            // the layout can still change.
            Containment |= style.IsAbsolute
                ? Containment.Layout
                : Containment.Layout | Containment.Size;
        }
    }

    private static Containment FindContainment(ComputedStyle style, LayoutBoxKind kind)
    {
        var containment = style.Containment;
        return kind switch
        {
            LayoutBoxKind.TableColumnGroup or
            LayoutBoxKind.TableColumn or
            LayoutBoxKind.TableSection or
            LayoutBoxKind.TableRow => containment & Containment.Style,
            LayoutBoxKind.Table or
            LayoutBoxKind.TableCell => containment & ~Containment.Size,
            _ => containment,
        };
    }

    // Uses the style for a position that depends on anchors. Only sizes, distances, margins and
    // alignments can be different, so the content stays the same.
    public void ChangePosition(ComputedStyle style)
    {
        if (Style.HasSameValues(style))
        {
            return;
        }

        Style = style;
        _cache.Clear();
    }

    // The next layout starts with the usual scroll bars, as if the box were a new one.
    public void ResetScrollbars()
    {
        _scrollbars = null;
        InvalidateLayout();
    }

    // The next layout places the absolute boxes in this one again, and in all boxes around it.
    public void InvalidateLayout()
    {
        for (LayoutNode? node = this; node is not null; node = node.Parent)
        {
            if (node is LayoutBox box)
            {
                box._cache.Clear();
            }
        }
    }

    // The boxes around this one need another layout, because this one is not final yet.
    public void InvalidateContainers()
    {
        for (var node = Parent; node is not null; node = node.Parent)
        {
            (node as LayoutBox)?._cache.ForgetResults();
        }
    }

    // The input is only necessary if the page can end in the box.
    public LayoutResult Layout(ConstraintSpace space, BreakInput input = default)
    {
        Tree.CheckCancellation();
        if (space.Fragmentainer is not null && IsMonolithic)
        {
            space = space.Clone();
            space.Fragmentainer = null;
        }

        BoxGeometry? geometry = null;
        var isInvolved = BoxBreaks.IsInvolved(space, input.Token);
        var cachedResult = isInvolved
            ? _cache.FindPart(this, space, input, ref geometry)
            : _cache.Find(this, space, ref geometry);
        if (cachedResult is not null)
        {
            return cachedResult;
        }

        if (!isInvolved && Tree.DistantBoxes.Contains(this) && _cache.FindOutdated(this, space) is { } outdatedResult)
        {
            Tree.DistantBoxes.AddOutdatedBox(this);
            return outdatedResult;
        }

        if (_scrollbarLayoutNumber != Tree.LayoutNumber && IsScrollContainer)
        {
            // An updated page has to look like a new one, so the scroll bars of the last page must
            // not have an influence.
            _scrollbarLayoutNumber = Tree.LayoutNumber;
            var usualScrollbars = ScrollbarRules.FindUsual(this);
            geometry = usualScrollbars == Scrollbars
                ? geometry
                : null;
            ChangeScrollbars(usualScrollbars);
        }

        geometry ??= BoxSizes.ComputeInitialGeometry(space, this, false, input.Token is { IsBreakInside: true });
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return LayoutEmpty(space, geometry.Value);
        }

        var scrollbars = Scrollbars;
        var scrollbarChangeCount = ScrollbarChangeCount;
        var isMeasured = _measuredLayoutNumber == Tree.LayoutNumber;
        var result = LayoutOnce(space, geometry.Value, input, isInvolved);
        if (input.Token is { IsBreakInside: true })
        {
            return result;
        }

        // The width can depend on the scroll bars in the box. As in Chrome, tables only know this
        // if something has measured them before.
        var hasNewScrollbars = Scrollbars != scrollbars;
        var isWidthOutdated = isMeasured && ScrollbarChangeCount != scrollbarChangeCount;
        if (!hasNewScrollbars && isWidthOutdated)
        {
            hasNewScrollbars = BoxSizes.ComputeInitialGeometry(space, this).BorderBoxSize.Inline != geometry.Value.BorderBoxSize.Inline;
        }

        return hasNewScrollbars
            ? LayoutWithNewScrollbars(space, input, isInvolved, scrollbars)
            : result;
    }

    private LayoutResult LayoutOnce(ConstraintSpace space, BoxGeometry geometry, BreakInput input, bool isInvolved)
    {
        var result = isInvolved
            ? LayoutPart(space, geometry, input)
            : Layout(space, geometry, input);
        if (result.Status is not LayoutStatus.Success)
        {
            return result;
        }

        UpdateScrollbars(result.Box);
        if (isInvolved)
        {
            _cache.AddPart(result, input.Token);
        }
        else
        {
            _cache.Add(result);
        }

        return result;
    }

    // Repeats the layout, because there is less or more room for the content. Each scroll bar can
    // only appear once, so the repetitions always end.
    private LayoutResult LayoutWithNewScrollbars(ConstraintSpace space, BreakInput input, bool isInvolved, Scrollbars previousScrollbars)
    {
        // Deeply nested boxes would need too much time if a measurement tried everything.
        var finalScrollbars = space.IsOwnMeasurement
            ? Scrollbars.Both
            : Scrollbars.None;
        LayoutResult result;
        do
        {
            finalScrollbars |= Scrollbars & ~previousScrollbars;
            previousScrollbars = Scrollbars;
            var isFrozen = Tree.ScrollbarFreezer.Start(this, finalScrollbars);
            try
            {
                _cache.Clear();
                result = LayoutOnce(space, BoxSizes.ComputeInitialGeometry(space, this), input, isInvolved);
            }
            finally
            {
                if (isFrozen)
                {
                    Tree.ScrollbarFreezer.End();
                }
            }
        }
        while (Scrollbars != previousScrollbars);

        return result;
    }

    private void UpdateScrollbars(BoxFragment fragment)
    {
        if (!IsScrollContainer)
        {
            return;
        }

        var isHorizontalFrozen = Tree.ScrollbarFreezer.IsFrozen(this, Scrollbars.Horizontal);
        var isVerticalFrozen = Tree.ScrollbarFreezer.IsFrozen(this, Scrollbars.Vertical);
        var scrollbars = ScrollbarRules.FindNecessary(this, fragment, !isHorizontalFrozen && !isVerticalFrozen);
        var changes = scrollbars ^ Scrollbars;
        var canChange = (changes.HasFlag(Scrollbars.Horizontal) && !isHorizontalFrozen) || (changes.HasFlag(Scrollbars.Vertical) && !isVerticalFrozen);
        if (canChange)
        {
            ChangeScrollbars(scrollbars);
        }
    }

    // The earlier results of the box had another room for the content, and the widths of all boxes
    // around it can depend on the scroll bars.
    private void ChangeScrollbars(Scrollbars scrollbars)
    {
        if (scrollbars == Scrollbars)
        {
            return;
        }

        // Only a scroll bar beside the lines makes the box wider.
        var sideScrollbar = Style.Direction.IsHorizontal
            ? Scrollbars.Vertical
            : Scrollbars.Horizontal;
        var hasNewWidth = (scrollbars ^ Scrollbars).HasFlag(sideScrollbar);
        _scrollbars = scrollbars;
        Tree.ChangedScrollbarBoxes.Add(this);
        _cache.Clear();
        if (!hasNewWidth)
        {
            return;
        }

        LayoutNode? node = this;
        while (node is not null)
        {
            if (node is LayoutBox box)
            {
                box._cache.ForgetSizes();
                box.ScrollbarChangeCount++;
                box._measuredLayoutNumber = 0;
            }

            // An absolute box does not matter for the width of the boxes around it.
            node = node.IsAbsolute
                ? null
                : node.Parent;
        }
    }

    // Lays out a page or column. The box is that of the window or that around the content of all
    // columns, and its content continues where the last page or column ended.
    public LayoutResult LayoutPage(ConstraintSpace space, BlockBreakToken? token, SpannerPath? spannerPath = null)
    {
        return LayoutPart(space, BoxSizes.ComputeInitialGeometry(space, this), new BreakInput(token, null, null, spannerPath));
    }

    // The last fragment that the box had after a break, or its first one if the token is null
    public LayoutResult? FindLastPart(BlockBreakToken? token)
    {
        return _cache.FindLastPart(token);
    }

    // The fragments of the box on all pages, or nothing if the box cannot break
    public ReadOnlySpan<LayoutResult> GetParts()
    {
        return _cache.GetParts();
    }

    // The fragment with the end of the box, after the layout of the last one. Its content can
    // continue on further pages.
    public BoxFragment GetEndPart()
    {
        return _cache.GetEndPart();
    }

    // The height of all fragments together, after the layout of the last one.
    public LayoutUnit GetTotalBlockSize(CssWritingDirection direction)
    {
        return _cache.GetTotalBlockSize(direction);
    }

    // Measures the smallest and the largest useful width. The direction is that of the container.
    public MinMaxSizesResult ComputeMinMaxSizes(
        CssWritingDirection containerDirection,
        ContentSizeKind kind,
        ConstraintSpace space,
        LayoutUnit floatLeftSize = default,
        LayoutUnit floatRightSize = default)
    {
        if (!containerDirection.IsParallelTo(Style.Direction))
        {
            // The width of a box with vertical lines depends on its layout.
            var size = Layout(space).Fragment.GetSize(containerDirection).Inline;
            var width = Style.LogicalWidth;
            var dependsOnBlockConstraints = width.HasAuto
                || width.HasPercentageOrStretch
                || Style.LogicalMinWidth.HasPercentageOrStretch
                || Style.LogicalMaxWidth.HasPercentageOrStretch;
            return new MinMaxSizesResult(new MinMaxSizes(size), dependsOnBlockConstraints);
        }

        _measuredLayoutNumber = Tree.LayoutNumber;
        var dependsOnBlockSize = Style.LogicalHeight.HasPercentageOrStretch
            || Style.LogicalMinHeight.HasPercentageOrStretch
            || Style.LogicalMaxHeight.HasPercentageOrStretch
            || (Style.LogicalHeight.HasAuto && space.IsBlockStretched);
        var geometry = BoxSizes.ComputeInitialGeometry(space, this, true);
        if (Kind is LayoutBoxKind.Replaced)
        {
            return new MinMaxSizesResult(new MinMaxSizes(geometry.BorderBoxSize.Inline), dependsOnBlockSize);
        }

        var ratio = Style.LogicalAspectRatio;
        var blockSize = geometry.BorderBoxSize.Block;
        if (ratio is not null && kind is ContentSizeKind.Content && !blockSize.IsIndefinite)
        {
            var size = AspectRatioSizes.GetInlineSize(geometry.BorderPadding, ratio.Value, Style.IsBorderBoxForAspectRatio, blockSize);
            return new MinMaxSizesResult(new MinMaxSizes(size), dependsOnBlockSize, true);
        }

        var canUseCache = floatLeftSize.IsZero && floatRightSize.IsZero && space.GridSubtree is null && CanCacheSizes();
        var usesParentSize = blockSize.IsIndefinite && UsesParentPercentageBlockSize;
        var result = canUseCache
            ? _cache.FindSizes(blockSize, usesParentSize, space)
            : null;
        if (result is null)
        {
            result = RuntimeHelpers.TryEnsureSufficientExecutionStack()
                ? MeasureContent(space, geometry, floatLeftSize, floatRightSize)
                : new MinMaxSizesResult(new MinMaxSizes(geometry.Edges.InlineSum));
            if (FindContentMinimum(geometry.Edges) is { } minimum)
            {
                result = new MinMaxSizesResult(new MinMaxSizes(minimum, result.Value.Sizes.Maximum), result.Value.DependsOnBlockConstraints);
            }

            if (canUseCache)
            {
                _cache.AddSizes(blockSize, space, result.Value);
            }
        }

        if (ratio is not null && blockSize.IsIndefinite)
        {
            // The limits of the height also limit the width.
            var limits = BoxSizes.ComputeTransferredInlineSizes(space, this, geometry.BorderPadding);
            var sizes = result.Value.Sizes;
            result = new MinMaxSizesResult(new MinMaxSizes(limits.Clamp(sizes.Minimum), limits.Clamp(sizes.Maximum)), result.Value.DependsOnBlockConstraints);
        }

        // The height of the container only matters if that of the box depends on it, and also has
        // an effect on the content or the width.
        var dependsOnConstraints = (dependsOnBlockSize || UsesParentPercentageBlockSize)
            && (result.Value.DependsOnBlockConstraints || ratio is not null);
        return new MinMaxSizesResult(result.Value.Sizes, dependsOnConstraints);
    }

    // The width that the properties "contain-intrinsic-width" and "contain-intrinsic-height" define
    // for the content. The result is indefinite if they do not matter.
    public LayoutUnit FindStyledContentInlineSize()
    {
        return Containment.HasFlag(Containment.InlineSize)
            ? FindContentSize(Style.Direction.IsHorizontal)
            : LayoutUnit.Indefinite;
    }

    public LayoutUnit FindStyledContentBlockSize()
    {
        return Containment.HasFlag(Containment.BlockSize)
            ? FindContentSize(!Style.Direction.IsHorizontal)
            : LayoutUnit.Indefinite;
    }

    // The size of the content of a form field. The result is indefinite for all other boxes.
    public virtual LayoutUnit FindDefaultContentInlineSize()
    {
        return LayoutUnit.Indefinite;
    }

    public virtual LayoutUnit FindDefaultContentBlockSize(bool hasChildSizes)
    {
        return LayoutUnit.Indefinite;
    }

    // Only boxes that can break need the input.
    protected abstract LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input);

    protected abstract MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize);

    // Whether the width of the content always is the same. Percentages can lead to another one each
    // time.
    protected virtual bool CanCacheSizes()
    {
        return !Style.Edge.PaddingTop.HasPercentage
            && !Style.Edge.PaddingRight.HasPercentage
            && !Style.Edge.PaddingBottom.HasPercentage
            && !Style.Edge.PaddingLeft.HasPercentage;
    }

    protected virtual bool FindFormattingContext()
    {
        return true;
    }

    // A box from the last tree can get another container, for example a block instead of a flexbox.
    public void ForgetContainer()
    {
        _createsFormattingContext = null;
        _containsClearance = null;
    }

    // Lays out the part of the box that fits on the page. If the page ends at a bad place, the
    // layout starts again and ends earlier.
    private LayoutResult LayoutPart(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        while (true)
        {
            var result = Layout(space, geometry, input);
            switch (result.Status)
            {
                case LayoutStatus.NeedsEarlierBreak when input.EarlyBreak is null:
                    // The repetition breaks before the end of the column, so it does not find out
                    // how much space is missing.
                    input = new BreakInput(input.Token, result.Breaks!.EarlyBreak, input.PageName, input.SpannerPath, result.SpaceShortage);
                    break;
                case LayoutStatus.NeedsEarlierBreak:
                case LayoutStatus.DisablesFragmentation:
                    // The earlier place should always be good enough. Otherwise, the box hangs over
                    // the end of the page.
                    space = space.CloneWithoutFragmentation();
                    input = new BreakInput(input.Token, null, result.Breaks!.PageName);
                    break;
                case LayoutStatus.Success:
                case LayoutStatus.BlockOffsetResolved:
                case LayoutStatus.OutOfSpace:
                    return result;
                default:
                    throw new InvalidOperationException($"The status {result.Status} is not defined.");
            }
        }
    }

    private static bool FindClearance(LayoutContainer container)
    {
        foreach (var child in container.Children)
        {
            var hasClearance = child.Style.Box.Clear is not CssValueKeyword.None || child switch
            {
                LayoutBox box => !box.CreatesFormattingContext && box.ContainsClearance,
                LayoutInline inline => FindClearance(inline),
                _ => false,
            };
            if (hasClearance)
            {
                return true;
            }
        }

        return false;
    }

    // A form field with a width in percent can become as narrow as its container.
    private LayoutUnit? FindContentMinimum(BoxStrut edges)
    {
        return !FindDefaultContentInlineSize().IsIndefinite && Style.LogicalWidth.HasPercentage
            ? edges.InlineSum
            : null;
    }

    // The word "auto" before the size stands for the last size of the content, but the content
    // never is missing here.
    private LayoutUnit FindContentSize(bool isWidth)
    {
        var value = isWidth
            ? Style.Box.ContainIntrinsicWidth
            : Style.Box.ContainIntrinsicHeight;
        if (value is CssListValue { Values: [_, var size] })
        {
            value = size;
        }

        return value is CssKeywordValue
            ? LayoutUnit.Indefinite
            : StyleLength.Create(value).ToLayoutUnit(LayoutUnit.Zero);
    }

    // Stops at this box, because its content is nested too deeply.
    private LayoutResult LayoutEmpty(ConstraintSpace space, BoxGeometry geometry)
    {
        var builder = new BoxFragmentBuilder(this, space, geometry)
        {
            BlockOffset = space.ExpectedBlockOffset,
            LineOffset = space.FlowOffset.Line,
            ExclusionSpace = space.ExclusionSpace,
        };
        var blockSize = BoxSizes.ComputeBlockSize(space, this, geometry.BorderPadding, geometry.Edges.BlockSum, geometry.BorderBoxSize.Inline);
        builder.Size = new LogicalSize(geometry.BorderBoxSize.Inline, blockSize);
        return builder.Build();
    }
}
