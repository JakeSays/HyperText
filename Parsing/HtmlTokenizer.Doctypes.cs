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

using System.Buffers;

namespace HyperText.Parsing;

// The states for doctypes. Almost every mistake in a doctype forces quirks mode.
//
// Four pairs of states differ only in the parse errors they report, so each pair shares a method
// here.
internal sealed partial class HtmlTokenizer
{
    private const string PublicKeyword = "public";
    private const string SystemKeyword = "system";

    private static readonly SearchValues<char> DoctypeNameStops = SearchValues.Create(" \n\t\f>\r\0");
    private static readonly SearchValues<char> DoubleQuotedIdentifierStops = SearchValues.Create("\">\r\0");
    private static readonly SearchValues<char> SingleQuotedIdentifierStops = SearchValues.Create("'>\r\0");

    private bool ReadDoctype()
    {
        _token.Begin(HtmlTokenKind.Doctype);
        return ReconsumeIn(HtmlTokenizerState.BeforeDoctypeName);
    }

    private bool ReadBeforeDoctypeName()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '>':
                return EmitQuirksDoctype();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                return ReconsumeIn(HtmlTokenizerState.DoctypeName);
        }
    }

    private bool ReadDoctypeName()
    {
        switch (_current)
        {
            case ' ':
            case '\n':
            case '\t':
            case '\f':
                return AdvanceTo(HtmlTokenizerState.AfterDoctypeName);
            case '>':
                return Emit();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                _token.AppendToName(_current);
                var run = ReadRun(DoctypeNameStops);
                _token.AppendToName(run);
                return false;
        }
    }

    private bool ReadAfterDoctypeName()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '>':
                return Emit();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
        }

        if (StartsWith(PublicKeyword))
        {
            _position += PublicKeyword.Length;
            return SwitchTo(HtmlTokenizerState.AfterDoctypePublicKeyword);
        }

        if (StartsWith(SystemKeyword))
        {
            _position += SystemKeyword.Length;
            return SwitchTo(HtmlTokenizerState.AfterDoctypeSystemKeyword);
        }

        return SkipRestOfQuirksDoctype();
    }

    private bool ReadBeforeDoctypePublicIdentifier()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '"':
                _token.BeginPublicIdentifier();
                return AdvanceTo(HtmlTokenizerState.DoctypePublicIdentifierDoubleQuoted);
            case '\'':
                _token.BeginPublicIdentifier();
                return AdvanceTo(HtmlTokenizerState.DoctypePublicIdentifierSingleQuoted);
            case '>':
                return EmitQuirksDoctype();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                return SkipRestOfQuirksDoctype();
        }
    }

    private bool ReadDoctypePublicIdentifier(char quote, SearchValues<char> stops)
    {
        if (_current == quote)
        {
            return AdvanceTo(HtmlTokenizerState.AfterDoctypePublicIdentifier);
        }

        switch (_current)
        {
            case '>':
                return EmitQuirksDoctype();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                _token.AppendToPublicIdentifier(_current);
                var run = ReadRun(stops);
                _token.AppendToPublicIdentifier(run);
                return false;
        }
    }

    private bool ReadBetweenDoctypePublicAndSystemIdentifiers()
    {
        SkipWhiteSpace();
        return _current is '>'
            ? Emit()
            : ReadBeforeDoctypeSystemIdentifier();
    }

    private bool ReadBeforeDoctypeSystemIdentifier()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '"':
                _token.BeginSystemIdentifier();
                return AdvanceTo(HtmlTokenizerState.DoctypeSystemIdentifierDoubleQuoted);
            case '\'':
                _token.BeginSystemIdentifier();
                return AdvanceTo(HtmlTokenizerState.DoctypeSystemIdentifierSingleQuoted);
            case '>':
                return EmitQuirksDoctype();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                return SkipRestOfQuirksDoctype();
        }
    }

    private bool ReadDoctypeSystemIdentifier(char quote, SearchValues<char> stops)
    {
        if (_current == quote)
        {
            return AdvanceTo(HtmlTokenizerState.AfterDoctypeSystemIdentifier);
        }

        switch (_current)
        {
            case '>':
                return EmitQuirksDoctype();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                _token.AppendToSystemIdentifier(_current);
                var run = ReadRun(stops);
                _token.AppendToSystemIdentifier(run);
                return false;
        }
    }

    private bool ReadAfterDoctypeSystemIdentifier()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '>':
                return Emit();
            case EndOfInput:
                return EmitQuirksDoctypeAtEndOfInput();
            default:
                // Only this mistake, extra text after a complete doctype, does not force quirks
                // mode.
                return AdvanceTo(HtmlTokenizerState.BogusDoctype);
        }
    }

    private bool ReadBogusDoctype()
    {
        switch (_current)
        {
            case '>':
                return Emit();
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                ReadRun(BogusCommentStops);
                return false;
        }
    }

    private bool SkipRestOfQuirksDoctype()
    {
        _token.ForceQuirks();
        return AdvanceTo(HtmlTokenizerState.BogusDoctype);
    }

    private bool EmitQuirksDoctype()
    {
        _token.ForceQuirks();
        return Emit();
    }

    private bool EmitQuirksDoctypeAtEndOfInput()
    {
        _token.ForceQuirks();
        return EmitAtEndOfInput();
    }
}
