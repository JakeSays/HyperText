// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using Std.Html.Css.Colors;
using Std.Html.Painting.Display;

namespace Std.Html.Painting.Forms;

// The colors of the theme for form fields, for a light and for a dark design. A disabled field has other ones.
internal sealed class ControlColors
{
    private static readonly ControlColors Light = new()
    {
        Accent = Create(0xFF0075FF),
        Border = Create(0xFF767676),
        ButtonBorder = Create(0xFF767676),
        ButtonFill = Create(0xFFEFEFEF),
        Background = Create(0xFFFFFFFF),
        Fill = Create(0xFFEFEFEF),
        SliderAccent = Create(0xFF0075FF),
        SliderBorder = Create(0x80767676),
        UsualBackground = Create(0xFFFFFFFF),
        UsualFill = Create(0xFFEFEFEF),
        Symbol = Create(0xFF000000),
    };

    private static readonly ControlColors LightDisabled = new()
    {
        Accent = Create(0x4D767676),
        Border = Create(0x4D767676),
        ButtonBorder = Create(0x4D767676),
        ButtonFill = Create(0x4DEFEFEF),
        Background = Create(0x99FFFFFF),
        Fill = Create(0x4DEFEFEF),
        SliderAccent = Create(0xFFCBCBCB),
        SliderBorder = Create(0x80767676),
        LowestLayer = Create(0x33A9A9A9),
        UsualBackground = Create(0xFFFFFFFF),
        UsualFill = Create(0xFFEFEFEF),
        Symbol = Create(0xFF000000),
    };

    private static readonly ControlColors Dark = new()
    {
        Accent = Create(0xFF99C8FF),
        Border = Create(0xFF858585),
        ButtonBorder = Create(0xFF6B6B6B),
        ButtonFill = Create(0xFF6B6B6B),
        Background = Create(0xFF3B3B3B),
        Fill = Create(0xFF3B3B3B),
        SliderAccent = Create(0xFF99C8FF),
        SliderBorder = Create(0xFF858585),
        UsualBackground = Create(0xFF3B3B3B),
        UsualFill = Create(0xFF3B3B3B),
        Symbol = Create(0xFFFFFFFF),
    };

    private static readonly ControlColors DarkDisabled = new()
    {
        Accent = Create(0xFF757575),
        Border = Create(0xFF626262),
        ButtonBorder = Create(0xFF363636),
        ButtonFill = Create(0xFF363636),
        Background = Create(0xFF3B3B3B),
        Fill = Create(0xFF363636),
        SliderAccent = Create(0xFF757575),
        SliderBorder = Create(0xFF858585),
        LowestLayer = Create(0xFF3B3B3B),
        UsualBackground = Create(0xFF3B3B3B),
        UsualFill = Create(0xFF3B3B3B),
        Symbol = Create(0xFFFFFFFF),
    };

    // The color of a selected check box
    public PaintColor Accent { get; private set; }

    public PaintColor Border { get; private set; }

    public PaintColor ButtonBorder { get; private set; }

    public PaintColor ButtonFill { get; private set; }

    // The inside of a text field and of a check box, and the mark in a selected one
    public PaintColor Background { get; private set; }

    // The empty part of a bar or a slider
    public PaintColor Fill { get; private set; }

    public PaintColor SliderAccent { get; private set; }

    public PaintColor SliderBorder { get; private set; }

    // Something that is only below disabled fields, because their other colors are transparent
    public PaintColor? LowestLayer { get; private set; }

    // The colors that an accent color of the document has to differ from
    public PaintColor UsualBackground { get; private set; }

    public PaintColor UsualFill { get; private set; }

    // The symbols beside dates
    public PaintColor Symbol { get; private set; }

    public static ControlColors Find(bool isDark, bool isDisabled)
    {
        if (isDark)
        {
            return isDisabled
                ? DarkDisabled
                : Dark;
        }

        return isDisabled
            ? LightDisabled
            : Light;
    }

    private static PaintColor Create(uint color)
    {
        return PaintColor.Create(CssColor.CreateFromBytes(color));
    }
}
