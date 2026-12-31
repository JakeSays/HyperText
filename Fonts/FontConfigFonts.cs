// Copyright 2009-2015 Google Inc.
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.IO;
using SkiaSharp;

namespace HyperText.Fonts;

// Finds fonts on Linux with the rules of Chromium. The interface of Skia allows more substitutes,
// so the results would differ.
internal sealed class FontConfigFonts : SystemFonts
{
    private const int RegularWeight = 80;
    private const int ItalicSlant = 100;
    private const int ObliqueSlant = 110;

    // The weights of CSS, and the weights of fontconfig for them. Values between two steps are
    // possible.
    private static ReadOnlySpan<int> StyleWeights => [100, 200, 300, 350, 380, 400, 500, 600, 700, 800, 900, 1000];

    private static ReadOnlySpan<int> PatternWeights => [0, 40, 50, 55, 75, RegularWeight, 100, 180, 200, 205, 210, 215];

    // The percentages for the nine widths
    private static ReadOnlySpan<int> PatternWidths => [50, 63, 75, 87, 100, 113, 125, 150, 200];

    // The fonts for missing characters, for each language. The search for them is slow.
    private readonly Dictionary<string, List<FallbackFont>> _fallbacks = [];
    private readonly Dictionary<(string Path, int Index), SKTypeface?> _typefaces = [];

    public override SKTypeface? FindFamily(string name, FontTraits traits)
    {
        var pattern = NativeFontConfig.CreatePattern();
        nint match = 0;
        nint set = 0;
        try
        {
            if (name.Length > 0)
            {
                NativeFontConfig.Add(pattern, NativeFontConfig.Family, name);
            }

            NativeFontConfig.Add(pattern, NativeFontConfig.Weight, FindWeight(traits.Weight));
            NativeFontConfig.Add(pattern, NativeFontConfig.Width, PatternWidths[(int)traits.Width - 1]);
            var slant = traits.IsItalic
                ? ItalicSlant
                : 0;
            NativeFontConfig.Add(pattern, NativeFontConfig.Slant, slant);
            NativeFontConfig.Add(pattern, NativeFontConfig.Scalable, true);
            NativeFontConfig.Add(pattern, NativeFontConfig.FontWrapper, "SFNT");
            NativeFontConfig.Substitute(pattern);

            // The settings can replace the family by another one, and then the search is for this
            // one.
            var usedFamily = NativeFontConfig.GetText(pattern, NativeFontConfig.Family) ?? "";
            match = NativeFontConfig.Match(pattern);
            if (match != 0 && IsAcceptable(match, usedFamily, name))
            {
                return LoadFont(match);
            }

            set = NativeFontConfig.Sort(pattern);
            if (set == 0)
            {
                return null;
            }

            foreach (var candidate in NativeFontConfig.GetPatterns(set))
            {
                if (IsUsable(candidate))
                {
                    return IsAcceptable(candidate, usedFamily, name)
                        ? LoadFont(candidate)
                        : null;
                }
            }

            return null;
        }
        finally
        {
            NativeFontConfig.DestroyPattern(pattern);
            if (match != 0)
            {
                NativeFontConfig.DestroyPattern(match);
            }

            if (set != 0)
            {
                NativeFontConfig.DestroySet(set);
            }
        }
    }

    public override SKTypeface? FindByFullName(string name)
    {
        return FindByName(NativeFontConfig.PostScriptName, name) ?? FindByName(NativeFontConfig.FullName, name);
    }

    public override SKTypeface? FindFallback(FallbackRequest request)
    {
        var language = request.SearchLanguage;
        if (!_fallbacks.TryGetValue(language, out var fonts))
        {
            fonts = CreateFallbacks(language);
            _fallbacks.Add(language, fonts);
        }

        foreach (var font in fonts)
        {
            if (NativeFontConfig.HasCharacter(font.Characters, request.Character))
            {
                return LoadFont(font.Path, font.Index);
            }
        }

        return null;
    }

