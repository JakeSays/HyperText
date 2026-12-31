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

namespace HyperText.Parsing;

// Finds the encoding in the attributes of a <meta> tag. There are two forms, <meta charset="utf-8">
// and <meta http-equiv="Content-Type" content="text/html; charset=utf-8">.
internal static class MetaCharsetAttributes
{
    private const string Charset = "charset";

    public static CharacterEncoding? FindEncoding(HtmlToken token)
    {
        var isContentType = false;
        var hasCharset = false;
        var label = ReadOnlySpan<char>.Empty;
        for (var i = 0; i < token.AttributeCount; i++)
        {
            var name = token.GetAttributeName(i);
            var value = token.GetAttributeValue(i);
            if (name is "http-equiv")
            {
                isContentType = isContentType || value.Equals("content-type", StringComparison.OrdinalIgnoreCase);
            }
            else if (name is Charset)
            {
                hasCharset = true;
                label = value;
            }
            else if (name is "content" && !hasCharset)
            {
                label = FindLabel(value);
            }
        }

        if (!hasCharset && !isContentType)
        {
            return null;
        }

        var encoding = EncodingRegistry.FindMarkupEncoding(label);
        return encoding is CharacterEncoding.XUserDefined
            ? CharacterEncoding.Windows1252
            : encoding;
    }

    // Control characters count as spaces here.
    public static ReadOnlySpan<char> SkipSpaces(ReadOnlySpan<char> text)
    {
        var start = 0;
        while (start < text.Length && text[start] <= ' ')
        {
            start++;
        }

        return text[start..];
    }

    // Finds the label in a text such as "text/html; charset=utf-8".
    private static ReadOnlySpan<char> FindLabel(ReadOnlySpan<char> value)
    {
        var rest = value;
        while (true)
        {
            var index = rest.IndexOf(Charset, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return [];
            }

            rest = SkipSpaces(rest[(index + Charset.Length)..]);
            if (rest is not ['=', ..])
            {
                continue;
            }

            rest = SkipSpaces(rest[1..]);
            if (rest is not ['"' or '\'', ..])
            {
                var end = FindUnquotedEnd(rest);
                return rest[..end];
            }

            // If the closing quote is missing, the declaration does not count.
            var quote = rest[0];
            var length = rest[1..].IndexOf(quote);
            return length < 0
                ? []
                : rest.Slice(1, length);
        }
    }

    private static int FindUnquotedEnd(ReadOnlySpan<char> text)
    {
        var end = 0;
        while (end < text.Length && text[end] is > ' ' and not ('"' or '\'' or ';'))
        {
            end++;
        }

        return end;
    }
}
