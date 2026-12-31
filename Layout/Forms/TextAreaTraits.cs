// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Styles;

namespace HyperText.Layout.Forms;

// The size of a field with several lines of text, which has room for a certain number of lines and
// characters.
internal sealed class TextAreaTraits : FieldTraits
{
    private readonly int _columnCount;
    private readonly int _rowCount;

    // The box with the text
    public LayoutBlock? Editor { get; set; }

    public TextAreaTraits(int columnCount, int rowCount)
    {
        _columnCount = columnCount;
        _rowCount = rowCount;
    }

    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        if (box.Style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        var size = LayoutUnit.FromPixels(MathF.Ceiling(CharacterWidths.GetAverage(box.Tree.Fonts, box.Style) * _columnCount));
        return box.Style.HasBlockScrollbar
            ? size + ScrollbarRules.FindUsualThickness(box)
            : size;
    }

    public override LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        if (box.Style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        // A horizontal scroll bar only counts if it is always there.
        var size = (Editor ?? box).FindLineHeight() * _rowCount;
        var overflow = box.Style.Direction.IsHorizontal
            ? box.Style.Box.OverflowX
            : box.Style.Box.OverflowY;
        return overflow is CssValueKeyword.Scroll
            ? size + ScrollbarRules.FindUsualThickness(box)
            : size;
    }
}
