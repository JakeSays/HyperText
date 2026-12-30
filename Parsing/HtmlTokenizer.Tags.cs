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

// The states for tags and their attributes.
internal sealed partial class HtmlTokenizer
{
    private static readonly SearchValues<char> TagNameStops = SearchValues.Create(" \n\t\f/>\r\0");
    private static readonly SearchValues<char> AttributeNameStops = SearchValues.Create(" \n\t\f/>=\r\0");
    private static readonly SearchValues<char> DoubleQuotedValueStops = SearchValues.Create("\"&\r\0");
    private static readonly SearchValues<char> SingleQuotedValueStops = SearchValues.Create("'&\r\0");
    private static readonly SearchValues<char> UnquotedValueStops = SearchValues.Create(" \n\t\f&>\r\0");

    private bool ReadTagOpen()
    {
        switch (_current)
        {
            case '!':
                return AdvanceTo(HtmlTokenizerState.MarkupDeclarationOpen);
            case '/':
                return AdvanceTo(HtmlTokenizerState.EndTagOpen);
            case '?':
                return AdvanceTo(HtmlTokenizerState.ProcessingInstructionOpen);
        }

        if (char.IsAsciiLetter(_current))
        {
            _token.Begin(HtmlTokenKind.StartTag);
            return ReconsumeIn(HtmlTokenizerState.TagName);
        }

        _token.AppendText('<');
        return ReconsumeIn(HtmlTokenizerState.Data);
    }

    private bool ReadEndTagOpen()
    {
        switch (_current)
        {
            case '>':
                return AdvanceTo(HtmlTokenizerState.Data);
            case EndOfInput:
                _token.AppendText(EndTagStart);
                return ReconsumeIn(HtmlTokenizerState.Data);
        }

        if (!char.IsAsciiLetter(_current))
        {
            return ReconsumeIn(HtmlTokenizerState.BogusComment);
        }

        _token.Begin(HtmlTokenKind.EndTag);
        _appropriateEndTagName.Clear();
        return ReconsumeIn(HtmlTokenizerState.TagName);
    }

    private bool ReadTagName()
    {
        switch (_current)
        {
            case ' ':
            case '\n':
            case '\t':
            case '\f':
                return AdvanceTo(HtmlTokenizerState.BeforeAttributeName);
            case '/':
                return AdvanceTo(HtmlTokenizerState.SelfClosingStartTag);
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendToName(_current);
                var run = ReadRun(TagNameStops);
                _token.AppendToName(run);
                return false;
        }
    }

    private bool ReadBeforeAttributeName()
    {
        SkipWhiteSpace();
        return _current is '='
            ? BeginAttribute()
            : ReadAfterAttributeName();
    }

    private bool ReadAttributeName()
    {
        switch (_current)
        {
            case ' ':
            case '\n':
            case '\t':
            case '\f':
                return AdvanceTo(HtmlTokenizerState.AfterAttributeName);
            case '/':
                return AdvanceTo(HtmlTokenizerState.SelfClosingStartTag);
            case '=':
                return AdvanceTo(HtmlTokenizerState.BeforeAttributeValue);
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                _token.AppendToAttributeName(_current);
                var run = ReadRun(AttributeNameStops);
                _token.AppendToAttributeName(run);
                return false;
        }
    }

    private bool ReadAfterAttributeName()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '/':
                return AdvanceTo(HtmlTokenizerState.SelfClosingStartTag);
            case '=':
                return AdvanceTo(HtmlTokenizerState.BeforeAttributeValue);
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return BeginAttribute();
        }
    }

    // The first character belongs to the name whatever it is, even an equals sign.
    private bool BeginAttribute()
    {
        _token.BeginAttribute();
        _token.AppendToAttributeName(_current);
        return AdvanceTo(HtmlTokenizerState.AttributeName);
    }

    private bool ReadBeforeAttributeValue()
    {
        SkipWhiteSpace();
        switch (_current)
        {
            case '"':
                return AdvanceTo(HtmlTokenizerState.AttributeValueDoubleQuoted);
            case '\'':
                return AdvanceTo(HtmlTokenizerState.AttributeValueSingleQuoted);
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return ReconsumeIn(HtmlTokenizerState.AttributeValueUnquoted);
        }
    }

    private bool ReadAttributeValueQuoted(char quote, SearchValues<char> stops)
    {
        if (_current == quote)
        {
            return AdvanceTo(HtmlTokenizerState.AfterAttributeValueQuoted);
        }

        switch (_current)
        {
            case '&':
                return BeginCharacterReferenceInAttributeValue();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return AppendAttributeValueRun(stops);
        }
    }

    private bool ReadAttributeValueUnquoted()
    {
        switch (_current)
        {
            case ' ':
            case '\n':
            case '\t':
            case '\f':
                return AdvanceTo(HtmlTokenizerState.BeforeAttributeName);
            case '&':
                return BeginCharacterReferenceInAttributeValue();
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return AppendAttributeValueRun(UnquotedValueStops);
        }
    }

    private bool AppendAttributeValueRun(SearchValues<char> stops)
    {
        _token.AppendToAttributeValue(_current);
        var run = ReadRun(stops);
        _token.AppendToAttributeValue(run);
        return false;
    }

    private bool BeginCharacterReferenceInAttributeValue()
    {
        _attributeValueState = State;
        return AdvanceTo(HtmlTokenizerState.CharacterReferenceInAttributeValue);
    }

    private bool ReadCharacterReferenceInAttributeValue()
    {
        if (!ReadCharacterReference(true, out var reference))
        {
            _token.AppendToAttributeValue('&');
            return SwitchTo(_attributeValueState);
        }

        _token.AppendToAttributeValue(reference.First);
        if (reference.Second is not '\0')
        {
            _token.AppendToAttributeValue(reference.Second);
        }

        return SwitchTo(_attributeValueState);
    }

    private bool ReadAfterAttributeValueQuoted()
    {
        switch (_current)
        {
            case ' ':
            case '\n':
            case '\t':
            case '\f':
                return AdvanceTo(HtmlTokenizerState.BeforeAttributeName);
            case '/':
                return AdvanceTo(HtmlTokenizerState.SelfClosingStartTag);
            case '>':
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return ReconsumeIn(HtmlTokenizerState.BeforeAttributeName);
        }
    }

    private bool ReadSelfClosingStartTag()
    {
        switch (_current)
        {
            case '>':
                _token.MarkSelfClosing();
                return Emit();
            case EndOfInput:
                return ReconsumeIn(HtmlTokenizerState.Data);
            default:
                return ReconsumeIn(HtmlTokenizerState.BeforeAttributeName);
        }
    }
}
