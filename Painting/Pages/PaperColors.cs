// Copyright (C) 1999-2004 Apple Inc. All rights reserved.
// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Numerics;
using HyperText.Css;
using HyperText.Painting.Display;
using HyperText.Style;

namespace HyperText.Painting.Pages;

// Saves ink on paper: usually, backgrounds are missing there, and light text becomes darker.
internal sealed class PaperColors
{
    public static readonly PaperColors Screen = new(false, true);

    private readonly bool _showsBackgrounds;

    public bool IsPaper { get; }

    private PaperColors(bool isPaper, bool showsBackgrounds)
    {
        IsPaper = isPaper;
        _showsBackgrounds = showsBackgrounds;
    }

    public static PaperColors CreateForPaper(bool printsBackgrounds)
    {
        return new PaperColors(true, printsBackgrounds);
    }

    // Whether everything in the background is white. The author can prevent this.
    public bool HidesBackground(ComputedStyle style)
    {
        return !_showsBackgrounds && style.User.PrintColorAdjust is CssValueKeyword.Economy;
    }

    // Text still needs enough contrast if its background is missing.
    public PaintColor AdjustText(ComputedStyle style, PaintColor color)
    {
        const float MaximumByte = 255;
        if (!HidesBackground(style))
        {
            return color;
        }

        var distance = Vector3.Round((Vector3.One - Vector3.Clamp(color.Channels, Vector3.Zero, Vector3.One)) * MaximumByte);
        return distance.LengthSquared() > MaximumByte * MaximumByte
            ? color
            : color.Darken();
    }
}
