// Copyright 2020 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;

namespace HyperText.Layout.Formulas;

// Finds the category of an operator in the dictionary of the standard "MathML Core".
internal static class OperatorDictionary
{
    // The two characters that make the sign before them negative, as in "≠"
    private const char LongSlash = '\u0338';
    private const char LongLine = '\u20D2';

    // Operators with two characters have the numbers from here on. The dictionary does not contain
    // anything else in this range.
    private const char FirstPair = '\u0320';
    private const char LastOfFirstRange = '\u03FF';
    private const char FirstOfSecondRange = '\u2000';
    private const char LastOfSecondRange = '\u2BFF';

    // The key has 14 bits: 12 for the character, and two for the form.
    private const int RangeDistance = 0x1C00;
    private const int PrefixBit = 0x1000;
    private const int PostfixBit = 0x2000;
    private const int KeyMask = 0x3FFF;
    private const int CategoryShift = 12;

    // The Arabic signs that become as wide as the part below them
    private const int FirstArabicOperator = 0x1EEF0;
    private const int LastArabicOperator = 0x1EEF1;

    private static readonly string[] Pairs =
    [
        "!!", "!=", "&&", "**", "*=", "++", "+=", "--", "-=", "->", "//", "/=", ":=", "<=", "<>", "==", ">=", "||",
    ];

    // The upper bits of each number contain the category, and the others the key of the first
    // character in a range. The next number is the distance to the last one. The table is the
    // compact form of the dictionary in the standard.
    private static readonly ushort[] Ranges =
    [
        0x8025, 0, 0x802A, 0, 0x402B, 0, 0x402D, 0, 0x802E, 0, 0x402F, 0, 0x803F, 1, 0xC05C, 0, 0x805E, 0, 0xC05F, 0,
        0x40B1, 0, 0x80B7, 0, 0x80D7, 0, 0x40F7, 0, 0x4322, 0, 0x8323, 0, 0x832E, 0, 0x8422, 0, 0x8443, 0, 0x4444, 0,
        0xC461, 3, 0x0590, 5, 0x059A, 15, 0x05AA, 4, 0x05B0, 5, 0x05B9, 0, 0x05BC, 15, 0x05CC, 9, 0x05DA, 15, 0x05EA, 6,
        0x05F3, 12, 0xC606, 0, 0x4612, 4, 0x8617, 2, 0x4627, 3, 0x4636, 0, 0x4638, 0, 0x8640, 0, 0x468C, 2, 0x4693, 3,
        0x8697, 0, 0x4698, 0, 0x8699, 2, 0x469D, 2, 0x86A0, 1, 0x86BA, 0, 0x46BB, 2, 0x86C4, 3, 0x86C9, 3, 0x46CE, 1,
        0x46D2, 1, 0x8705, 1, 0x0B94, 0, 0x4B95, 2, 0x0B99, 0, 0x0B9B, 6, 0x0BA5, 1, 0x0BA8, 7, 0x0BB1, 0, 0x0BB3, 0,
        0x0BB5, 0, 0x0BB8, 0, 0x0BBA, 4, 0x8BCB, 0, 0x8BCD, 0, 0x0BF0, 1, 0x0BF4, 11, 0x0D00, 15, 0x0D10, 15, 0x0D20, 0,
        0x0D34, 3, 0x0D42, 15, 0x0D52, 15, 0x0D62, 15, 0x0D72, 3, 0x0D7C, 3, 0x4DB8, 0, 0x4DBC, 0, 0x4DC4, 1, 0x8DC6, 2,
        0x8DD4, 3, 0x8DE2, 0, 0x4DF5, 6, 0x8E1D, 1, 0x4E1F, 15, 0x8E2F, 8, 0x4E38, 2, 0x8E3B, 2, 0x4E3E, 0, 0x8E3F, 0,
        0x4E40, 15, 0x8E50, 0, 0x4E51, 15, 0x4E61, 2, 0x8E64, 1, 0x4EDB, 0, 0x8EDC, 1, 0x4EF6, 0, 0x4EFB, 0, 0x4EFD, 0,
        0x8EFE, 0, 0x0F04, 3, 0x0F0C, 5, 0x0F30, 14, 0x0F40, 12, 0x0F60, 5, 0x0F6A, 3, 0x0F70, 3, 0x0F7A, 3, 0x0F80, 7,
        0x0F95, 0, 0x0FA0, 15, 0x0FB8, 0, 0x1021, 0, 0x5028, 0, 0x102B, 0, 0x102D, 0, 0x505B, 0, 0x507B, 1, 0x10AC, 0,
        0x10B1, 0, 0x1331, 0, 0x5416, 0, 0x1418, 0, 0x141C, 0, 0x1600, 1, 0x1603, 1, 0x1607, 0, 0xD60F, 2, 0x1612, 1,
        0x161F, 3, 0x962B, 8, 0x1634, 1, 0x163C, 0, 0x16BE, 1, 0xD6C0, 3, 0x5708, 0, 0x570A, 0, 0x1710, 0, 0x1719, 0,
        0x5729, 0, 0x5B72, 0, 0x1B95, 1, 0x1BC0, 0, 0x5BE6, 0, 0x5BE8, 0, 0x5BEA, 0, 0x5BEC, 0, 0x5BEE, 0, 0x5D80, 0,
        0x5D83, 0, 0x5D85, 0, 0x5D87, 0, 0x5D89, 0, 0x5D8B, 0, 0x5D8D, 0, 0x5D8F, 0, 0x5D91, 0, 0x5D93, 0, 0x5D95, 0,
        0x5D97, 0, 0x5D99, 0, 0x1D9B, 15, 0x1DAB, 4, 0x5DD8, 0, 0x5DDA, 0, 0x5DFC, 0, 0xDE00, 10, 0x9E0B, 15, 0x9E1B, 1,
        0xDE1D, 1, 0x1EEC, 1, 0xDEFC, 0, 0xDEFF, 0, 0x2021, 1, 0x2025, 2, 0x6029, 0, 0x605D, 0, 0xA05E, 1, 0x2060, 0,
        0x607C, 1, 0xA07E, 0, 0x20A8, 0, 0xA0AF, 0, 0x20B0, 0, 0x20B2, 2, 0x20B8, 1, 0xA2C6, 1, 0xA2C9, 0, 0x22CA, 1,
        0xA2CD, 0, 0x22D8, 2, 0xA2DC, 0, 0x22DD, 0, 0xA2F7, 0, 0xA302, 0, 0x2311, 0, 0x2320, 0, 0x2325, 0, 0x2327, 0,
        0x2331, 0, 0x6416, 0, 0x2419, 2, 0x241D, 2, 0x2432, 5, 0xA43E, 0, 0x2457, 0, 0x24DB, 1, 0x6709, 0, 0x670B, 0,
        0xA722, 1, 0x672A, 0, 0xA7B4, 1, 0x27CD, 0, 0xA7DC, 5, 0x6B73, 0, 0x6BE7, 0, 0x6BE9, 0, 0x6BEB, 0, 0x6BED, 0,
        0x6BEF, 0, 0x6D80, 0, 0x6D84, 0, 0x6D86, 0, 0x6D88, 0, 0x6D8A, 0, 0x6D8C, 0, 0x6D8E, 0, 0x6D90, 0, 0x6D92, 0,
        0x6D94, 0, 0x6D96, 0, 0x6D98, 1, 0x6DD9, 0, 0x6DDB, 0, 0x6DFD, 0,
    ];

