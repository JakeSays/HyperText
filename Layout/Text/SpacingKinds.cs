// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Layout.Text;

// Finds the class of a character for the property "text-autospace".
internal static class SpacingKinds
{
    // The first character with the class "Wide"
    private const char FirstIdeograph = '\u02C7';

    private static readonly Lazy<CharacterRanges> Ideographs = new(static () => Load("SpacedIdeographs.txt"));
    private static readonly Lazy<CharacterRanges> UnspacedLetters = new(static () => Load("UnspacedLetters.txt"));

    // The variants of Chinese, from the registry of languages at
    // https://www.iana.org/assignments/language-subtag-registry.
    private static readonly HashSet<string> ChineseLanguages = new(StringComparer.OrdinalIgnoreCase)
    {
        "cdo", "cjy", "cmn", "cnp", "cpx", "csp", "czh", "czo", "gan", "hak", "hnm", "hsn", "luh", "lzh", "mnp", "nan", "sjc", "wuu", "yue", "zh",
    };

    public static bool IsChinese(string language)
    {
        var end = language.IndexOf('-');
        var name = end < 0
            ? language
            : language[..end];
        return ChineseLanguages.Contains(name);
    }

    // A fast check that excludes nearly every text that lacks ideographs.
    public static bool CanHaveIdeographs(string text)
    {
        // Between these characters are many signs that other texts have, too, such as quotation
        // marks.
        const char FirstSkipped = '\u1200';
        const char LastSkipped = '\u3004';
        const char ObjectReplacement = '\uFFFC';
        foreach (var character in text)
        {
            if (character >= FirstIdeograph && character is not ((>= FirstSkipped and <= LastSkipped) or ObjectReplacement))
            {
                return true;
            }
        }

        return false;
    }

    // Accents do not have a class of their own, because they belong to the letter before them.
    public static bool IsAccent(Rune character)
    {
        return Rune.GetUnicodeCategory(character)
            is UnicodeCategory.NonSpacingMark
            or UnicodeCategory.EnclosingMark
            or UnicodeCategory.SpacingCombiningMark;
    }

    public static SpacingKind Find(Rune character)
    {
        if (character.Value >= FirstIdeograph && Ideographs.Value.Contains(character.Value))
        {
            return SpacingKind.Wide;
        }

        switch (Rune.GetUnicodeCategory(character))
        {
            case UnicodeCategory.UppercaseLetter:
            case UnicodeCategory.LowercaseLetter:
            case UnicodeCategory.TitlecaseLetter:
            case UnicodeCategory.ModifierLetter:
            case UnicodeCategory.OtherLetter:
            case UnicodeCategory.DecimalDigitNumber:
                return IsUnspaced(character)
                    ? SpacingKind.Other
                    : SpacingKind.Narrow;
            case UnicodeCategory.OtherPunctuation:
                return IsUnspaced(character) || character.Value is '"' or '\'' or '*' or '/' or '\u00B7' or '\u2020' or '\u2021' or '\u2026'
                    ? SpacingKind.Other
                    : SpacingKind.Conditional;
            default:
                // Symbols and all other signs do not get a space.
                return SpacingKind.Other;
        }
    }

    private static bool IsUnspaced(Rune character)
    {
        return character.Value >= FirstIdeograph && UnspacedLetters.Value.Contains(character.Value);
    }

    private static CharacterRanges Load(string name)
    {
        return CharacterRanges.Load(typeof(SpacingKinds).Assembly, name);
    }
}
