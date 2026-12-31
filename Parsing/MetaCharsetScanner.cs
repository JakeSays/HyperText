/*
 * Copyright (C) 2010 Google Inc. All Rights Reserved.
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

using HyperText.Dom;

namespace HyperText.Parsing;

// Searches the start of a message for a <meta> tag that declares the encoding.
internal static class MetaCharsetScanner
{
    // The search covers this much even if the head ends earlier, because many pages have the tag in
    // the wrong place.
    private const int MinimumLength = 1024;

    // Each character of the markup stands for one byte.
    public static CharacterEncoding? FindEncoding(string markup)
    {
        var tokenizer = new HtmlTokenizer(markup);
        var isInHead = true;
        while (isInHead || tokenizer.Position < MinimumLength)
        {
            var token = tokenizer.ReadToken();
            if (token.Kind is HtmlTokenKind.EndOfFile)
            {
                return null;
            }

            if (token.Kind is not (HtmlTokenKind.StartTag or HtmlTokenKind.EndTag))
            {
                continue;
            }

            var isStart = token.Kind is HtmlTokenKind.StartTag;
            var tag = HtmlElementNames.Find(token.Name)?.Tag ?? HtmlTag.Unknown;
            if (isStart)
            {
                tokenizer.SetStateAfterStartTag(tag, false);
            }

            if (isStart && tag is HtmlTag.Meta && MetaCharsetAttributes.FindEncoding(token) is { } encoding)
            {
                return encoding;
            }

            isInHead = isInHead && IsHeadTag(tag, isStart);
        }

        return null;
    }

    // The end tag of the head does not count, because some pages have two heads.
    private static bool IsHeadTag(HtmlTag tag, bool isStart)
    {
        return tag is HtmlTag.Script or HtmlTag.Noscript or HtmlTag.Style or HtmlTag.Link or HtmlTag.Meta or HtmlTag.Object or HtmlTag.Title or HtmlTag.Base
            || (isStart && tag is HtmlTag.Html or HtmlTag.Head);
    }
}
