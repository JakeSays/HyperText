/*
 * Copyright (C) 2008 Apple Inc. All Rights Reserved.
 * Copyright (C) 2009 Torch Mobile, Inc. http://www.torchmobile.com/
 * Copyright (C) 2010 Google, Inc. All Rights Reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1. Redistributions of source code must retain the above copyright
 *    notice, this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright
 *    notice, this list of conditions and the following disclaimer in the
 *    documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;

namespace HyperText.Parsing;

/// <summary>
/// Reads character references such as <c>&amp;amp;</c>, <c>&amp;#233;</c> and <c>&amp;#xE9;</c>
/// with the rules of HTML.
/// </summary>
public static class CharacterReferenceReader
{
    private const char Terminator = ';';
    private const int DecimalBase = 10;
    private const int HexadecimalBase = 16;
    private const int MaximumCodePoint = 0x10FFFF;
    private const int FirstWindowsCodePoint = 0x80;

    // The code points 80 to 9F are control characters, but pages use them with their windows-1252
    // meaning.
    private static ReadOnlySpan<char> WindowsCharacters =>
    [
        '\u20AC', '\u0081', '\u201A', '\u0192', '\u201E', '\u2026', '\u2020', '\u2021',
        '\u02C6', '\u2030', '\u0160', '\u2039', '\u0152', '\u008D', '\u017D', '\u008F',
        '\u0090', '\u2018', '\u2019', '\u201C', '\u201D', '\u2022', '\u2013', '\u2014',
        '\u02DC', '\u2122', '\u0161', '\u203A', '\u0153', '\u009D', '\u017E', '\u0178',
    ];

    /// <summary>Reads the reference after an ampersand.</summary>
    /// <param name="text">
    /// The text after the ampersand. It can be longer than the reference. The semicolon at the end
    /// of a reference can be missing, except after a name that always needs it.
    /// </param>
    /// <param name="isInAttribute">
    /// Whether the text is the value of an attribute. There, <c>&amp;copy=1</c> is a part of a URI
    /// and not a reference.
    /// </param>
    /// <param name="reference">The reference, if there is one.</param>
    /// <returns>
    /// True if the text starts with a reference, and false if the ampersand is ordinary text.
    /// </returns>
    public static bool Read(ReadOnlySpan<char> text, bool isInAttribute, out CharacterReference reference)
    {
        return text is ['#', ..]
            ? ReadNumeric(text, out reference)
            : ReadNamed(text, isInAttribute, out reference);
    }

    private static bool ReadNamed(ReadOnlySpan<char> text, bool isInAttribute, out CharacterReference reference)
    {
        reference = default;
        var node = CharacterReferenceNode.Root;
        var match = node;
        var matchLength = 0;

        // The longest reference wins: "&notin;" is a reference of its own, and "&notit;" is "&not"
        // followed by text.
        for (var index = 0; index < text.Length; index++)
        {
            if (!node.FindChild(text[index], out var child))
            {
                break;
            }

            node = child;
            if (!node.Text.IsEmpty)
            {
                match = node;
                matchLength = index + 1;
            }
        }

        if (matchLength == 0)
        {
            return false;
        }

        // URIs such as "?a=1&copy=2" are common in attributes, and nobody means the copyright sign
        // there.
        if (isInAttribute && text[matchLength - 1] is not Terminator && ContinuesParameter(text[matchLength..]))
        {
            return false;
        }

        var second = match.Text is [_, var character]
            ? character
            : '\0';
        reference = new CharacterReference(matchLength, match.Text[0], second);
        return true;
    }

    private static bool ContinuesParameter(ReadOnlySpan<char> text)
    {
        return text is [var next, ..] && (next is '=' || char.IsAsciiLetterOrDigit(next));
    }

    private static bool ReadNumeric(ReadOnlySpan<char> text, out CharacterReference reference)
    {
        var isHexadecimal = text is [_, 'x' or 'X', ..];
        var numberBase = isHexadecimal
            ? HexadecimalBase
            : DecimalBase;
        var firstDigit = isHexadecimal
            ? 2
            : 1;
        var index = firstDigit;
        var codePoint = 0;
        while (index < text.Length && IsDigit(text[index], isHexadecimal))
        {
            // Staying just above the maximum keeps a long number from overflowing.
            var nextCodePoint = (codePoint * numberBase) + GetDigitValue(text[index]);
            codePoint = Math.Min(nextCodePoint, MaximumCodePoint + 1);
            index++;
        }

        if (index == firstDigit)
        {
            reference = default;
            return false;
        }

        if (index < text.Length && text[index] is Terminator)
        {
            index++;
        }

        reference = CreateNumeric(index, codePoint);
        return true;
    }

    private static bool IsDigit(char character, bool isHexadecimal)
    {
        return isHexadecimal
            ? char.IsAsciiHexDigit(character)
            : char.IsAsciiDigit(character);
    }

    private static int GetDigitValue(char digit)
    {
        return char.IsAsciiDigit(digit)
            ? digit - '0'
            : char.ToLowerInvariant(digit) - 'a' + DecimalBase;
    }

    private static CharacterReference CreateNumeric(int length, int codePoint)
    {
        // This also covers surrogates and everything above the maximum.
        if (codePoint == 0 || !Rune.IsValid(codePoint))
        {
            return new CharacterReference(length, HtmlTokenizer.ReplacementCharacter, '\0');
        }

        var windowsIndex = codePoint - FirstWindowsCodePoint;
        if (windowsIndex >= 0 && windowsIndex < WindowsCharacters.Length)
        {
            return new CharacterReference(length, WindowsCharacters[windowsIndex], '\0');
        }

        Span<char> units = stackalloc char[2];
        var unitCount = new Rune(codePoint).EncodeToUtf16(units);
        var second = unitCount == units.Length
            ? units[1]
            : '\0';
        return new CharacterReference(length, units[0], second);
    }
}
