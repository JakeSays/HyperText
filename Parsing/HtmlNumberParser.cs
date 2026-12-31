/*
 * Copyright (C) 2010 Apple Inc. All rights reserved.
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions
 * are met:
 * 1.  Redistributions of source code must retain the above copyright
 *     notice, this list of conditions and the following disclaimer.
 * 2.  Redistributions in binary form must reproduce the above copyright
 *     notice, this list of conditions and the following disclaimer in the
 *     documentation and/or other materials provided with the distribution.
 *
 * THIS SOFTWARE IS PROVIDED BY APPLE INC. AND ITS CONTRIBUTORS ``AS IS'' AND
 * ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE IMPLIED
 * WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE ARE
 * DISCLAIMED. IN NO EVENT SHALL APPLE INC. OR ITS CONTRIBUTORS BE LIABLE FOR
 * ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR CONSEQUENTIAL
 * DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF SUBSTITUTE GOODS OR
 * SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS INTERRUPTION) HOWEVER
 * CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY,
 * OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Collections.Immutable;
using System.Globalization;
using HyperText.Dom;

namespace HyperText.Parsing;

// Parses numbers that can have a fraction and an exponent, such as the value of a meter or the
// corners of an image map.
internal static class HtmlNumberParser
{
    private const string ListDelimiters = " \t\n\f\r,;";

    // Text after the number is ignored. The result is false for a value that is ignored.
    public static bool Parse(ReadOnlySpan<char> text, out double value)
    {
        return ReadNumber(AsciiWhiteSpace.TrimStart(text), out value, out _);
    }

    // For values that must be a number and nothing else, such as the text of a number field.
    public static bool ParseStrict(ReadOnlySpan<char> text, out double value)
    {
        if (text is ['+', ..] or [.., '.'])
        {
            value = 0;
            return false;
        }

        return ReadNumber(text, out value, out var length) && length == text.Length;
    }

    // Spaces, commas and semicolons separate the numbers. A part that is not a number counts as
    // zero, so that the others keep their places.
    public static ImmutableArray<double> ParseList(ReadOnlySpan<char> text)
    {
        var numbers = ImmutableArray.CreateBuilder<double>();
        var rest = text.TrimStart(ListDelimiters);
        while (!rest.IsEmpty)
        {
            rest = SkipToNumber(rest);
            var length = rest.IndexOfAny(ListDelimiters);
            var part = length < 0
                ? rest
                : rest[..length];
            ReadNumber(part, out var number, out _);
            numbers.Add(number);
            rest = rest[part.Length..].TrimStart(ListDelimiters);
        }

        return numbers.ToImmutable();
    }

    private static ReadOnlySpan<char> SkipToNumber(ReadOnlySpan<char> text)
    {
        var length = 0;
        while (length < text.Length && !char.IsAsciiDigit(text[length]) && text[length] is not ('.' or '-') && !ListDelimiters.Contains(text[length]))
        {
            length++;
        }

        return text[length..];
    }

    // The value is zero if the result is false. A number that is too large for a double is ignored.
    private static bool ReadNumber(ReadOnlySpan<char> text, out double value, out int length)
    {
        value = 0;
        length = GetNumberLength(text);
        if (length == 0)
        {
            return false;
        }

        var number = double.Parse(text[..length], NumberStyles.Float, CultureInfo.InvariantCulture);
        if (!double.IsFinite(number))
        {
            return false;
        }

        // Negative zero becomes zero.
        value = number == 0
            ? 0
            : number;
        return true;
    }

    private static int GetNumberLength(ReadOnlySpan<char> text)
    {
        var position = text is ['+' or '-', ..]
            ? 1
            : 0;
        var start = position;
        position += CountDigits(text[position..]);
        var digitCount = position - start;
        if (position < text.Length && text[position] is '.')
        {
            var fractionDigitCount = CountDigits(text[(position + 1)..]);
            digitCount += fractionDigitCount;
            position += fractionDigitCount + 1;
        }

        if (digitCount == 0)
        {
            return 0;
        }

        // The "e" belongs to the number only if digits follow.
        if (position < text.Length && text[position] is 'e' or 'E')
        {
            var exponent = text[(position + 1)..];
            var signLength = exponent is ['+' or '-', ..]
                ? 1
                : 0;
            var exponentDigitCount = CountDigits(exponent[signLength..]);
            if (exponentDigitCount > 0)
            {
                position += 1 + signLength + exponentDigitCount;
            }
        }

        return position;
    }

    private static int CountDigits(ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExceptInRange('0', '9');
        return length < 0
            ? text.Length
            : length;
    }
}
