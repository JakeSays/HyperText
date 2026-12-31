// Copyright 2012 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Css.Colors;
using HyperText.Css.Values;
using HyperText.Painting.Display;
using HyperText.Painting.Recoloring;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Painting.Scrolling;

// The colors of a scroll bar of the theme. A page can choose some of them with the property
// "scrollbar-color".
internal sealed class ScrollbarColors
{
    // The contrast between the usual color of a part and the one under the mouse, and the contrast
    // of both with the color behind them
    private const float StateContrast = 1.8f;
    private const float VisibleContrast = 3;

    private static readonly PaintColor LightTrack = Create(0xFFFCFCFC);
    private static readonly PaintColor LightThumb = Create(0xFF8B8B8B);
    private static readonly PaintColor LightHoveredThumb = Create(0xFF636363);
    private static readonly PaintColor LightThinThumb = Create(0x72000000);
    private static readonly PaintColor DarkTrack = Create(0xFF2C2C2C);
    private static readonly PaintColor DarkThumb = Create(0xFF9F9F9F);
    private static readonly PaintColor DarkHoveredThumb = Create(0xFFD1D1D1);
    private static readonly PaintColor DarkThinThumb = Create(0x8BFFFFFF);
    private static readonly PaintColor DarkestColor = Create(0xFF202124);

    // The color behind the thumb and the arrows, which also fills the corner between two scroll
    // bars
    public PaintColor Track { get; }

    // The color of the thumb and of the arrows
    public PaintColor Thumb { get; }

    // The same for a part under the mouse
    public PaintColor HoveredThumb { get; }

    // The color of a scroll bar on top of the content that nobody uses at the moment
    public PaintColor ThinThumb { get; }

    // The style is that of the element with the scroll bars.
    public ScrollbarColors(ComputedStyle style)
    {
        if (style.User.ScrollbarColor is CssListValue { Values: [var thumb, var track] })
        {
            Thumb = PaintColor.Create(style.Resolve(new StyleColor(thumb)));
            Track = PaintColor.Create(style.Resolve(new StyleColor(track)));
            HoveredThumb = Thumb.IsTransparent
                ? Thumb
                : Contrast(Contrast(Thumb, Thumb, StateContrast), Track, VisibleContrast);
            ThinThumb = Thumb;
            return;
        }

        Track = style.IsDark
            ? DarkTrack
            : LightTrack;
        Thumb = style.IsDark
            ? DarkThumb
            : LightThumb;
        HoveredThumb = style.IsDark
            ? DarkHoveredThumb
            : LightHoveredThumb;
        ThinThumb = style.IsDark
            ? DarkThinThumb
            : LightThinThumb;
    }

    private static PaintColor Create(uint color)
    {
        return PaintColor.Create(CssColor.CreateFromBytes(color));
    }

    // Mixes a color with white or with a very dark one, but only as much as is necessary for the
    // contrast.
    private static PaintColor Contrast(PaintColor color, PaintColor background, float contrast)
    {
        const int StepCount = 8;
        var opaqueBackground = background.WithAlpha(1);
        var result = DarkColors.Mix(color, opaqueBackground);
        if (DarkColors.FindContrast(result, opaqueBackground) >= contrast)
        {
            return result;
        }

        var target = DarkColors.FindContrast(PaintColor.White, opaqueBackground) > DarkColors.FindContrast(DarkestColor, opaqueBackground)
            ? PaintColor.White
            : DarkestColor;
        var low = 0f;
        var high = 1f;
        for (var i = 0; i < StepCount; i++)
        {
            var middle = (low + high) / 2;
            if (DarkColors.FindContrast(Mix(middle), opaqueBackground) >= contrast)
            {
                high = middle;
            }
            else
            {
                low = middle;
            }
        }

        return Mix(high);

        PaintColor Mix(float share)
        {
            return new PaintColor(Vector3.Lerp(result.Channels, target.Channels, share), 1);
        }
    }
}
