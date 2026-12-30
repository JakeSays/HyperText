// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Constraints;
using HyperText.Layout.Geometry;
using HyperText.Layout.Sizing;

namespace HyperText.Layout.Forms;

// The width of a field for files, which has room for a button and the name of a file.
internal sealed class FileFieldTraits : FieldTraits
{
    private const int CharacterCount = 34;
    private const string Digit = "0";

    // This has to be the margin of the button in the style sheet.
    private const float ButtonSpace = 4;

    private readonly string _emptyText;

    public LayoutBox? Button { get; set; }

    public FileFieldTraits(string emptyText)
    {
        _emptyText = emptyText;
    }

    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        var style = box.Style;
        if (style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        var fonts = box.Tree.Fonts;
        var minimumWidth = CharacterWidths.Measure(fonts, style, Digit) * CharacterCount;
        var width = CharacterWidths.Measure(fonts, style, _emptyText);
        if (Button is not null)
        {
            var space = new ConstraintSpaceBuilder(Button.Style.Direction, true) { AvailableSize = LogicalSize.Indefinite }.Build();
            var buttonSizes = Button.ComputeMinMaxSizes(Button.Style.Direction, ContentSizeKind.Intrinsic, space).Sizes;
            width += buttonSizes.Maximum.ToSingle() + (ButtonSpace * style.EffectiveZoom);
        }

        return LayoutUnit.FromPixels(MathF.Ceiling(MathF.Max(minimumWidth, width)));
    }
}
