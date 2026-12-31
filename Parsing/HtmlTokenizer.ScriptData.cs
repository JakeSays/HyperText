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

// The states for scripts. A script never runs, but its end has to be found where Blink finds it. A
// script inside "<!--" is escaped, and a script element inside of that is double escaped: its end
// tag does not end the outer one.
internal sealed partial class HtmlTokenizer
{
    private const string ScriptName = "script";

    private static readonly SearchValues<char> EscapedScriptStops = SearchValues.Create("-<\r\0");

    private bool ReadScriptDataLessThanSign()
    {
        if (_current is '!')
        {
            _token.AppendText("<!");
            return AdvanceTo(HtmlTokenizerState.ScriptDataEscapeStart);
        }

        return ReadLessThanSignInText(HtmlTokenizerState.ScriptDataEndTagOpen, HtmlTokenizerState.ScriptData);
    }

    private bool ReadScriptDataEscapeStart(HtmlTokenizerState nextState)
    {
        if (_current is '-')
        {
            _token.AppendText('-');
            return AdvanceTo(nextState);
        }

        return ReconsumeIn(HtmlTokenizerState.ScriptData);
    }

    private bool ReadScriptDataEscaped()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedDash);
            case '<':
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedLessThanSign);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return AppendTextRun(EscapedScriptStops);
        }
    }

    private bool ReadScriptDataEscapedDash()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedDashDash);
            case '<':
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedLessThanSign);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendText(_current);
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscaped);
        }
    }

    private bool ReadScriptDataEscapedDashDash()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedDashDash);
            case '<':
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscapedLessThanSign);
            case '>':
                _token.AppendText('>');
                return AdvanceTo(HtmlTokenizerState.ScriptData);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendText(_current);
                return AdvanceTo(HtmlTokenizerState.ScriptDataEscaped);
        }
    }

    private bool ReadScriptDataEscapedLessThanSign()
    {
        if (char.IsAsciiLetter(_current))
        {
            _token.AppendText('<');
            _token.AppendText(_current);
            _nameStart = _position;
            return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapeStart);
        }

        return ReadLessThanSignInText(HtmlTokenizerState.ScriptDataEscapedEndTagOpen, HtmlTokenizerState.ScriptDataEscaped);
    }

    private bool ReadScriptDataDoubleEscapeStart()
    {
        return ReadScriptTagInEscapedText(HtmlTokenizerState.ScriptDataDoubleEscaped, HtmlTokenizerState.ScriptDataEscaped);
    }

    private bool ReadScriptDataDoubleEscaped()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedDash);
            case '<':
                _token.AppendText('<');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedLessThanSign);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return AppendTextRun(EscapedScriptStops);
        }
    }

    private bool ReadScriptDataDoubleEscapedDash()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedDashDash);
            case '<':
                _token.AppendText('<');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedLessThanSign);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendText(_current);
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscaped);
        }
    }

    private bool ReadScriptDataDoubleEscapedDashDash()
    {
        switch (_current)
        {
            case '-':
                _token.AppendText('-');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedDashDash);
            case '<':
                _token.AppendText('<');
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapedLessThanSign);
            case '>':
                _token.AppendText('>');
                return AdvanceTo(HtmlTokenizerState.ScriptData);
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendText(_current);
                return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscaped);
        }
    }

    private bool ReadScriptDataDoubleEscapedLessThanSign()
    {
        if (_current is not '/')
        {
            return ReconsumeIn(HtmlTokenizerState.ScriptDataDoubleEscaped);
        }

        _token.AppendText('/');
        _nameStart = _position + 1;
        return AdvanceTo(HtmlTokenizerState.ScriptDataDoubleEscapeEnd);
    }

    private bool ReadScriptDataDoubleEscapeEnd()
    {
        return ReadScriptTagInEscapedText(HtmlTokenizerState.ScriptDataEscaped, HtmlTokenizerState.ScriptDataDoubleEscaped);
    }

    // Reads the rest of a tag name. A script tag changes the state, and any other tag is ordinary
    // text.
    private bool ReadScriptTagInEscapedText(HtmlTokenizerState scriptState, HtmlTokenizerState otherState)
    {
        if (char.IsAsciiLetter(_current))
        {
            _token.AppendText(_current);
            return AdvanceTo(State);
        }

        if (!IsWhiteSpace(_current) && _current is not ('/' or '>'))
        {
            return ReconsumeIn(otherState);
        }

        var name = _text.AsSpan(_nameStart, _position - _nameStart);
        var nextState = Ascii.EqualsIgnoreCase(name, ScriptName)
            ? scriptState
            : otherState;
        _token.AppendText(_current);
        return AdvanceTo(nextState);
    }
}
