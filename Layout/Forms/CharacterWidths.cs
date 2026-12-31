// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using HyperText.Css.Values;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Forms;

// Measures the characters of a font, because the width of a text field is a number of them.
internal static class CharacterWidths
{
    private const string Digit = "0";

    // Some fonts count the wide characters of East Asian languages.
    private const float LargestPlausibleFactor = 1.7f;

    // The fonts whose own value for the average width is wrong
    private static readonly HashSet<string> UnreliableFamilies = new(StringComparer.Ordinal)
    {
        "American Typewriter",
        "Arial Hebrew",
        "Chalkboard",
        "Cochin",
        "Corsiva Hebrew",
        "Courier",
        "Euphemia UCAS",
        "Geneva",
        "Gill Sans",
        "Hei",
        "Helvetica",
        "Hoefler Text",
        "InaiMathi",
        "Kai",
        "Lucida Grande",
        "Marker Felt",
        "Monaco",
        "Mshtakan",
        "New Peninim MT",
        "Osaka",
        "Raanana",
        "STHeiti",
        "Symbol",
        "Times",
        "Apple Braille",
        "Apple LiGothic",
        "Apple LiSung",
        "Apple Symbols",
        "AppleGothic",
        "AppleMyungjo",
        "#GungSeo",
        "#HeadLineA",
        "#PCMyungjo",
        "#PilGi",
    };

    // The average width of a character
    public static float GetAverage(FontProvider fonts, ComputedStyle style)
    {
        var metrics = fonts.GetMetrics(style);
        if (!HasReliableAverage(metrics, style))
        {
            return Measure(fonts, style, Digit);
        }

        // Only the upper half of a pixel gets rounded, because fields would be narrower otherwise.
        var width = metrics.AverageCharacterWidth;
        return MathF.Max(width, MathF.Round(width, MidpointRounding.AwayFromZero));
    }

    // How much wider than the average the widest character is. Text fields add this once.
    public static float GetExcess(FontProvider fonts, ComputedStyle style)
    {
        var metrics = fonts.GetMetrics(style);
        return HasReliableAverage(metrics, style)
            ? MathF.Max(metrics.MaximumCharacterWidth - GetAverage(fonts, style), 0)
            : 0;
    }

    // The width of a text in one line. Each word counts alone, so the smaller distance that some
    // letters have to a space is not included.
    public static float Measure(FontProvider fonts, ComputedStyle style, string text)
    {
        var width = 0f;
        var start = 0;
        var spacing = LetterSpacing.Create(style);
        while (start < text.Length)
        {
            var end = text.IndexOf(' ', start);
            if (end < 0)
            {
                end = text.Length;
            }

            end = int.Max(end, start + 1);
            var shape = fonts.Shape(text, start, end, style, style.Direction.IsRightToLeft);
            width += spacing.Apply(shape, text, false).Width;
            start = end;
        }

        return width;
    }

    private static bool HasReliableAverage(FontMetrics metrics, ComputedStyle style)
    {
        if (metrics.ZeroWidth > 0 && metrics.AverageCharacterWidth > metrics.ZeroWidth * LargestPlausibleFactor)
        {
            return false;
        }

        var family = FindFirstFamily(style.Font.FontFamily);
        return family.Length > 0 && !UnreliableFamilies.Contains(family);
    }

    private static string FindFirstFamily(CssValue value)
    {
        return value switch
        {
            CssListValue { Values: [var first, ..] } => FindFirstFamily(first),
            CssStringValue text => text.Text,
            CssFontFamilyValue family => family.Name,
            _ => value.ToString() ?? "",
        };
    }
}
