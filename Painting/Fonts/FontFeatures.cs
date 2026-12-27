// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Collections.Generic;
using HarfBuzzSharp;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Style;

namespace Std.Html.Painting.Fonts;

// Translates the properties for details of a font, such as "font-variant-ligatures", to the features of font files.
internal static class FontFeatures
{
    public static Feature[] Create(FontStyleGroup font)
    {
        var features = new List<Feature>();
        if (font.FontKerning is CssValueKeyword.None)
        {
            Add(features, "kern", 0);
        }

        AddLigatures(features, font);
        AddCapitals(features, font.FontVariantCaps);
        AddEastAsian(features, font.FontVariantEastAsian);
        AddNumbers(features, font.FontVariantNumeric);
        AddSettings(features, font.FontFeatureSettings);
        if (font.FontVariantPosition is CssValueKeyword.Sub)
        {
            Add(features, "subs");
        }
        else if (font.FontVariantPosition is CssValueKeyword.Super)
        {
            Add(features, "sups");
        }

        return [.. features];
    }

    // Letters with additional space between them cannot be connected.
    private static void AddLigatures(List<Feature> features, FontStyleGroup font)
    {
        var ligatures = font.FontVariantLigatures;
        var hasSpacing = !font.LetterSpacing.IsKeyword && (font.LetterSpacing.Number != 0 || font.LetterSpacing.Percentage != 0);
        var isFast = font.TextRendering is CssValueKeyword.Optimizespeed;
        var hasNone = Contains(ligatures, CssValueKeyword.None);
        if (hasSpacing
            || hasNone
            || Contains(ligatures, CssValueKeyword.NoCommonLigatures)
            || (isFast && !Contains(ligatures, CssValueKeyword.CommonLigatures)))
        {
            Add(features, "liga", 0);
            Add(features, "clig", 0);
        }

        if (!hasSpacing && Contains(ligatures, CssValueKeyword.DiscretionaryLigatures))
        {
            Add(features, "dlig");
        }

        if (!hasSpacing && Contains(ligatures, CssValueKeyword.HistoricalLigatures))
        {
            Add(features, "hlig");
        }

        if (hasSpacing
            || hasNone
            || Contains(ligatures, CssValueKeyword.NoContextual)
            || (isFast && !Contains(ligatures, CssValueKeyword.Contextual)))
        {
            Add(features, "calt", 0);
        }
    }

    private static void AddCapitals(List<Feature> features, CssValueKeyword capitals)
    {
        if (capitals is CssValueKeyword.SmallCaps or CssValueKeyword.AllSmallCaps)
        {
            Add(features, "smcp");
        }

        if (capitals is CssValueKeyword.AllSmallCaps)
        {
            Add(features, "c2sc");
        }

        if (capitals is CssValueKeyword.PetiteCaps or CssValueKeyword.AllPetiteCaps)
        {
            Add(features, "pcap");
        }

        if (capitals is CssValueKeyword.AllPetiteCaps)
        {
            Add(features, "c2pc");
        }

        if (capitals is CssValueKeyword.Unicase)
        {
            Add(features, "unic");
        }

        if (capitals is CssValueKeyword.TitlingCaps)
        {
            Add(features, "titl");
        }
    }

    private static void AddEastAsian(List<Feature> features, CssValue variants)
    {
        AddIf(features, variants, CssValueKeyword.Jis78, "jp78");
        AddIf(features, variants, CssValueKeyword.Jis83, "jp83");
        AddIf(features, variants, CssValueKeyword.Jis90, "jp90");
        AddIf(features, variants, CssValueKeyword.Jis04, "jp04");
        AddIf(features, variants, CssValueKeyword.Simplified, "smpl");
        AddIf(features, variants, CssValueKeyword.Traditional, "trad");
        AddIf(features, variants, CssValueKeyword.FullWidth, "fwid");
        AddIf(features, variants, CssValueKeyword.ProportionalWidth, "pwid");
        AddIf(features, variants, CssValueKeyword.Ruby, "ruby");
    }

    private static void AddNumbers(List<Feature> features, CssValue variants)
    {
        AddIf(features, variants, CssValueKeyword.LiningNums, "lnum");
        AddIf(features, variants, CssValueKeyword.OldstyleNums, "onum");
        AddIf(features, variants, CssValueKeyword.ProportionalNums, "pnum");
        AddIf(features, variants, CssValueKeyword.TabularNums, "tnum");
        AddIf(features, variants, CssValueKeyword.StackedFractions, "afrc");
        AddIf(features, variants, CssValueKeyword.DiagonalFractions, "frac");
        AddIf(features, variants, CssValueKeyword.Ordinal, "ordn");
        AddIf(features, variants, CssValueKeyword.SlashedZero, "zero");
    }

    private static void AddSettings(List<Feature> features, CssValue settings)
    {
        if (settings is not CssListValue list)
        {
            return;
        }

        foreach (var item in list.Values)
        {
            if (item is CssFontSettingValue { Value: CssNumericValue value } setting)
            {
                features.Add(new Feature(Tag.Parse(setting.Tag), (uint)value.Number));
            }
        }
    }

    private static void AddIf(List<Feature> features, CssValue variants, CssValueKeyword keyword, string tag)
    {
        if (Contains(variants, keyword))
        {
            Add(features, tag);
        }
    }

    private static void Add(List<Feature> features, string tag, uint value = 1)
    {
        features.Add(new Feature(Tag.Parse(tag), value));
    }

    private static bool Contains(CssValue value, CssValueKeyword keyword)
    {
        if (value is not CssListValue list)
        {
            return value is CssKeywordValue single && single.Keyword == keyword;
        }

        foreach (var item in list.Values)
        {
            if (Contains(item, keyword))
            {
                return true;
            }
        }

        return false;
    }
}
