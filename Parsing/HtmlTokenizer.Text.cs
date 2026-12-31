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
using System.Buffers;
using System.Text;

namespace HyperText.Parsing;

// The states for text, for the end tags that finish it, and for CDATA sections.
internal sealed partial class HtmlTokenizer
{
    private const string EndTagStart = "</";

    private static readonly SearchValues<char> TextStops = SearchValues.Create("&<\r\0");
    private static readonly SearchValues<char> RawTextStops = SearchValues.Create("<\r\0");
    private static readonly SearchValues<char> PlainTextStops = SearchValues.Create("\r\0");
    private static readonly SearchValues<char> CDataStops = SearchValues.Create("]\r\0");

    private bool ReadData()
    {
        switch (_current)
        {
            case '&':
                return AdvanceTo(HtmlTokenizerState.CharacterReferenceInData);
            case '<':
                // The text before a tag is a token of its own. The next call comes back to this
                // character.
                if (HasText)
                {
                    return true;
                }

                return AdvanceTo(HtmlTokenizerState.TagOpen);
            case EndOfInput:
                return EmitEndOfFile();
            default:
                return AppendTextRun(TextStops);
        }
    }

    private bool ReadRcData()
    {
        switch (_current)
        {
            case '&':
                return AdvanceTo(HtmlTokenizerState.CharacterReferenceInRcData);
            case '<':
                return AdvanceTo(HtmlTokenizerState.RcDataLessThanSign);
            case EndOfInput:
                return EmitEndOfFile();
            default:
                return AppendTextRun(TextStops);
        }
    }

    private bool ReadRawText(HtmlTokenizerState lessThanSignState)
    {
        switch (_current)
        {
            case '<':
                return AdvanceTo(lessThanSignState);
            case EndOfInput:
                return EmitEndOfFile();
            default:
                return AppendTextRun(RawTextStops);
        }
    }

    private bool ReadPlainText()
    {
        return _current is EndOfInput
            ? EmitEndOfFile()
            : AppendTextRun(PlainTextStops);
    }

    private bool ReadCharacterReferenceInText(HtmlTokenizerState textState)
    {
        if (!ReadCharacterReference(false, out var reference))
        {
            _token.AppendText('&');
            return SwitchTo(textState);
        }

        _token.AppendText(reference.First);
        if (reference.Second is not '\0')
        {
            _token.AppendText(reference.Second);
        }

        return SwitchTo(textState);
    }

    // The result is false, because more text can follow.
    private bool AppendTextRun(SearchValues<char> stops)
    {
        _token.AppendText(_current);
        var run = ReadRun(stops);
        _token.AppendText(run);
        return false;
    }

    private bool ReadLessThanSignInText(HtmlTokenizerState endTagOpenState, HtmlTokenizerState textState)
    {
        if (_current is '/')
        {
            return AdvanceTo(endTagOpenState);
        }

        _token.AppendText('<');
        return ReconsumeIn(textState);
    }

    private bool ReadEndTagOpenInText(HtmlTokenizerState endTagNameState, HtmlTokenizerState textState)
    {
        if (char.IsAsciiLetter(_current))
        {
            _nameStart = _position;
            return AdvanceTo(endTagNameState);
        }

        _token.AppendText(EndTagStart);
        return ReconsumeIn(textState);
    }

    private bool ReadEndTagNameInText(HtmlTokenizerState textState)
    {
        if (char.IsAsciiLetter(_current))
        {
            return AdvanceTo(State);
        }

        var name = _text.AsSpan(_nameStart, _position - _nameStart);
        if (Ascii.EqualsIgnoreCase(name, _appropriateEndTagName.Text))
        {
            switch (_current)
            {
                case ' ':
                case '\n':
                case '\t':
                case '\f':
                    return EndText(name.Length, HtmlTokenizerState.BeforeAttributeName);
                case '/':
                    return EndText(name.Length, HtmlTokenizerState.SelfClosingStartTag);
                case '>':
                    return EndText(name.Length, HtmlTokenizerState.Data);
            }
        }

        _token.AppendText(EndTagStart);
        _token.AppendText(name);
        return ReconsumeIn(textState);
    }

    // The text before the end tag is a token of its own. If there is any, the next call begins the
    // end tag.
    private bool EndText(int nameLength, HtmlTokenizerState nextState)
    {
        State = nextState;
        _pendingEndTagLength = nameLength;
        SkipCurrent();
        if (HasText)
        {
            return true;
        }

        BeginPendingEndTag();
        if (nextState is HtmlTokenizerState.Data)
        {
            return true;
        }

        ReadCurrent();
        return false;
    }

    private bool ReadCDataSection()
    {
        switch (_current)
        {
            case ']':
                return AdvanceTo(HtmlTokenizerState.CDataSectionBracket);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return AppendTextRun(CDataStops);
        }
    }

    private bool ReadCDataSectionBracket()
    {
        if (_current is ']')
        {
            return AdvanceTo(HtmlTokenizerState.CDataSectionEnd);
        }

        _token.AppendText(']');
        return ReconsumeIn(HtmlTokenizerState.CDataSection);
    }

    private bool ReadCDataSectionEnd()
    {
        switch (_current)
        {
            case ']':
                _token.AppendText(']');
                return AdvanceTo(HtmlTokenizerState.CDataSectionEnd);
            case '>':
                return AdvanceTo(HtmlTokenizerState.Data);
            default:
                _token.AppendText("]]");
                return ReconsumeIn(HtmlTokenizerState.CDataSection);
        }
    }
}
