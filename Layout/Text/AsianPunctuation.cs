// Copyright 2024 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;

namespace HyperText.Layout.Text;

// Finds the punctuation marks of Chinese and Japanese. Most of them are only visible in one half of
// a square, and two of them in a row or one at the edge of a line do not need the other half.
internal static class AsianPunctuation
{
    // Whether the text contains characters that are possibly narrower beside others. Most texts do
    // not, so this check has to be fast.
    public static bool CanChange(ReadOnlySpan<char> text)
    {
        const char FirstMark = '\u2018';
        const char LastMark = '\u301F';
        const char FirstWideMark = '\uFF08';
        const char LastWideMark = '\uFF60';
        return text.ContainsAnyInRange(FirstMark, LastMark) || text.ContainsAnyInRange(FirstWideMark, LastWideMark);
    }

    public static PunctuationKind GetKind(char character)
    {
        switch (character)
        {
            case < '\u00B7':
                // These are the usual parentheses.
                return character switch
                {
                    '(' => PunctuationKind.NarrowOpen,
                    '[' => PunctuationKind.NarrowOpen,
                    '{' => PunctuationKind.NarrowOpen,
                    ')' => PunctuationKind.NarrowClose,
                    ']' => PunctuationKind.NarrowClose,
                    '}' => PunctuationKind.NarrowClose,
                    _ => PunctuationKind.Other,
                };
            case '\u2018':
            case '\u201C':
                return PunctuationKind.OpenQuote;
            case '\u2019':
            case '\u201D':
                return PunctuationKind.CloseQuote;
            case '\u00B7':
            case '\u2027':
            case '\u3000':
            case '\u30FB':
                return PunctuationKind.Middle;
            case '\u3001':
            case '\u3002':
            case '\uFF0C':
            case '\uFF0E':
                return PunctuationKind.Dot;
            case '\uFF1A':
                return PunctuationKind.Colon;
            case '\uFF1B':
                return PunctuationKind.Semicolon;
        }

        var isWide = character is (>= '\u3000' and <= '\u303F') or (>= '\uFF01' and <= '\uFF60');
        return char.GetUnicodeCategory(character) switch
        {
            UnicodeCategory.OpenPunctuation when isWide => PunctuationKind.Open,
            UnicodeCategory.OpenPunctuation => PunctuationKind.NarrowOpen,
            UnicodeCategory.ClosePunctuation when isWide => PunctuationKind.Close,
            UnicodeCategory.ClosePunctuation => PunctuationKind.NarrowClose,
            _ => PunctuationKind.Other,
        };
    }

    // Whether a character is narrow because of the one before it.
    public static bool IsNarrowAfter(PunctuationKind kind, PunctuationKind previous)
    {
        return kind is PunctuationKind.Open
            && previous is PunctuationKind.Open or PunctuationKind.Middle or PunctuationKind.Close or PunctuationKind.NarrowOpen;
    }

    // Whether a character is narrow because of the one after it.
    public static bool IsNarrowBefore(PunctuationKind kind, PunctuationKind next)
    {
        return kind is PunctuationKind.Close
            && next is PunctuationKind.Close or PunctuationKind.Middle or PunctuationKind.NarrowClose;
    }

    // Whether the left half of the character is empty, in some fonts at least.
    public static bool IsOpen(char character)
    {
        return GetKind(character) is PunctuationKind.Open or PunctuationKind.OpenQuote;
    }

    // Whether the right half of the character is empty, in some fonts at least. Chrome does not
    // check full stops and commas.
    public static bool IsClose(char character)
    {
        return GetKind(character) is PunctuationKind.Close or PunctuationKind.CloseQuote;
    }
}
