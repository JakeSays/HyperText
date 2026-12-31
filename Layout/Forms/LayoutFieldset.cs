// Copyright 2018 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using HyperText.Css;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Fragmentation;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Forms;

// A group of form fields. The box itself only consists of the border and the title in it.
// Everything else, even the padding, belongs to an anonymous box inside.
internal sealed class LayoutFieldset : LayoutBlock
{
    // The title in the upper border, which is a "legend" element
    public LayoutBox? Legend { get; private set; }

    public LayoutBlock Content { get; }

    public LayoutFieldset(LayoutTree tree, Element source, ComputedStyle style)
        : base(tree, source, tree.Styles.CreateFieldset(style))
    {
        HasInlineChildren = false;
        Content = new LayoutBlock(tree, null, tree.Styles.CreateFieldsetContent(style), FindContentKind(style.Box.Display));
        Append(Content);
    }

    private static LayoutBoxKind FindContentKind(StyleDisplay display)
    {
        if (display.Inside is CssValueKeyword.Flex)
        {
            return LayoutBoxKind.Flex;
        }

        return display.Inside is CssValueKeyword.Grid
            ? LayoutBoxKind.Grid
            : LayoutBoxKind.Block;
    }

    // The box that scrolls or has columns if an element has such a style. The result is null if the
    // node is not a box.
    public static LayoutBox? FindContentBox(LayoutNode node)
    {
        return node is LayoutFieldset fieldset
            ? fieldset.Content
            : node as LayoutBox;
    }

    // The first "legend" element counts, if it is a normal box.
    public bool AcceptsLegend(LayoutNode node)
    {
        return Legend is null
            && node is LayoutBox { Source: HtmlElement { Tag: HtmlTag.Legend }, PseudoElement: null, IsFloatingOrAbsolute: false };
    }

    public void SetLegend(LayoutBox legend)
    {
        Legend = legend;
        Children.Insert(0, legend);
        legend.Parent = this;
    }

    protected override LayoutResult Layout(ConstraintSpace space, BoxGeometry geometry, BreakInput input)
    {
        return new FieldsetLayoutAlgorithm(this, space, geometry, input).Layout();
    }

    protected override MinMaxSizesResult MeasureContent(
        ConstraintSpace space,
        BoxGeometry geometry,
        LayoutUnit floatLeftSize,
        LayoutUnit floatRightSize)
    {
        return new FieldsetLayoutAlgorithm(this, space, geometry, default).ComputeMinMaxSizes();
    }

    protected override bool FindFormattingContext()
    {
        return true;
    }
}
