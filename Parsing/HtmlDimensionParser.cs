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
using System.Globalization;
using HyperText.Dom;

namespace HyperText.Parsing;

// Parses the lengths of old attributes such as width: a number that a percent sign can follow. Any
// other text after the number is ignored, so "200px" and "200in" are both 200 pixels.
internal static class HtmlDimensionParser
{
    // The result is false for a value that is ignored.
    public static bool Parse(ReadOnlySpan<char> text, out HtmlDimension dimension)
    {
        dimension = default;
        var value = AsciiWhiteSpace.TrimStart(text);
        var length = CountDigits(value);
        if (length == 0)
        {
            return false;
        }

        if (value[length..] is ['.', ..])
        {
            length++;
            length += CountDigits(value[length..]);
        }

        // An asterisk is the unit of <frameset>. Chromium ignores such a value here, unlike the
        // standard.
        var rest = value[length..];
        if (rest is ['*', ..])
        {
            return false;
        }

        var unit = rest is ['%', ..]
            ? HtmlDimensionUnit.Percent
            : HtmlDimensionUnit.Pixels;
        var number = double.Parse(value[..length], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        dimension = new HtmlDimension(Math.Min(number, double.MaxValue), unit);
        return true;
    }

    private static int CountDigits(ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExceptInRange('0', '9');
        return length < 0
            ? text.Length
            : length;
    }
}