    // Fontconfig always finds some font, even if it does not have anything in common with the
    // requested one.
    private static bool IsAcceptable(nint match, string usedFamily, string family)
    {
        var isGeneral = family.Length == 0 || IsSame(family, "sans") || IsSame(family, "serif") || IsSame(family, "monospace");
        if (isGeneral)
        {
            return true;
        }

        for (var i = 0; NativeFontConfig.GetText(match, NativeFontConfig.Family, i) is { } name; i++)
        {
            if (IsSame(name, usedFamily) || IsSame(name, family) || EqualFamilies.AreEqual(name, family))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSame(string first, string second)
    {
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUsable(nint pattern)
    {
        return NativeFontConfig.GetText(pattern, NativeFontConfig.File) is { } path
            && NativeFontConfig.GetText(pattern, NativeFontConfig.FontFormat) is "TrueType" or "CFF"
            && File.Exists(path);
    }

    private static int FindWeight(int weight)
    {
        if (weight <= StyleWeights[0])
        {
            return PatternWeights[0];
        }

        for (var i = 1; i < StyleWeights.Length; i++)
        {
            if (weight < StyleWeights[i])
            {
                var position = (float)(weight - StyleWeights[i - 1]) / (StyleWeights[i] - StyleWeights[i - 1]);
                return (int)(PatternWeights[i - 1] + (position * (PatternWeights[i] - PatternWeights[i - 1])));
            }
        }

        return PatternWeights[^1];
    }

    // The set stays in memory, because the lists of characters are a part of it.
    private static List<FallbackFont> CreateFallbacks(string language)
    {
        var pattern = NativeFontConfig.CreatePattern();
        if (language.Length > 0)
        {
            NativeFontConfig.Add(pattern, NativeFontConfig.Language, language);
        }

        NativeFontConfig.Add(pattern, NativeFontConfig.Scalable, true);
        NativeFontConfig.Substitute(pattern);
        if (language.Length == 0)
        {
            // The language of the user would have an influence otherwise.
            NativeFontConfig.Remove(pattern, NativeFontConfig.Language);
        }

        var set = NativeFontConfig.Sort(pattern);
        NativeFontConfig.DestroyPattern(pattern);
        var fonts = new List<FallbackFont>();
        if (set == 0)
        {
            return fonts;
        }

        foreach (var candidate in NativeFontConfig.GetPatterns(set))
        {
            var characters = NativeFontConfig.GetCharacterSet(candidate);
            if (characters != 0 && NativeFontConfig.GetFlag(candidate, NativeFontConfig.Scalable) is true && IsUsable(candidate))
            {
                var path = NativeFontConfig.GetText(candidate, NativeFontConfig.File)!;
                fonts.Add(new FallbackFont(path, NativeFontConfig.GetNumber(candidate, NativeFontConfig.Index) ?? 0, characters));
            }
        }

        return fonts;
    }

    // In contrast to the search for a family, fontconfig does not suggest a substitute here.
    private SKTypeface? FindByName(string property, string name)
    {
        var pattern = NativeFontConfig.CreatePattern();
        NativeFontConfig.Add(pattern, property, name);
        NativeFontConfig.Add(pattern, NativeFontConfig.Scalable, true);
        var set = NativeFontConfig.ListAll(pattern, NativeFontConfig.File, NativeFontConfig.Index);
        NativeFontConfig.DestroyPattern(pattern);
        if (set == 0)
        {
            return null;
        }

        var patterns = NativeFontConfig.GetPatterns(set);
        var typeface = patterns.Length == 0
            ? null
            : LoadFont(patterns[0]);
        NativeFontConfig.DestroySet(set);
        return typeface;
    }

    private SKTypeface? LoadFont(nint pattern)
    {
        return NativeFontConfig.GetText(pattern, NativeFontConfig.File) is { } path
            ? LoadFont(path, NativeFontConfig.GetNumber(pattern, NativeFontConfig.Index) ?? 0)
            : null;
    }

    private SKTypeface? LoadFont(string path, int index)
    {
        if (!_typefaces.TryGetValue((path, index), out var typeface))
        {
            typeface = SKTypeface.FromFile(path, index);
            if (typeface is not null && FontFile.HasWholeSizes(typeface))
            {
                typeface = FontFile.LoadWithAnySize(path, index);
            }

            _typefaces.Add((path, index), typeface);
        }

        return typeface;
    }

    private readonly struct FallbackFont
    {
        public string Path { get; }

        // The number of the font in a file with several fonts
        public int Index { get; }

        public nint Characters { get; }

        public FallbackFont(string path, int index, nint characters)
        {
            Path = path;
            Index = index;
            Characters = characters;
        }
    }
}