    public static OperatorCategory Find(string text, OperatorForm form)
    {
        if (text.Length == 2 && Rune.TryGetRuneAt(text, 0, out var first) && first.Value is FirstArabicOperator or LastArabicOperator)
        {
            return form is OperatorForm.Postfix
                ? OperatorCategory.I
                : OperatorCategory.None;
        }

        var character = FindCharacter(text);
        if (character == '\0')
        {
            return OperatorCategory.None;
        }

        // The table does not contain the operators with these properties, because there are only a
        // few of them.
        if (form is OperatorForm.Infix && character is '|' or '\u223C')
        {
            return OperatorCategory.Usual;
        }

        if (form is OperatorForm.Infix && character is ',' or ':' or ';')
        {
            return OperatorCategory.M;
        }

        return form is OperatorForm.Prefix && character is '\u2145' or '\u2146' or '\u2202' or (>= '\u221A' and <= '\u221C')
            ? OperatorCategory.L
            : FindInTable(character, form);
    }

    // The character that stands for the whole operator, or zero if the dictionary cannot contain it
    private static char FindCharacter(string text)
    {
        switch (text)
        {
            case [var single]:
                return single is >= FirstPair and <= LastOfFirstRange
                    ? '\0'
                    : single;
            case [var sign, LongSlash or LongLine]:
                return sign;
            default:
                var index = Array.BinarySearch(Pairs, text, StringComparer.Ordinal);
                return index >= 0
                    ? (char)(FirstPair + index)
                    : '\0';
        }
    }

    private static OperatorCategory FindInTable(char character, OperatorForm form)
    {
        int key = character;
        if (character is >= FirstOfSecondRange and <= LastOfSecondRange)
        {
            key -= RangeDistance;
        }
        else if (character > LastOfFirstRange)
        {
            return OperatorCategory.None;
        }

        key |= form switch
        {
            OperatorForm.Infix => 0,
            OperatorForm.Prefix => PrefixBit,
            OperatorForm.Postfix => PostfixBit,
            _ => throw new ArgumentOutOfRangeException(nameof(form), form, "The form is not defined."),
        };

        // Find the last range that starts at the key or before it.
        var low = 0;
        var high = Ranges.Length / 2;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if ((Ranges[middle * 2] & KeyMask) <= key)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        if (low == 0)
        {
            return OperatorCategory.None;
        }

        var range = Ranges[(low - 1) * 2];
        var length = Ranges[((low - 1) * 2) + 1];
        return key <= (range & KeyMask) + length
            ? GetCategory(range >> CategoryShift)
            : OperatorCategory.None;
    }

    // The number also contains the form, so categories with the same properties can have several
    // ones.
    private static OperatorCategory GetCategory(int number)
    {
        return number switch
        {
            0x0 => OperatorCategory.A,
            0x4 => OperatorCategory.B,
            0x8 => OperatorCategory.C,
            0x1 or 0x2 or 0xC => OperatorCategory.DEK,
            0x5 or 0x6 => OperatorCategory.FG,
            0x9 => OperatorCategory.H,
            0xA => OperatorCategory.I,
            0xD => OperatorCategory.J,
            _ => throw new ArgumentOutOfRangeException(nameof(number), number, "The table does not contain this category."),
        };
    }
}
