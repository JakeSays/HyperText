/*
 * Copyright (C) 2013 Google Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are
 * met:
 *
 *     * Redistributions of source code must retain the above copyright
 * notice, this list of conditions and the following disclaimer.
 *     * Redistributions in binary form must reproduce the above
 * copyright notice, this list of conditions and the following disclaimer
 * in the documentation and/or other materials provided with the
 * distribution.
 *     * Neither the name of Google Inc. nor the names of its
 * contributors may be used to endorse or promote products derived from
 * this software without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS
 * "AS IS" AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT
 * LIMITED TO, THE IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR
 * A PARTICULAR PURPOSE ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT
 * OWNER OR CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL,
 * SPECIAL, EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT
 * LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR SERVICES; LOSS OF USE,
 * DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY
 * THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;

namespace HyperText.Css.Syntax;

// The character classes of CSS Syntax. The standard replaces "\r" and "\f" with "\n" first. Here
// they stay in the text, so these methods include them.
internal static class CssCharacters
{
    // The difference between "A" and "a".
    private const int LowercaseBit = 0x20;

    public static bool IsNewLine(char character)
    {
        return character is '\n' or '\r' or '\f';
    }

    public static bool IsWhiteSpace(char character)
    {
        return character is ' ' or '\t' or '\n' or '\r' or '\f';
    }

    public static bool IsNameStart(char character)
    {
        return char.IsAsciiLetter(character) || character is '_' || !char.IsAscii(character);
    }

    public static bool IsName(char character)
    {
        return IsNameStart(character) || char.IsAsciiDigit(character) || character is '-';
    }

    // Whether a backslash and the next character are an escape sequence. NUL also stands for the
    // end of the text.
    public static bool IsEscape(char first, char second)
    {
        return first is '\\' && !IsNewLine(second);
    }

    public static bool IsNonPrintable(char character)
    {
        return character is <= '\b' or '\v' or (>= '\u000E' and <= '\u001F') or '\u007F';
    }

    // CSS only ignores the case of ASCII letters.
    public static string ToLowercase(string text)
    {
        return text.AsSpan().ContainsAnyInRange('A', 'Z')
            ? string.Create(text.Length, text, (output, source) => ToLowercase(source, output))
            : text;
    }

    public static void ToLowercase(ReadOnlySpan<char> source, Span<char> output)
    {
        for (var i = 0; i < source.Length; i++)
        {
            output[i] = char.IsAsciiLetterUpper(source[i])
                ? (char)(source[i] | LowercaseBit)
                : source[i];
        }
    }

    public static ReadOnlySpan<char> TrimWhiteSpace(ReadOnlySpan<char> text)
    {
        return text.Trim(" \t\n\r\f");
    }
}
