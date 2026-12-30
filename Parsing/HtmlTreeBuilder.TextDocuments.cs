/*
 * Copyright (C) 2010 Google Inc. All rights reserved.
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
 * THIS SOFTWARE IS PROVIDED BY APPLE COMPUTER, INC. ``AS IS'' AND ANY
 * EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR
 * PURPOSE ARE DISCLAIMED.  IN NO EVENT SHALL APPLE COMPUTER, INC. OR
 * CONTRIBUTORS BE LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL,
 * EXEMPLARY, OR CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO,
 * PROFITS; OR BUSINESS INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY
 * OF LIABILITY, WHETHER IN CONTRACT, STRICT LIABILITY, OR TORT
 * (INCLUDING NEGLIGENCE OR OTHERWISE) ARISING IN ANY WAY OUT OF THE USE
 * OF THIS SOFTWARE, EVEN IF ADVISED OF THE POSSIBILITY OF SUCH DAMAGE.
 */
// Modifications Copyright (c) Jake Helfert.

namespace HyperText.Parsing;

// The start of a document for plain text.
internal sealed partial class HtmlTreeBuilder
{
    // Opens a <pre> element for the text. After this call, the tokenizer treats everything as text.
    public void BeginTextDocument()
    {
        // This lets a viewer show the text with light letters on a dark background.
        var meta = new HtmlToken();
        BeginStartTag(meta, "meta");
        AddAttribute(meta, "name", "color-scheme");
        AddAttribute(meta, "content", "light dark");
        ProcessToken(meta);

        var preformatted = new HtmlToken();
        BeginStartTag(preformatted, "pre");
        AddAttribute(preformatted, "style", "word-wrap: break-word; white-space: pre-wrap;");
        ProcessToken(preformatted);

        // In HTML, a line break directly after the tag does not count. In a text file, it does.
        _skipsLeadingLineBreak = false;
        _tokenizer.State = HtmlTokenizerState.PlainText;
    }

    private static void BeginStartTag(HtmlToken token, string name)
    {
        token.Begin(HtmlTokenKind.StartTag);
        token.AppendToName(name);
    }

    private static void AddAttribute(HtmlToken token, string name, string value)
    {
        token.BeginAttribute();
        token.AppendToAttributeName(name);
        token.AppendToAttributeValue(value);
    }
}
