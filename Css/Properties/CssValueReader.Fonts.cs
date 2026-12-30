// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Text;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// The values of the font properties. The rule "@font-face" supports a range for some of them.
internal sealed partial class CssValueReader
{
    private const double MaximumSlant = 90;
    private const double MinimumFontWeight = 1;
    private const double MaximumFontWeight = 1000;
    private const int FontTagLength = 4;

    // Whether the word stands for a kind of font that every computer has.
    public static bool IsGenericFont(CssValueKeyword keyword)
    {
        return keyword is
            CssValueKeyword.Serif or
            CssValueKeyword.SansSerif or
            CssValueKeyword.Cursive or
            CssValueKeyword.Fantasy or
            CssValueKeyword.Monospace or
            CssValueKeyword.SystemUi or
            CssValueKeyword.WebkitBody or
            CssValueKeyword.Math;
    }

    public CssListValue? ReadFontFamily()
    {
        return ReadFontFamilies(true);
    }

    // Reads families with commas between them. Some rules do not support generic fonts.
    public CssListValue? ReadFontFamilies(bool allowsGeneric)
    {
        var values = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (PeekKeyword() is { } keyword && IsGenericFont(keyword))
            {
                if (!allowsGeneric)
                {
                    return null;
                }

                _stream.ReadAndSkipWhiteSpace();
                values.Add(CssKeywordValue.Create(keyword));
            }
            else if (ReadFontFamilyName() is { } name)
            {
                values.Add(name);
            }
            else
            {
                return null;
            }
        }
        while (SkipComma());

