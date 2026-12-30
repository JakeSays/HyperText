// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Blocks;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Forms;

// The size of a field with one line of text, which has room for a certain number of characters.
internal sealed class TextFieldTraits : FieldTraits
{
    private readonly int _characterCount;

    // The box with the text, or null if the document hides it.
    public LayoutBlock? Editor { get; set; }

    // The two small arrows of a number field, if the number of characters does not count them.
    public ComputedStyle? ArrowStyle { get; set; }

    public TextFieldTraits(int characterCount)
    {
        _characterCount = characterCount;
        Alignment = ContentAlignment.UnsafeCenter;
    }

    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        if (box.Style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        var fonts = box.Tree.Fonts;
        var width = CharacterWidths.GetAverage(fonts, box.Style) * _characterCount;
        width += CharacterWidths.GetExcess(fonts, box.Style);
        var size = LayoutUnit.FromPixels(MathF.Ceiling(width));
        if (ArrowStyle is { LogicalWidth: { IsPixels: true } arrowWidth })
        {
            var edges = BoxEdges.ComputeBorders(ArrowStyle) + BoxEdges.ComputePadding(ArrowStyle, LayoutUnit.Zero);
            size += edges.InlineSum + LayoutUnit.FromPixels(arrowWidth.Number);
        }

        return size;
    }

    public override LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        return box.Style.Rare.FieldSizing is CssValueKeyword.Fixed
            ? (Editor ?? box).FindLineHeight()
            : LayoutUnit.Indefinite;
    }
}
