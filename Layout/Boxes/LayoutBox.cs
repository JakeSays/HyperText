// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Runtime.CompilerServices;
using Std.Html.Css;
using Std.Html.Css.Properties;
using Std.Html.Css.Selectors;
using Std.Html.Dom;
using Std.Html.Dom.Elements;
using Std.Html.Layout.Constraints;
using Std.Html.Layout.Forms;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Sizing;
using Std.Html.Layout.Styles;
using Std.Html.Style;
using Std.Html.Style.Values;

namespace Std.Html.Layout.Boxes;

// A box with a layout of its own.
internal abstract class LayoutBox : LayoutContainer
{
    private readonly LayoutCache _cache = new();
    private bool? _createsFormattingContext;
    private bool? _containsClearance;

    public LayoutBoxKind Kind { get; }

    // The items of a flexbox or grid cannot float.
    public override bool IsFloating => Style.IsFloating && !IsFlexOrGridItem;

    public override bool IsAbsolute => Style.IsAbsolute;

    public override bool IsInlineLevel => Style.Box.Display.IsInline && !IsFloatingOrAbsolute;

    public bool IsFlexOrGridItem => Parent is LayoutBox { Kind: LayoutBoxKind.Flex or LayoutBoxKind.Grid };

    public bool IsTablePart => Kind is
        LayoutBoxKind.TableCaption or
        LayoutBoxKind.TableColumnGroup or
        LayoutBoxKind.TableColumn or
        LayoutBoxKind.TableSection or
        LayoutBoxKind.TableRow or
        LayoutBoxKind.TableCell;

    // Whether the box is just there to separate lines from blocks.
    public bool IsAnonymousBlock => IsAnonymous && Kind is LayoutBoxKind.Block && Style.Box.Display == StyleDisplay.Block;

    public bool IsDocumentElement => Source is not null && Source == Tree.Document.DocumentElement && PseudoElement is null;

    public bool IsBody => Source is not null && Source == Tree.Document.Body && PseudoElement is null;

    // Whether the content can be larger than the box and moves within it. If the element stands for the whole page, the window
    // does this instead.
    public bool IsScrollContainer => Style.IsScrollContainer && !IsWindowScroller;

    public bool IsWindowScroller => Source is not null && Source == Tree.WindowScroller && PseudoElement is null;

    public bool CreatesFormattingContext => _createsFormattingContext ??= FindFormattingContext();

    // Whether something in the same formatting context inside of the box has the property "clear".
    public bool ContainsClearance => _containsClearance ??= FindClearance(this);

    // Whether this is an image or a form field, whose size does not depend on the document around it.
    public bool IsSemiReplaced => Kind is LayoutBoxKind.Replaced || IsFormField || (PseudoElement is null && Source is ImageElement);

    public bool IsFormField => PseudoElement is null && Source is ButtonElement or InputElement or SelectElement or TextAreaElement;

    // Whether the box is as wide as its container if the style does not define a width.
    public bool StretchesAutoSize => Kind is not (LayoutBoxKind.Table or LayoutBoxKind.Replaced) && !IsFormField;

    // The result of the last layout that was not only a measurement
    public LayoutResult? LastResult => _cache.FinalResult;

    // The same, but a measurement also counts as long as nothing else exists.
    public LayoutResult? LatestResult => _cache.LatestResult;

    // In old documents, the first margin in these boxes can disappear.
    public bool IsQuirkyContainer => Tree.IsQuirksMode && (IsBody || Kind is LayoutBoxKind.TableCell);

    // In old documents, the page is at least as high as the window.
    public bool FillsWindow => Tree.IsQuirksMode && !IsFloatingOrAbsolute && !IsInlineLevel && (IsDocumentElement || IsBody);

    // Whether percentages in the box relate to the height of its container, because the box itself does not have a height.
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
        Kind = kind;
    }

    public LayoutResult Layout(ConstraintSpace space)
    {
        Tree.CancellationToken.ThrowIfCancellationRequested();
        BoxGeometry? geometry = null;
        if (_cache.Find(this, space, ref geometry) is { } cachedResult)
        {
            return cachedResult;
        }

        geometry ??= BoxSizes.ComputeInitialGeometry(space, this);
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            return LayoutEmpty(space, geometry.Value);
        }

        var result = Layout(space, geometry.Value);
        if (result.Status is LayoutStatus.Success)
        {
            _cache.Add(result);
        }

        return result;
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
                : new MinMaxSizesResult(new MinMaxSizes(geometry.BorderPadding.InlineSum));
            if (FindContentMinimum(geometry.BorderPadding) is { } minimum)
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

        // The height of the container only matters if that of the box depends on it, and also has an effect on the content or the width.
        var dependsOnConstraints = (dependsOnBlockSize || UsesParentPercentageBlockSize)
            && (result.Value.DependsOnBlockConstraints || ratio is not null);
        return new MinMaxSizesResult(result.Value.Sizes, dependsOnConstraints);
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

    protected abstract LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry);

    protected abstract MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize);

    // Whether the width of the content always is the same. Percentages can lead to another one each time.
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
    private LayoutUnit? FindContentMinimum(BoxStrut borderPadding)
    {
        return !FindDefaultContentInlineSize().IsIndefinite && Style.LogicalWidth.HasPercentage
            ? borderPadding.InlineSum
            : null;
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
        var blockSize = BoxSizes.ComputeBlockSize(space, this, geometry.BorderPadding, geometry.BorderPadding.BlockSum, geometry.BorderBoxSize.Inline);
        builder.Size = new LogicalSize(geometry.BorderBoxSize.Inline, blockSize);
        return builder.Build();
    }
}
