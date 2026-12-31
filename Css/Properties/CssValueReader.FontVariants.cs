// Copyright 2017 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Text;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The size of fonts, and the variants of their letters and numbers.
internal sealed partial class CssValueReader
{
    // Two words of the same group exclude each other.
    private enum VariantGroup : byte
    {
        None,
        CommonLigatures,
        DiscretionaryLigatures,
        HistoricalLigatures,
        ContextualLigatures,
        Figures,
        Spacing,
        Fractions,
        Ordinal,
        SlashedZero,
        EastAsianForm,
        EastAsianWidth,
        Ruby,
    }

    public CssValue? ReadFontSize()
    {
        return ReadFontSize(true);
    }

    public CssValue? ReadFontSize(bool hasUnitlessQuirk)
    {
        return ReadKeyword(
            CssValueKeyword.XxSmall,
            CssValueKeyword.XSmall,
            CssValueKeyword.Small,
            CssValueKeyword.Medium,
            CssValueKeyword.Large,
            CssValueKeyword.XLarge,
            CssValueKeyword.XxLarge,
            CssValueKeyword.XxxLarge,
            CssValueKeyword.Smaller,
            CssValueKeyword.Larger,
            CssValueKeyword.WebkitXxxLarge,
            CssValueKeyword.Math) ?? ReadLengthOrPercentage(CssNumberRange.NonNegative, hasUnitlessQuirk);
    }

    private CssValue? ReadFontSizeAdjust()
    {
        if (ReadKeyword(CssValueKeyword.None) is { } none)
        {
            return none;
        }

        var metric = ReadKeyword(
            CssValueKeyword.ExHeight,
            CssValueKeyword.CapHeight,
            CssValueKeyword.ChWidth,
            CssValueKeyword.IcWidth,
            CssValueKeyword.IcHeight);
        var number = ReadNumber(CssNumberRange.NonNegative) ?? ReadKeyword(CssValueKeyword.FromFont);
        return number is null || metric is null or { Keyword: CssValueKeyword.ExHeight }
            ? number
            : new CssPairValue(metric, number, true);
    }

    // Reads the tag of a language, such as "TRK".
    private CssValue? ReadFontLanguageOverride()
    {
        const int MaximumTagLength = 4;
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        if (ReadString() is not { Text.Length: <= MaximumTagLength } text)
        {
            return null;
        }

        var tag = text.Text.TrimEnd(' ', '\t', '\n', '\r', '\f');
        return tag.Length > 0 && Ascii.IsValid(tag)
            ? new CssStringValue(tag)
            : null;
    }

    public CssKeywordValue? ReadFontVariantCaps()
    {
        return ReadKeyword(
            CssValueKeyword.Normal,
            CssValueKeyword.SmallCaps,
            CssValueKeyword.AllSmallCaps,
            CssValueKeyword.PetiteCaps,
            CssValueKeyword.AllPetiteCaps,
            CssValueKeyword.Unicase,
            CssValueKeyword.TitlingCaps);
    }

