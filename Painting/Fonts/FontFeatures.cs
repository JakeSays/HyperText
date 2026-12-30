// Copyright 2023 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HarfBuzzSharp;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Style;

namespace HyperText.Painting.Fonts;

// Translates the properties for details of a font, such as "font-variant-ligatures", to the features of font files.
internal static class FontFeatures
{
    public static FeatureSet Create(FontStyleGroup font)
    {
        return new FeatureSet(Create(font, false), Create(font, true));
    }

    private static Feature[] Create(FontStyleGroup font, bool isVertical)
    {
        var features = new List<Feature>();
        if (font.FontKerning is CssValueKeyword.None)
        {
            // In vertical lines, this only has an effect on upright characters, as in Chrome.
            var kerning = isVertical
                ? "vkrn"
                : "kern";
            Add(features, kerning, 0);
        }

        AddLigatures(features, font);
        AddEastAsian(features, font.FontVariantEastAsian);
        AddNumbers(features, font.FontVariantNumeric);
        AddSettings(features, font.FontFeatureSettings);
        if (font.TextSpacingTrim is not CssValueKeyword.SpaceAll && !HasWidthSetting(font.FontFeatureSettings, isVertical))
        {
            Add(features, PunctuationSizes.GetContextualFeature(isVertical));
        }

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

    // The features for a value of the property "font-variant-caps"
    public static Feature[] CreateCapitals(CssValueKeyword value)
    {
        string[] names = value switch
        {
            CssValueKeyword.Normal => [],
            CssValueKeyword.SmallCaps => ["smcp"],
            CssValueKeyword.AllSmallCaps => ["smcp", "c2sc"],
            CssValueKeyword.PetiteCaps => ["pcap"],
            CssValueKeyword.AllPetiteCaps => ["pcap", "c2pc"],
            CssValueKeyword.Unicase => ["unic"],
            CssValueKeyword.TitlingCaps => ["titl"],
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "The value of the property \"font-variant-caps\" is not defined."),
        };
        var features = new List<Feature>();
        foreach (var name in names)
        {
            Add(features, name);
        }

        return [.. features];
    }

    // The features of a rule "@font-face"
    public static ImmutableArray<Feature> CreateSettings(CssValue? settings)
    {
        var features = new List<Feature>();
        if (settings is not null)
        {
            AddSettings(features, settings);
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

    // Whether the author already chooses the width of punctuation marks.
    private static bool HasWidthSetting(CssValue settings, bool isVertical)
    {
        if (settings is not CssListValue list)
        {
            return false;
        }

        foreach (var item in list.Values)
        {
            if (item is not CssFontSettingValue { Value: CssNumericValue value } setting)
            {
                continue;
            }

            var isWidth = isVertical
                ? setting.Tag is "vhal" or "vpal"
                : setting.Tag is "halt" or "palt";
            if (setting.Tag == PunctuationSizes.GetContextualFeature(isVertical) || (isWidth && value.Number != 0))
            {
                return true;
            }
        }

        return false;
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