        return new CssListValue(CssListSeparator.Comma, values.DrainToImmutable());
    }

    // Reads a string, or several words that form one name.
    public CssFontFamilyValue? ReadFontFamilyName()
    {
        if (_stream.Peek().Kind is CssTokenKind.String)
        {
            return new CssFontFamilyValue(_stream.ReadAndSkipWhiteSpace().Text.ToString());
        }

        return ReadUnquotedFontName() is { } name
            ? new CssFontFamilyValue(name)
            : null;
    }

    // A word such as "inherit" can only be a part of a longer name.
    public string? ReadUnquotedFontName()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return null;
        }

        var isCustom = CssIdentifierRules.IsCustom(_stream.Peek());
        var first = _stream.ReadAndSkipWhiteSpace().Text;
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return isCustom
                ? first.ToString()
                : null;
        }

        var name = new StringBuilder();
        name.Append(first.Span);
        while (_stream.Peek().Kind is CssTokenKind.Identifier)
        {
            name.Append(' ').Append(_stream.ReadAndSkipWhiteSpace().Text.Span);
        }

        return name.ToString();
    }

    public CssValue? ReadFontStyle()
    {
        var keyword = PeekKeyword();
        if (keyword is CssValueKeyword.Normal or CssValueKeyword.Italic || (keyword is CssValueKeyword.Auto && _mode is CssValueMode.FontFace))
        {
            return ReadKeyword(keyword.Value);
        }

        if (ReadKeyword(CssValueKeyword.Oblique) is not { } oblique)
        {
            return null;
        }

        if (ReadAngle() is not { } start)
        {
            return oblique;
        }

        if (!IsPossibleSlant(start))
        {
            return null;
        }

        if (_mode is not CssValueMode.FontFace || _stream.IsAtEnd)
        {
            return IsZero(start)
                ? CssKeywordValue.Create(CssValueKeyword.Normal)
                : new CssListValue(CssListSeparator.Space, [oblique, start]);
        }

        if (ReadAngle() is not { } end || !IsPossibleSlant(end))
        {
            return null;
        }

        return IsZero(start) && IsZero(end)
            ? CssKeywordValue.Create(CssValueKeyword.Normal)
            : new CssListValue(CssListSeparator.Space, [oblique, start, end]);
    }

    public CssValue? ReadFontStretch()
    {
        if (ReadFontStretchKeyword() is { } keyword)
        {
            return keyword;
        }

        var start = ReadPercentage(CssNumberRange.NonNegative);
        if (start is null || _mode is not CssValueMode.FontFace || _stream.IsAtEnd)
        {
            return start;
        }

        return ReadPercentage(CssNumberRange.NonNegative) is { } end
            ? new CssListValue(CssListSeparator.Space, [start, end])
            : null;
    }

    public CssKeywordValue? ReadFontStretchKeyword()
    {
        if (_mode is CssValueMode.FontFace && ReadKeyword(CssValueKeyword.Auto) is { } automatic)
        {
            return automatic;
        }

        return ReadKeyword(
            CssValueKeyword.Normal,
            CssValueKeyword.UltraCondensed,
            CssValueKeyword.ExtraCondensed,
            CssValueKeyword.Condensed,
            CssValueKeyword.SemiCondensed,
            CssValueKeyword.SemiExpanded,
            CssValueKeyword.Expanded,
            CssValueKeyword.ExtraExpanded,
            CssValueKeyword.UltraExpanded);
    }

    public CssValue? ReadFontWeight()
    {
        var keyword = _mode is CssValueMode.FontFace
            ? ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.Bold, CssValueKeyword.Auto)
            : ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.Bold, CssValueKeyword.Bolder, CssValueKeyword.Lighter);
        if (keyword is not null)
        {
            return keyword;
        }

        var start = ReadFontWeightNumber();
        if (start is null || _mode is not CssValueMode.FontFace || _stream.IsAtEnd)
        {
            return start;
        }

        return ReadFontWeightNumber() is { } end
            ? new CssListValue(CssListSeparator.Space, [start, end])
            : null;
    }

    public CssValue? ReadFontFeatureSettings()
    {
        return ReadFontSettings(() => ReadInteger() ?? ReadFontSwitch(), false);
    }

    private CssValue? ReadFontVariationSettings()
    {
        return ReadFontSettings(() => ReadNumber(CssNumberRange.All), true);
    }

    // In "@font-face", the number of a setting is optional in Chromium.
    public CssValue? ReadFontFaceVariationSettings()
    {
        return ReadFontSettings(() => ReadNumber(CssNumberRange.All) ?? ReadFontSwitch(), true);
    }

    // The colors of a color font
    private CssValue? ReadFontPalette()
    {
        return PeekFunction() is CssValueKeyword.PaletteMix
            ? ReadFunction(ReadPaletteMix)
            : (CssValue?)ReadKeyword(CssValueKeyword.Normal, CssValueKeyword.Light, CssValueKeyword.Dark) ?? ReadDashedName();

        CssPaletteMixValue? ReadPaletteMix()
        {
            return ReadColorInterpolation(out var interpolation)
                && interpolation is not null
                && SkipComma()
                && ReadMixedPalette(out var firstPercentage) is { } first
                && SkipComma()
                && ReadMixedPalette(out var secondPercentage) is { } second
                ? new CssPaletteMixValue(interpolation.Value, first, firstPercentage, second, secondPercentage)
                : null;
        }

        // The percentage can be on both sides of the palette.
        CssValue? ReadMixedPalette(out CssValue? percentage)
        {
            var palette = ReadFontPalette();
            percentage = ReadPercentage(CssNumberRange.All);
            palette ??= ReadFontPalette();
            return percentage is CssNumericValue { Number: < 0 or > FullPercentage }
                ? null
                : palette;
        }
    }

    // A calculation is always possible, because its result is not known yet.
    private static bool IsPossibleSlant(CssValue angle)
    {
        return angle is not CssNumericValue { Number: < -MaximumSlant or > MaximumSlant };
    }

    private static bool IsZero(CssValue value)
    {
        return value is CssNumericValue { Number: 0 };
    }

    // The value "0" in "font: 0/0" is a size, so that the number has to be checked first.
    private CssValue? ReadFontWeightNumber()
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Number && token.Number is < MinimumFontWeight or > MaximumFontWeight
            ? null
            : ReadNumber(CssNumberRange.NonNegative);
    }

    private CssValue? ReadFontSettings(Func<CssValue?> readNumber, bool areVariations)
    {
        if (ReadKeyword(CssValueKeyword.Normal) is { } normal)
        {
            return normal;
        }

        var values = ImmutableArray.CreateBuilder<CssValue>();
        do
        {
            if (_stream.Peek().Kind is not CssTokenKind.String || !IsFontTag(_stream.Peek().Text.Span))
            {
                return null;
            }

            var tag = _stream.ReadAndSkipWhiteSpace().Text.ToString();
            if (readNumber() is not { } value)
            {
                return null;
            }

            values.Add(new CssFontSettingValue(tag, value, areVariations));
        }
        while (SkipComma());

        return new CssListValue(CssListSeparator.Comma, values.DrainToImmutable());
    }

    // The words "on" and "off" stand for numbers. If both are missing, the setting is on.
    private CssNumericValue ReadFontSwitch()
    {
        var number = ReadKeyword(CssValueKeyword.On, CssValueKeyword.Off) is { Keyword: CssValueKeyword.Off }
            ? 0
            : 1;
        return CssNumericValue.Create(number, CssUnit.Integer);
    }

    private static bool IsFontTag(ReadOnlySpan<char> text)
    {
        return text.Length == FontTagLength && !text.ContainsAnyExceptInRange(' ', '~');
    }
}
