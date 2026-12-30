// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using HyperText.Css;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Forms;

// The size of a list that only displays the selected option. It is as wide as the longest one.
internal sealed class MenuListTraits : FieldTraits
{
    private readonly ImmutableArray<string> _options;

    public MenuListTraits(ImmutableArray<string> options)
    {
        _options = options;
    }

    // The space on the left side of the text
    public static int GetStartSpace(ComputedStyle style)
    {
        return HasTheme(style)
            ? (int)(ThemeSizes.MenuStartSpace * style.EffectiveZoom)
            : 0;
    }

    // The space on the right side with the arrow
    public static int GetEndSpace(ComputedStyle style, float screenScale)
    {
        return HasTheme(style)
            ? (int)((ThemeSizes.MenuEndSpace * style.EffectiveZoom) + GetArrowSpace(style, screenScale))
            : 0;
    }

    // The part of the right side that contains the arrow. It never becomes smaller than its usual size on the screen, because the
    // user has to hit it.
    public static float GetArrowSpace(ComputedStyle style, float screenScale)
    {
        return style.EffectiveZoom < screenScale
            ? MathF.Truncate(ThemeSizes.MenuArrow * screenScale)
            : ThemeSizes.MenuArrow * style.EffectiveZoom;
    }

    // The space above the text, and also below it
    public static int GetVerticalSpace(ComputedStyle style)
    {
        return HasTheme(style)
            ? (int)(ThemeSizes.MenuVerticalSpace * style.EffectiveZoom)
            : 0;
    }

    public override LayoutUnit FindInlineSize(LayoutBlock box)
    {
        var style = box.Style;
        if (style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        var width = 0f;
        if (!box.Containment.HasFlag(Containment.Size))
        {
            foreach (var option in _options)
            {
                width = MathF.Max(width, CharacterWidths.Measure(box.Tree.Fonts, style, TextTransformer.Transform(option, style)));
            }
        }

        var space = GetStartSpace(style) + GetEndSpace(style, box.Tree.ScreenScale);
        return LayoutUnit.FromPixels(MathF.Ceiling(width)) + LayoutUnit.FromPixels(space);
    }

    public override LayoutUnit FindBlockSize(LayoutBlock box, bool hasChildSizes)
    {
        var style = box.Style;
        if (!HasTheme(style) || style.Rare.FieldSizing is not CssValueKeyword.Fixed)
        {
            return LayoutUnit.Indefinite;
        }

        var metrics = box.Tree.Fonts.GetMetrics(style);
        return metrics.Ascent + metrics.Descent + LayoutUnit.FromPixels(2 * GetVerticalSpace(style));
    }

    private static bool HasTheme(ComputedStyle style)
    {
        return style.Rare.ControlAppearance is not ControlAppearance.None;
    }
}
