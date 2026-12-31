// Copyright 2016 Google Inc.
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;

namespace HyperText.Parsing;

// Finds out whether a byte is part of a tag, a title or a script. Those often have another encoding
// than the text.
internal static class TagTextScanner
{
    private const int MaximumDistance = 192;

    // The bytes that can stop the search backwards.
    private static ReadOnlySpan<byte> Delimiters => "<>/"u8;

    // The limit is the end of the part of the text that is searched.
    public static bool IsInsideTag(ReadOnlySpan<byte> text, int position, int limit)
    {
        var start = Math.Max(0, position - MaximumDistance);
        var end = position;
        while (true)
        {
            var index = start + text[start..end].LastIndexOfAny(Delimiters);
            if (index < start)
            {
                return false;
            }

            switch (text[index])
            {
                case (byte)'<':
                    return true;
                case (byte)'>':
                    return IsStartOfTitleOrScript(text[..index]);

                // A comment in a script. Any other slash is ignored.
                case (byte)'/' when index + 1 < limit && text[index + 1] is (byte)'*':
                    return true;
            }

            end = index;
        }
    }

    // Returns the position after the next tag delimiter. If the rest lacks one, the result is the
    // position after the pair.
    public static int FindTagEnd(ReadOnlySpan<byte> text, int position, int limit)
    {
        var rest = text[(position + 1)..(limit + 1)];
        var index = rest.IndexOfAny((byte)'<', (byte)'>');
        return index < 0
            ? position + 2
            : position + 1 + index + 1;
    }

    // The text ends before the ">" of the start tag. The end of a script tag is usually the type
    // "javascript". As in Chromium, a capital "S" does not count there.
    private static bool IsStartOfTitleOrScript(ReadOnlySpan<byte> text)
    {
        return EndsWithIgnoreCase(text, "<title"u8)
            || (EndsWithIgnoreCase(text, "script"u8) && text[^"script".Length] is (byte)'s');
    }

    private static bool EndsWithIgnoreCase(ReadOnlySpan<byte> text, ReadOnlySpan<byte> end)
    {
        return text.Length >= end.Length && Ascii.EqualsIgnoreCase(text[^end.Length..], end);
    }
}
