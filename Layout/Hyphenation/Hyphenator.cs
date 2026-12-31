// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Styles;
using HyperText.Layout.Text;
using HyperText.Style;

namespace HyperText.Layout.Hyphenation;

// Finds the places where a word can break with a hyphen, for "hyphens: auto". A word can have
// punctuation marks around it.
internal sealed class Hyphenator
{
    // The limits for "auto" in the property "hyphenate-limit-chars"
    private const int UsualMinimumPrefix = 2;
    private const int UsualMinimumSuffix = 2;
    private const int UsualMinimumLength = 5;

    // Longer words are rare, and get an array.
    private const int MaximumStackLength = 128;

    private readonly HyphenationPatterns _patterns;
    private readonly int _minimumPrefix;
    private readonly int _minimumSuffix;
    private readonly int _minimumLength;

    // As in Chrome, English words with a capital letter at the start never break.
    private readonly bool _skipsCapitalizedWords;

    private Hyphenator(HyphenationPatterns patterns, int minimumPrefix, int minimumSuffix, int minimumLength)
    {
        _patterns = patterns;
        _minimumPrefix = minimumPrefix;
        _minimumSuffix = minimumSuffix;
        _minimumLength = Math.Max(minimumLength, minimumPrefix + minimumSuffix);
        _skipsCapitalizedWords = patterns.Language.StartsWith("en", StringComparison.Ordinal);
    }

    // Returns null if words with this style do not break, or if their language is not known.
    public static Hyphenator? Create(ComputedStyle style)
    {
        if (style.Text.Hyphens is not CssValueKeyword.Auto || HyphenationLanguages.Find(style.Language) is not { } patterns)
        {
            return null;
        }

        var limits = style.Text.HyphenateLimitChars;
        var length = ReadLimit(limits, 0) ?? UsualMinimumLength;
        var prefix = ReadLimit(limits, 1);
        var suffix = ReadLimit(limits, 2) ?? prefix ?? UsualMinimumSuffix;
        return new Hyphenator(patterns, prefix ?? UsualMinimumPrefix, suffix, length);
    }

    // The last place at or before the position, or zero.
    public int FindPrevious(ReadOnlySpan<char> text, int position)
    {
        var places = FindAll(text);
        foreach (var place in places)
        {
            if (place <= position)
            {
                return place;
            }
        }

        return 0;
    }

    // The first place at or after the position, or zero.
    public int FindNext(ReadOnlySpan<char> text, int position)
    {
        var places = FindAll(text);
        for (var i = places.Count - 1; i >= 0; i--)
        {
            if (places[i] >= position)
            {
                return places[i];
            }
        }

        return 0;
    }

    // All places in the text, from its end to its start
    public List<int> FindAll(ReadOnlySpan<char> text)
    {
        var word = FindWord(text, out var start);
        var places = new List<int>();
        if (word.Length < _minimumLength || (_skipsCapitalizedWords && char.IsUpper(word[0])))
        {
            return places;
        }

        var breaks = word.Length <= MaximumStackLength
            ? stackalloc bool[word.Length]
            : new bool[word.Length];
        _patterns.FindBreaks(word, breaks);
        for (var i = word.Length - _minimumSuffix; i >= _minimumPrefix; i--)
        {
            if (breaks[i])
            {
                places.Add(start + i);
            }
        }

        return places;
    }

    // The value is one number or a list. Null is the word "auto", or a number that is not there.
    private static int? ReadLimit(CssValue limits, int index)
    {
        var value = limits;
        if (limits is CssListValue list)
        {
            if (index >= list.Values.Length)
            {
                return null;
            }

            value = list.Values[index];
        }
        else if (index > 0)
        {
            return null;
        }

        return value is CssNumericValue number
            ? (int)number.Number
            : null;
    }

    // Removes spaces and punctuation marks from both ends.
    private static ReadOnlySpan<char> FindWord(ReadOnlySpan<char> text, out int start)
    {
        start = 0;
        while (!text.IsEmpty)
        {
            Rune.DecodeFromUtf16(text, out var character, out var length);
            if (!CanPrecedeWord(character))
            {
                break;
            }

            start += length;
            text = text[length..];
        }

        while (!text.IsEmpty)
        {
            Rune.DecodeLastFromUtf16(text, out var character, out var length);
            if (!CanFollowWord(character))
            {
                break;
            }

            text = text[..^length];
        }

        return text;
    }

    private static bool CanPrecedeWord(Rune character)
    {
        const int NoBreakSpace = 0xA0;
        return character.Value is ' ' or '\t' or '\n' or NoBreakSpace
            || LineBreakClasses.Find(character.Value) is LineBreakClass.OpenPunctuation or LineBreakClass.Quotation;
    }

    private static bool CanFollowWord(Rune character)
    {
        return Rune.GetUnicodeCategory(character) is UnicodeCategory.SpaceSeparator
            or UnicodeCategory.Control
            or UnicodeCategory.ConnectorPunctuation
            or UnicodeCategory.DashPunctuation
            or UnicodeCategory.OpenPunctuation
            or UnicodeCategory.ClosePunctuation
            or UnicodeCategory.InitialQuotePunctuation
            or UnicodeCategory.FinalQuotePunctuation
            or UnicodeCategory.OtherPunctuation;
    }
}
