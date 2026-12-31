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
using System.Collections.Immutable;
using System.Globalization;

namespace HyperText.Parsing;

// Parses the sizes of all rows or columns of a <frameset>, such as "100,25%,*,2*".
internal static class HtmlDimensionListParser
{
    // Chromium includes the vertical tab here, unlike for other values.
    private const string Spaces = " \t\n\v\f\r";

    private static readonly HtmlDimension EmptyShare = new(0, HtmlDimensionUnit.Share);

    public static ImmutableArray<HtmlDimension> Parse(ReadOnlySpan<char> text)
    {
        var list = text is [.., ',']
            ? text[..^1]
            : text;
        if (list.IsEmpty)
        {
            return [];
        }

        var dimensions = ImmutableArray.CreateBuilder<HtmlDimension>();
        foreach (var part in list.Split(','))
        {
            dimensions.Add(ParsePart(list[part]));
        }

        return dimensions.ToImmutable();
    }

    private static HtmlDimension ParsePart(ReadOnlySpan<char> text)
    {
        var rest = text.TrimStart(Spaces);
        if (rest.IsEmpty)
        {
            return EmptyShare;
        }

        var value = 0.0;
        var length = CountDigits(rest);
        if (length > 0)
        {
            if (!uint.TryParse(rest[..length], NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                return EmptyShare;
            }

            value = number;
            rest = rest[length..];
            if (rest is ['.', ..])
            {
                rest = rest[1..];
                if (!ReadFraction(ref rest, out var fraction))
                {
                    return EmptyShare;
                }

                value += fraction;
            }
        }

        var unit = rest.TrimStart(Spaces) switch
        {
            ['*', ..] => HtmlDimensionUnit.Share,
            ['%', ..] => HtmlDimensionUnit.Percent,
            _ => HtmlDimensionUnit.Pixels,
        };
        return new HtmlDimension(value, unit);
    }

    // Spaces between the digits do not count. The result is false if there are more digits than
    // Chromium supports.
    private static bool ReadFraction(ref ReadOnlySpan<char> text, out double fraction)
    {
        var digits = 0L;
        var divisor = 1.0;
        while (text is [>= '0' and <= '9' or ' ' or (>= '\t' and <= '\r'), ..])
        {
            if (char.IsAsciiDigit(text[0]))
            {
                digits = Math.Min(digits * 10 + text[0] - '0', uint.MaxValue + 1L);
                divisor *= 10;
            }

            text = text[1..];
        }

        fraction = digits / divisor;
        return digits <= uint.MaxValue;
    }

    private static int CountDigits(ReadOnlySpan<char> text)
    {
        var length = text.IndexOfAnyExceptInRange('0', '9');
        return length < 0
            ? text.Length
            : length;
    }
}
