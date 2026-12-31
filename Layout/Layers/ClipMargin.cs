// Copyright 2022 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Dom.Elements;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Layers;

// How far the content of a box is visible outside of it, from the property "overflow-clip-margin"
internal static class ClipMargin
{
    // The distances from the inside of the border, or null if the property does not have an effect.
    // They are negative if the content already ends before the border.
    public static PhysicalStrut? Find(BoxFragment box)
    {
        var style = box.Style;
        if (!Applies(box, style) || FindMargin(style, out var edge) is not { } margin)
        {
            return null;
        }

        switch (edge)
        {
            case CssValueKeyword.BorderBox:
                return Add(box.Borders, margin);
            case CssValueKeyword.PaddingBox:
                return margin.IsZero
                    ? null
                    : Add(default, margin);
            case CssValueKeyword.ContentBox:
                var padding = box.Padding;
                return Add(new PhysicalStrut(-padding.Top, -padding.Right, -padding.Bottom, -padding.Left), margin);
            default:
                throw new InvalidOperationException("The property \"overflow-clip-margin\" does not support this box.");
        }
    }

    // Whether a picture ends at the inside of the padding, which is the usual case.
    public static bool EndsAtContent(BoxFragment box)
    {
        var style = box.Style;
        return !RespectsOverflow(box.Node)
            || (style.ClipsHorizontally
                && style.ClipsVertically
                && FindMargin(style, out var edge) is { IsZero: true }
                && edge is CssValueKeyword.ContentBox);
    }

    private static bool Applies(BoxFragment box, ComputedStyle style)
    {
        var overflowX = style.Box.OverflowX;
        var overflowY = style.Box.OverflowY;
        var containsPaint = box.Node is LayoutBox layoutBox && layoutBox.Containment.HasFlag(Containment.Paint);
        if (box.Node is LayoutReplaced)
        {
            // Nobody can scroll in a picture, so all other words have the same effect as "clip".
            var isClipped = overflowX is not CssValueKeyword.Visible && overflowY is not CssValueKeyword.Visible;
            return (isClipped || containsPaint) && RespectsOverflow(box.Node);
        }

        return !style.IsScrollContainer && (containsPaint || (overflowX is CssValueKeyword.Clip && overflowY is CssValueKeyword.Clip));
    }

    // Most pictures can be larger than their box, but not those of form fields and generated
    // content.
    private static bool RespectsOverflow(LayoutNode node)
    {
        return node is not LayoutReplaced
            || (node.PseudoElement is null && node.Source is ImageElement or VideoElement or CanvasElement or SvgRootElement);
    }

    private static LayoutUnit? FindMargin(ComputedStyle style, out CssValueKeyword edge)
    {
        edge = CssValueKeyword.PaddingBox;
        switch (style.Scroll.OverflowClipMargin)
        {
            case CssKeywordValue { Keyword: CssValueKeyword.Initial }:
                return LayoutUnit.Zero;
            case CssKeywordValue box:
                edge = box.Keyword;
                return LayoutUnit.Zero;
            case CssListValue { Values: [CssKeywordValue box, var length] }:
                edge = box.Keyword;
                return ToLayoutUnit(length);
            case var length:
                return ToLayoutUnit(length);
        }
    }

    private static LayoutUnit ToLayoutUnit(CssValue length)
    {
        return StyleLength.Create(length).ToLayoutUnit(LayoutUnit.Zero);
    }

    private static PhysicalStrut Add(PhysicalStrut strut, LayoutUnit margin)
    {
        return new PhysicalStrut(strut.Top + margin, strut.Right + margin, strut.Bottom + margin, strut.Left + margin);
    }
}