    private CssValue? ReadFontVariantLigatures()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.None)
            ?? ReadVariants(group => group is >= VariantGroup.CommonLigatures and <= VariantGroup.ContextualLigatures, false);
    }

    private CssValue? ReadFontVariantNumeric()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Normal)
            ?? ReadVariants(group => group is >= VariantGroup.Figures and <= VariantGroup.SlashedZero, false);
    }

    private CssValue? ReadFontVariantEastAsian()
    {
        return (CssValue?)ReadKeyword(CssValueKeyword.Normal)
            ?? ReadVariants(group => group is >= VariantGroup.EastAsianForm and <= VariantGroup.Ruby, true);
    }

    private CssValue? ReadFontVariantAlternates()
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        var alternates = new SortedDictionary<int, CssValue>();
        bool hasNew;
        do
        {
            hasNew = ReadFontAlternate(alternates);
        }
        while (hasNew);

        return CreateSpaceList([.. alternates.Values]);
    }

    // Reads all values that "font-variant" stands for, in any order. The keys are the properties.
    // The result is null if there is an error.
    public Dictionary<CssPropertyId, CssValue>? ReadFontVariants()
    {
        var eastAsianWords = new SortedDictionary<VariantGroup, CssValue>();
        var usedGroups = new HashSet<VariantGroup>();
        var alternates = new SortedDictionary<int, CssValue>();
        var values = new Dictionary<CssPropertyId, CssValue>();
        var ligatures = new List<CssValue>();
        var numbers = new List<CssValue>();
        while (true)
        {
            if (ReadFontAlternate(alternates))
            {
                continue;
            }

            if (PeekKeyword() is not { } keyword)
            {
                break;
            }

            var group = FindVariantGroup(keyword);
            if (group is not VariantGroup.None)
            {
                if (!usedGroups.Add(group))
                {
                    return null;
                }

                switch (group)
                {
                    case >= VariantGroup.CommonLigatures and <= VariantGroup.ContextualLigatures:
                        ligatures.Add(CssKeywordValue.Create(keyword));
                        break;
                    case >= VariantGroup.Figures and <= VariantGroup.SlashedZero:
                        numbers.Add(CssKeywordValue.Create(keyword));
                        break;
                    default:
                        eastAsianWords.Add(group, CssKeywordValue.Create(keyword));
                        break;
                }

                _stream.ReadAndSkipWhiteSpace();
                continue;
            }

            if (FindVariantProperty(keyword) is not { } property)
            {
                break;
            }

            if (!values.TryAdd(property, CssKeywordValue.Create(keyword)))
            {
                return null;
            }

            _stream.ReadAndSkipWhiteSpace();
        }

        AddVariants(CssPropertyId.FontVariantLigatures, ligatures);
        AddVariants(CssPropertyId.FontVariantNumeric, numbers);
        AddVariants(CssPropertyId.FontVariantEastAsian, [.. eastAsianWords.Values]);
        AddVariants(CssPropertyId.FontVariantAlternates, [.. alternates.Values]);
        return values.Count == 0
            ? null
            : values;

        void AddVariants(CssPropertyId property, List<CssValue> parts)
        {
            if (parts.Count > 0)
            {
                values.Add(property, new CssListValue(CssListSeparator.Space, [.. parts]));
            }
        }
    }

    // Reads words of certain groups. Some properties have an order for them, and others keep that
    // of the source.
    private CssListValue? ReadVariants(Predicate<VariantGroup> isAllowed, bool isSorted)
    {
        var groups = new List<VariantGroup>();
        var values = new List<CssValue>();
        while (PeekKeyword() is { } keyword)
        {
            var group = FindVariantGroup(keyword);
            if (!isAllowed(group) || groups.Contains(group))
            {
                break;
            }

            var index = isSorted
                ? groups.FindIndex(other => other > group)
                : -1;
            if (index < 0)
            {
                index = groups.Count;
            }

            groups.Insert(index, group);
            values.Insert(index, CssKeywordValue.Create(keyword));
            _stream.ReadAndSkipWhiteSpace();
        }

        return values.Count == 0
            ? null
            : new CssListValue(CssListSeparator.Space, [.. values]);
    }

    private static VariantGroup FindVariantGroup(CssValueKeyword keyword)
    {
        return keyword switch
        {
            CssValueKeyword.CommonLigatures or CssValueKeyword.NoCommonLigatures => VariantGroup.CommonLigatures,
            CssValueKeyword.DiscretionaryLigatures or CssValueKeyword.NoDiscretionaryLigatures => VariantGroup.DiscretionaryLigatures,
            CssValueKeyword.HistoricalLigatures or CssValueKeyword.NoHistoricalLigatures => VariantGroup.HistoricalLigatures,
            CssValueKeyword.Contextual or CssValueKeyword.NoContextual => VariantGroup.ContextualLigatures,
            CssValueKeyword.LiningNums or CssValueKeyword.OldstyleNums => VariantGroup.Figures,
            CssValueKeyword.ProportionalNums or CssValueKeyword.TabularNums => VariantGroup.Spacing,
            CssValueKeyword.DiagonalFractions or CssValueKeyword.StackedFractions => VariantGroup.Fractions,
            CssValueKeyword.Ordinal => VariantGroup.Ordinal,
            CssValueKeyword.SlashedZero => VariantGroup.SlashedZero,
            CssValueKeyword.Jis78 or
            CssValueKeyword.Jis83 or
            CssValueKeyword.Jis90 or
            CssValueKeyword.Jis04 or
            CssValueKeyword.Simplified or
            CssValueKeyword.Traditional => VariantGroup.EastAsianForm,
            CssValueKeyword.FullWidth or CssValueKeyword.ProportionalWidth => VariantGroup.EastAsianWidth,
            CssValueKeyword.Ruby => VariantGroup.Ruby,
            _ => VariantGroup.None,
        };
    }

    // The properties that only have a single word.
    private static CssPropertyId? FindVariantProperty(CssValueKeyword keyword)
    {
        switch (keyword)
        {
            case CssValueKeyword.SmallCaps:
            case CssValueKeyword.AllSmallCaps:
            case CssValueKeyword.PetiteCaps:
            case CssValueKeyword.AllPetiteCaps:
            case CssValueKeyword.Unicase:
            case CssValueKeyword.TitlingCaps:
                return CssPropertyId.FontVariantCaps;
            case CssValueKeyword.Sub:
            case CssValueKeyword.Super:
                return CssPropertyId.FontVariantPosition;
            case CssValueKeyword.Text:
            case CssValueKeyword.Emoji:
            case CssValueKeyword.Unicode:
                return CssPropertyId.FontVariantEmoji;
            default:
                // All other words end the value.
                return null;
        }
    }

    // Reads a function that refers to "@font-feature-values", or the word "historical-forms". The
    // keys are in the order of the text. The word can appear several times, but each function only
    // once.
    private bool ReadFontAlternate(SortedDictionary<int, CssValue> output)
    {
        const int HistoricalPosition = 1;
        if (ReadKeyword(CssValueKeyword.HistoricalForms) is { } historicalForms)
        {
            output[HistoricalPosition] = historicalForms;
            return true;
        }

        if (PeekFunction() is not { } function)
        {
            return false;
        }

        int? position = function switch
        {
            CssValueKeyword.Stylistic => 0,
            CssValueKeyword.Styleset => 2,
            CssValueKeyword.CharacterVariant => 3,
            CssValueKeyword.Swash => 4,
            CssValueKeyword.Ornaments => 5,
            CssValueKeyword.Annotation => 6,
            _ => null,
        };
        if (position is null || output.ContainsKey(position.Value) || ReadFunction(ReadArguments) is not { } alternate)
        {
            return false;
        }

        output.Add(position.Value, alternate);
        return true;

        CssFunctionValue? ReadArguments()
        {
            var allowsSeveral = function is CssValueKeyword.Styleset or CssValueKeyword.CharacterVariant;
            var names = ReadCommaList(ReadIdentifier);
            return names is null || (names.Values.Length > 1 && !allowsSeveral)
                ? null
                : new CssFunctionValue(function, names.Values);
        }
    }
}
