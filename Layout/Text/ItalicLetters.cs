// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Text;

namespace HyperText.Layout.Text;

// The italic letters that Unicode has for formulas. A variable such as "x" uses them instead of an
// italic font.
internal static class ItalicLetters
{
    private const int CapitalLatin = 0x1D434;
    private const int SmallLatin = 0x1D44E;
    private const int CapitalGreek = 0x1D6E2;
    private const int SmallGreek = 0x1D6FC;

    // The place of the letter "h" is empty, because the sign for Planck's constant already existed.
    private const int PlanckConstant = 0x210E;

    // Returns the text itself if it is not a single letter that has an italic form.
    public static string Transform(string text)
    {
        if (text.Length != 1 || char.IsSurrogate(text[0]))
        {
            return text;
        }

        var letter = Find(text[0]);
        return letter == text[0]
            ? text
            : new Rune(letter).ToString();
    }

    private static int Find(char letter)
    {
        const char FinalTheta = '\u03A2';
        switch (letter)
        {
            case 'h':
                return PlanckConstant;
            case >= 'A' and <= 'Z':
                return CapitalLatin + letter - 'A';
            case >= 'a' and <= 'z':
                return SmallLatin + letter - 'a';
            case FinalTheta:
                return letter;
            case >= '\u0391' and <= '\u03A9':
                return CapitalGreek + letter - '\u0391';
            case >= '\u03B1' and <= '\u03C9':
                return SmallGreek + letter - '\u03B1';
        }

        return letter switch
        {
            // The letters "i" and "j" that lack a dot
            '\u0131' => 0x1D6A4,
            '\u0237' => 0x1D6A5,

            // Other forms of Greek letters, and signs that look like some of them
            '\u03F4' => 0x1D6F3,
            '\u2207' => 0x1D6FB,
            '\u2202' => 0x1D715,
            '\u03F5' => 0x1D716,
            '\u03D1' => 0x1D717,
            '\u03F0' => 0x1D718,
            '\u03D5' => 0x1D719,
            '\u03F1' => 0x1D71A,
            '\u03D6' => 0x1D71B,
            _ => letter,
        };
    }
}
