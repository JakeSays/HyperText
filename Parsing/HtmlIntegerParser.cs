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
using HyperText.Dom;

namespace HyperText.Parsing;

// Parses the whole numbers of attributes such as start, border and colspan. Text after the number
// is ignored.
internal static class HtmlIntegerParser
{
    // The result is false for a value that is ignored.
    public static bool Parse(ReadOnlySpan<char> text, out int value)
    {
        value = 0;
        if (!ReadNumber(text, out var number) || number is < int.MinValue or > int.MaxValue)
        {
            return false;
        }

        value = (int)number;
        return true;
    }

    // The result is false for a value that is ignored.
    public static bool ParseNonNegative(ReadOnlySpan<char> text, out uint value)
    {
        value = 0;
        if (!ReadNumber(text, out var number) || number is < 0 or > uint.MaxValue)
        {
            return false;
        }

        value = (uint)number;
        return true;
    }

    // For attributes that use the nearest allowed value in place of one that is too small or too
    // large. The result is false for a value that is ignored, such as a negative number.
    public static bool ParseClamped(ReadOnlySpan<char> text, int minimum, int maximum, out int value)
    {
        value = minimum;
        if (!ReadNumber(text, out var number) || number < 0)
        {
            return false;
        }

        value = (int)Math.Clamp(number, minimum, maximum);
        return true;
    }

    // A number outside of the range of all callers ends up as some other number outside of it.
    private static bool ReadNumber(ReadOnlySpan<char> text, out long number)
    {
        number = 0;
        var value = AsciiWhiteSpace.TrimStart(text);
        var isNegative = value is ['-', ..];
        var digits = value is ['+' or '-', ..]
            ? value[1..]
            : value;
        if (digits is not [>= '0' and <= '9', ..])
        {
            return false;
        }

        foreach (var character in digits)
        {
            if (!char.IsAsciiDigit(character) || number > uint.MaxValue)
            {
                break;
            }

            number = number * 10 + character - '0';
        }

        if (isNegative)
        {
            number = -number;
        }

        return true;
    }
}
