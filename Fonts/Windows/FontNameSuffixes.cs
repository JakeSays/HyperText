// Copyright (C) 2006, 2007 Apple Computer, Inc.
// Copyright (c) 2006, 2007, 2008, 2009, 2012 Google Inc. All rights reserved.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using SkiaSharp;

namespace HyperText.Fonts.Windows;

// Splits "Segoe UI Light" or "Arial Narrow". For old programs these are families, but DirectWrite
// has a single family with several weights and widths. The list lacks some words on purpose, as in
// Chrome.
internal static class FontNameSuffixes
{
    private static readonly (string Suffix, int Weight)[] Weights =
    [
        (" thin", 100),
        (" extralight", 200),
        (" ultralight", 200),
        (" light", 300),
        (" regular", 400),
        (" medium", 500),
        (" demibold", 600),
        (" semibold", 600),
        (" extrabold", 800),
        (" ultrabold", 800),
        (" black", 900),
        (" heavy", 900),
    ];

    private static readonly (string Suffix, SKFontStyleWidth Width)[] Widths =
    [
        (" ultracondensed", SKFontStyleWidth.UltraCondensed),
        (" extracondensed", SKFontStyleWidth.ExtraCondensed),
        (" condensed", SKFontStyleWidth.Condensed),
        (" narrow", SKFontStyleWidth.Condensed),
        (" semicondensed", SKFontStyleWidth.SemiCondensed),
        (" semiexpanded", SKFontStyleWidth.SemiExpanded),
        (" expanded", SKFontStyleWidth.Expanded),
        (" extraexpanded", SKFontStyleWidth.ExtraExpanded),
        (" ultraexpanded", SKFontStyleWidth.UltraExpanded),
    ];

    // The part before the suffix, or null if the name does not have one. The weight or the width of
    // the suffix replaces that of the style.
    public static string? Remove(string name, ref FontTraits traits)
    {
        foreach (var (suffix, weight) in Weights)
        {
            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                traits = new FontTraits(weight, traits.Width, traits.IsItalic);
                return name[..^suffix.Length];
            }
        }

        foreach (var (suffix, width) in Widths)
        {
            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                traits = new FontTraits(traits.Weight, width, traits.IsItalic);
                return name[..^suffix.Length];
            }
        }

        return null;
    }
}
