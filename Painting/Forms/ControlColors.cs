// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css.Colors;
using HyperText.Painting.Display;

namespace HyperText.Painting.Forms;

// The colors of the theme for form fields, for a light and for a dark design and for each state
internal sealed class ControlColors
{
    // How much the lightness of an accent color changes while the mouse is at the field, about as
    // much as that of the usual accent color
    private const float LightnessStep = 0.11f;

    // The colors of the image that Chrome uses. They have to be above the fields that contain them.
    private static readonly ImmutableArray<GradientStop> BlueMark =
        [new(0.1f, Create(0xFF4180C6)), new(0.5f, Create(0xFF3C62A8)), new(0.9f, Create(0xFF214174))];

    private static readonly ImmutableArray<GradientStop> PressedBlueMark =
        [new(0.1f, Create(0xFF3567A3)), new(0.5f, Create(0xFF314F8A)), new(0.9f, Create(0xFF1B345F))];

    private static readonly ImmutableArray<GradientStop> WhiteMark = [new(0, Create(0xFFFFFFFF)), new(1, Create(0xFFFFFFFF))];

    private static readonly ImmutableArray<GradientStop> PressedWhiteMark = [new(0, Create(0xFFF8F8F8)), new(1, Create(0xFFF8F8F8))];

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
        CancelMark = BlueMark,
    };

    private static readonly ControlColors LightHovered = new(Light)
    {
        Accent = Create(0xFF005CC8),
        Border = Create(0xFF4F4F4F),
        ButtonBorder = Create(0xFF4F4F4F),
        ButtonFill = Create(0xFFE5E5E5),
        Fill = Create(0xFFE5E5E5),
        SliderAccent = Create(0xFF005CC8),
        SliderBorder = Create(0x804F4F4F),
        LightnessChange = -LightnessStep,
    };

    private static readonly ControlColors LightPressed = new(Light)
    {
        Accent = Create(0xFF3793FF),
        Border = Create(0xFF8D8D8D),
        ButtonBorder = Create(0xFF8D8D8D),
        ButtonFill = Create(0xFFF5F5F5),
        Fill = Create(0xFFF5F5F5),
        SliderAccent = Create(0xFF3793FF),
        SliderBorder = Create(0x808D8D8D),
        CancelMark = PressedBlueMark,
        LightnessChange = LightnessStep,
    };

    private static readonly ControlColors LightDisabled = new(Light)
    {
        Accent = Create(0x4D767676),
        Border = Create(0x4D767676),
        ButtonBorder = Create(0x4D767676),
        ButtonFill = Create(0x4DEFEFEF),
        Background = Create(0x99FFFFFF),
        Fill = Create(0x4DEFEFEF),
        SliderAccent = Create(0xFFCBCBCB),
        SliderBorder = Create(0x4D767676),
        LowestLayer = Create(0x33A9A9A9),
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
        CancelMark = WhiteMark,
    };

    private static readonly ControlColors DarkHovered = new(Dark)
    {
        Accent = Create(0xFFD1E6FF),
        Border = Create(0xFFACACAC),
        ButtonBorder = Create(0xFF7B7B7B),
        ButtonFill = Create(0xFF7B7B7B),
        SliderAccent = Create(0xFFD1E6FF),
        SliderBorder = Create(0xFFACACAC),
        LightnessChange = LightnessStep,
    };

    private static readonly ControlColors DarkPressed = new(Dark)
    {
        Accent = Create(0xFF61A9FF),
        Border = Create(0xFF6E6E6E),
        ButtonBorder = Create(0xFF616161),
        ButtonFill = Create(0xFF616161),
        SliderAccent = Create(0xFF61A9FF),
        SliderBorder = Create(0xFF6E6E6E),
        CancelMark = PressedWhiteMark,
        LightnessChange = -LightnessStep,
    };

    private static readonly ControlColors DarkDisabled = new(Dark)
    {
        Accent = Create(0xFF757575),
        Border = Create(0xFF626262),
        ButtonBorder = Create(0xFF363636),
        ButtonFill = Create(0xFF363636),
        Fill = Create(0xFF363636),
        SliderAccent = Create(0xFF757575),
        SliderBorder = Create(0xFF626262),
        LowestLayer = Create(0xFF3B3B3B),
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

    // The colors that an accent color of the document has to differ from. They are the same in all
    // states, or else the colors would jump under the mouse.
    public PaintColor UsualBackground { get; private set; }

    public PaintColor UsualFill { get; private set; }

    // The symbols beside dates
    public PaintColor Symbol { get; private set; }

    // The cross that clears a search field, from the top to the bottom
    public ImmutableArray<GradientStop> CancelMark { get; private set; }

    // What the state adds to the lightness of an accent color
    private float LightnessChange { get; set; }

    private ControlColors()
    {
    }

    // Copies the colors of the normal state.
    private ControlColors(ControlColors normal)
    {
        UsualBackground = normal.UsualBackground;
        UsualFill = normal.UsualFill;
        Accent = normal.Accent;
        Border = normal.Border;
        ButtonBorder = normal.ButtonBorder;
        ButtonFill = normal.ButtonFill;
        Background = normal.Background;
        Fill = normal.Fill;
        SliderAccent = normal.SliderAccent;
        SliderBorder = normal.SliderBorder;
        Symbol = normal.Symbol;
        CancelMark = normal.CancelMark;
    }

    public static ControlColors Find(bool isDark, ControlState state)
    {
        switch (state)
        {
            case ControlState.Normal:
                return isDark
                    ? Dark
                    : Light;
            case ControlState.Disabled:
                return isDark
                    ? DarkDisabled
                    : LightDisabled;
            case ControlState.Hovered:
                return isDark
                    ? DarkHovered
                    : LightHovered;
            case ControlState.Pressed:
                return isDark
                    ? DarkPressed
                    : LightPressed;
            default:
                throw new ArgumentOutOfRangeException(nameof(state), state, "The state is not defined.");
        }
    }

    // Makes the accent color of a document lighter or darker, if the state does the same with the
    // usual one.
    public PaintColor AdjustAccent(PaintColor accent)
    {
        if (LightnessChange == 0)
        {
            return accent;
        }

        var channels = CssColorConversion.Convert(CssColorSpace.Srgb, CssColorSpace.Hsl, accent.Channels);
        channels.Z = float.Clamp(channels.Z + LightnessChange, 0, 1);
        return new PaintColor(CssColorConversion.Convert(CssColorSpace.Hsl, CssColorSpace.Srgb, channels), accent.Alpha);
    }

    private static PaintColor Create(uint color)
    {
        return PaintColor.Create(CssColor.CreateFromBytes(color));
    }
}
