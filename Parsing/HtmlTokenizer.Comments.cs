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

// The states for comments, processing instructions, and the markup that turns into comments because
// it is broken.
internal sealed partial class HtmlTokenizer
{
    private const string CommentStartMarker = "--";
    private const string DoctypeKeyword = "doctype";
    private const string CDataStartMarker = "[CDATA[";

    private static readonly SearchValues<char> CommentStops = SearchValues.Create("-\r\0");
    private static readonly SearchValues<char> BogusCommentStops = SearchValues.Create(">\r\0");
    private static readonly SearchValues<char> ProcessingInstructionStops = SearchValues.Create("?>\r\0");

    private bool ReadMarkupDeclarationOpen()
    {
        if (StartsWith(CommentStartMarker))
        {
            _position += CommentStartMarker.Length;
            _token.Begin(HtmlTokenKind.Comment);
            return SwitchTo(HtmlTokenizerState.CommentStart);
        }

        if (StartsWith(DoctypeKeyword))
        {
            _position += DoctypeKeyword.Length;
            return SwitchTo(HtmlTokenizerState.Doctype);
        }

        // This is the only marker whose letters have to be uppercase.
        if (AllowsCData && _text.AsSpan(_position).StartsWith(CDataStartMarker))
        {
            _position += CDataStartMarker.Length;
            return SwitchTo(HtmlTokenizerState.CDataSection);
        }

        return ReconsumeIn(HtmlTokenizerState.BogusComment);
    }

    private bool ReadBogusComment()
    {
        _token.Begin(HtmlTokenKind.Comment);
        return ReconsumeIn(HtmlTokenizerState.ContinueBogusComment);
    }

    private bool ReadContinueBogusComment()
    {
        switch (_current)
        {
            case '>':
                return Emit();
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                return AppendDataRun(BogusCommentStops);
        }
    }

    private bool ReadCommentStart()
    {
        switch (_current)
        {
            case '-':
                return AdvanceTo(HtmlTokenizerState.CommentStartDash);
            case '>':
                return Emit();
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                return ReconsumeIn(HtmlTokenizerState.Comment);
        }
    }

    private bool ReadCommentStartDash()
    {
        return _current is '>'
            ? Emit()
            : ReadCommentEndDash();
    }

    private bool ReadComment()
    {
        switch (_current)
        {
            case '-':
                return AdvanceTo(HtmlTokenizerState.CommentEndDash);
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                return AppendDataRun(CommentStops);
        }
    }

    private bool ReadCommentEndDash()
    {
        switch (_current)
        {
            case '-':
                return AdvanceTo(HtmlTokenizerState.CommentEnd);
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                _token.AppendToData('-');
                return ReconsumeIn(HtmlTokenizerState.Comment);
        }
    }

    private bool ReadCommentEnd()
    {
        switch (_current)
        {
            case '>':
                return Emit();
            case '!':
                return AdvanceTo(HtmlTokenizerState.CommentEndBang);
            case '-':
                _token.AppendToData('-');
                return AdvanceTo(HtmlTokenizerState.CommentEnd);
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                _token.AppendToData("--");
                return ReconsumeIn(HtmlTokenizerState.Comment);
        }
    }

    private bool ReadCommentEndBang()
    {
        switch (_current)
        {
            case '-':
                _token.AppendToData("--!");
                return AdvanceTo(HtmlTokenizerState.CommentEndDash);
            case '>':
                return Emit();
            case EndOfInput:
                return EmitAtEndOfInput();
            default:
                _token.AppendToData("--!");
                return ReconsumeIn(HtmlTokenizerState.Comment);
        }
    }

    private bool ReadProcessingInstructionOpen()
    {
        if (_current is EndOfInput)
        {
            return EmitEndOfFile();
        }

        if (_current is '_' || char.IsAsciiLetter(_current))
        {
            _token.Begin(HtmlTokenKind.ProcessingInstruction);
            return ReconsumeIn(HtmlTokenizerState.ProcessingInstructionTarget);
        }

        _token.Begin(HtmlTokenKind.Comment);
        _token.AppendToData('?');
        return ReconsumeIn(HtmlTokenizerState.ContinueBogusComment);
    }

    private bool ReadProcessingInstructionTarget()
    {
        if (_current is EndOfInput)
        {
            return EmitEndOfFile();
        }

        if (_current is '-' or '_' || char.IsAsciiLetterOrDigit(_current))
        {
            _token.AppendToTarget(_current);
            return AdvanceTo(HtmlTokenizerState.ProcessingInstructionTarget);
        }

        var endsTarget = _current is '>' or '?' || IsWhiteSpace(_current);
        return endsTarget && !IsReservedTarget(_token.Target)
            ? ReconsumeIn(HtmlTokenizerState.AfterProcessingInstructionTarget)
            : TurnIntoComment();
    }

    // XML declarations and targets such as "xml:namespace", which old messages contain, are
    // comments.
    private bool TurnIntoComment()
    {
        // The target is still in the input, directly before the current character.
        var length = _token.Target.Length;
        _token.Clear();
        _token.Begin(HtmlTokenKind.Comment);
        _token.AppendToData('?');
        _token.AppendToData(_text.AsSpan(_position - length, length));
        return ReconsumeIn(HtmlTokenizerState.ContinueBogusComment);
    }

    private static bool IsReservedTarget(ReadOnlySpan<char> target)
    {
        return Ascii.EqualsIgnoreCase(target, "xml") || Ascii.EqualsIgnoreCase(target, "xml-stylesheet");
    }

    private bool ReadAfterProcessingInstructionTarget()
    {
        SkipWhiteSpace();
        return ReconsumeIn(HtmlTokenizerState.ProcessingInstructionData);
    }

    private bool ReadProcessingInstructionData()
    {
        switch (_current)
        {
            case '?':
                return AdvanceTo(HtmlTokenizerState.ProcessingInstructionQuestionable);
            case '>':
                return Emit();
            case EndOfInput:
                return EmitEndOfFile();
            default:
                return AppendDataRun(ProcessingInstructionStops);
        }
    }

    private bool ReadProcessingInstructionQuestionable()
    {
        switch (_current)
        {
            case '>':
                return Emit();
            case EndOfInput:
                return EmitEndOfFile();
            default:
                _token.AppendToData('?');
                return ReconsumeIn(HtmlTokenizerState.ProcessingInstructionData);
        }
    }

    private bool AppendDataRun(SearchValues<char> stops)
    {
        _token.AppendToData(_current);
        var run = ReadRun(stops);
        _token.AppendToData(run);
        return false;
    }
}
