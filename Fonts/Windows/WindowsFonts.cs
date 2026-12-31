// Copyright (C) 2006, 2007 Apple Computer, Inc.
// Copyright (c) 2006, 2007, 2008, 2009, 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using SkiaSharp;

namespace HyperText.Fonts.Windows;

// The fonts of Windows. Skia finds them with DirectWrite, and the rules around this search are
// those of Chrome.
internal sealed class WindowsFonts : SystemFonts
{
    private const int RegularWeight = 400;

    private readonly SkiaSystemFonts _skia = new();
    private readonly WindowsFallbackFonts _fallbacks;

    public WindowsFonts()
    {
        _fallbacks = new WindowsFallbackFonts(IsInstalled, CultureInfo.CurrentUICulture.Name);
    }

    public override SKTypeface? FindFamily(string name, FontTraits traits)
    {
        if (name.Length == 0)
        {
            return _skia.FindFamily(name, traits);
        }

        var usedName = ReplaceOldName(name);
        if (FindActualFont(usedName, traits) is { } typeface)
        {
            return typeface;
        }

        return FontNameSuffixes.Remove(usedName, ref traits) is { } family
            ? FindActualFont(family, traits)
            : null;
    }

    public override SKTypeface? FindByFullName(string name)
    {
        return _skia.FindByFullName(name);
    }

    public override SKTypeface? FindFallback(FallbackRequest request)
    {
        foreach (var family in _fallbacks.FindFamilies(request))
        {
            if (FindFamily(family, request.Traits) is { } typeface && typeface.ContainsGlyph(request.Character))
            {
                return typeface;
            }
        }

        var language = _fallbacks.FindLanguage(request);
        if (_skia.FindFallback(request.WithLanguage(language)) is not { } fallback)
        {
            return null;
        }

        // DirectWrite can have simulated the bold form of this font as well.
        var traits = new FontTraits(fallback.FontWeight, (SKFontStyleWidth)fallback.FontWidth, fallback.IsItalic);
        return FindFamily(fallback.FamilyName, traits) is { } actualFont && actualFont.ContainsGlyph(request.Character)
            ? actualFont
            : fallback;
    }

    // Two old families only consist of small pictures, and DirectWrite does not support such fonts.
    private static string ReplaceOldName(string name)
    {
        if (string.Equals(name, "MS Sans Serif", StringComparison.OrdinalIgnoreCase))
        {
            return "Microsoft Sans Serif";
        }

        return string.Equals(name, "MS Serif", StringComparison.OrdinalIgnoreCase)
            ? "Times New Roman"
            : name;
    }

    private bool IsInstalled(string family)
    {
        return _skia.FindFamily(family, new FontTraits(RegularWeight, SKFontStyleWidth.Normal, false)) is not null;
    }

    // If a family lacks a bold or slanted font, DirectWrite creates one from the regular font, but
    // its letters are wider. As in Chrome, this regular font is the result then, and Skia changes
    // its letters. Fonts with small pictures of letters are an exception.
    private SKTypeface? FindActualFont(string family, FontTraits traits)
    {
        while (true)
        {
            var typeface = _skia.FindFamily(family, traits);
            if (typeface is null || (traits.Weight == RegularWeight && !traits.IsItalic) || FontFile.HasLetterPictures(typeface))
            {
                return typeface;
            }

            if (traits.Weight != RegularWeight && FontFile.IsBoldSimulated(typeface))
            {
                traits = new FontTraits(RegularWeight, traits.Width, traits.IsItalic);
            }
            else if (traits.IsItalic && FontFile.IsSlantSimulated(typeface))
            {
                traits = new FontTraits(traits.Weight, traits.Width, false);
            }
            else
            {
                return typeface;
            }
        }
    }
}
