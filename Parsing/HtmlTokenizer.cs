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
using System.Diagnostics;
using System.Text;
using HyperText.Dom;

namespace HyperText.Parsing;

// This file holds the input, the transitions between states and the dispatch. The other parts of
// the class hold the states, one method for each.
//
// The input is complete before the first token is read. Blink can stop at any character to wait for
// more, and that machinery is left out. Blink does not report parse errors, and this port does not
// either.

/// <summary>
/// Splits HTML into its tags, texts and comments, for programs that do not need a document. The
/// rules are those of browsers, so every text is valid.
/// </summary>
/// <remarks>
/// <para>
/// The content of some elements is text, for example that of <c>script</c>, <c>style</c> and
/// <c>title</c>. The tokenizer recognizes these elements by the name of the start tag. In a
/// document, the elements around a tag matter, too: a <c>title</c> in an SVG image contains markup.
/// A program that knows more about the place of a tag can call <see cref="SetTextMode" />.
/// </para>
/// <para>
/// End tags can be missing, and tags can be in places where a browser ignores or moves them.
/// <see cref="HtmlParser" /> considers all of this and creates the same tree as a browser.
/// </para>
/// <para>Only one thread at a time can use an instance.</para>
/// </remarks>
public sealed partial class HtmlTokenizer
{
    internal const char ReplacementCharacter = '\uFFFD';

    // A NUL in the text is skipped or replaced when it is read, so this value can only mean the
    // end.
    private const char EndOfInput = '\0';

    private readonly string _text;
    private readonly HtmlToken _token = new();

    // Whether the name of a start tag decides that text follows. The tree builder decides itself.
    private readonly bool _findsTextElements;

    // The name of the last start tag. Only an end tag with this name ends the text of a title,
    // style or script.
    private readonly CharacterBuffer _appropriateEndTagName = new();

    private int _position;

    // The character at the position, after the changes that HTML makes to line breaks and NULs.
    private char _current;

    // Where a name starts that may end the current text.
    private int _nameStart;

    // The length of an end tag name that was found while the text before the tag was still
    // unreported.
    private int _pendingEndTagLength;

    private HtmlTokenizerState _attributeValueState;

    // The tree builder changes the state after a start tag whose content is text.
    internal HtmlTokenizerState State { get; set; }

    /// <summary>
    /// Whether <c>&lt;![CDATA[…]]&gt;</c> contains text, as inside SVG and MathML. The default
    /// is false, because elsewhere in HTML, this is a comment. The value can change after each
    /// token.
    /// </summary>
    public bool AllowCData { get; set; }

    /// <summary>
    /// Whether the character U+0000 in the text between tags becomes U+FFFD, as inside SVG and
    /// MathML. The default is false, and the character is then left out. In tags, comments and
    /// elements such as <c>script</c>, it always becomes U+FFFD. The value can change after each
    /// token.
    /// </summary>
    public bool ReplaceNulls { get; set; }

    /// <summary>
    /// Whether the content of <c>noscript</c> is text, as in a browser that runs scripts. The
    /// default is false, and the content is then markup.
    /// </summary>
    public bool IsScriptingEnabled { get; set; }

    /// <summary>
    /// The place in the text where the last token starts. Each token starts where the previous one
    /// ends, so together they cover the whole text. If something is not a token of its own, such as
    /// <c>&lt;/&gt;</c>, it belongs to the token after it.
    /// </summary>
    public int TokenStart { get; private set; }

    // An end tag can already be read while the text before it is reported.

    /// <summary>The place in the text after the last character of the last token.</summary>
    public int TokenEnd => _pendingEndTagLength > 0
        ? _nameStart - EndTagStart.Length
        : _position;

    // The number of characters that were read so far.
    internal int Position => _position;

    private bool HasText => _token.Kind is HtmlTokenKind.Text;

    // In a document, the text of an element such as "title" contains U+FFFD.
    private bool SkipsNulls => !ReplaceNulls
        && (State is HtmlTokenizerState.Data || (!_findsTextElements && State is HtmlTokenizerState.RcData or HtmlTokenizerState.RawText));

    /// <summary>Creates a tokenizer for a text.</summary>
    /// <param name="text">
    /// The complete HTML text. <see cref="HtmlDecoder" /> creates it from the bytes of a file.
    /// </param>
    public HtmlTokenizer(string text)
        : this(text, true)
    {
    }

    internal HtmlTokenizer(string text, bool findsTextElements)
    {
        ArgumentNullException.ThrowIfNull(text);
        _text = text;
        _findsTextElements = findsTextElements;
    }

    // For a text that continues another one, which ended inside an element such as "title".
    internal void ContinueElement(HtmlTokenizerState state, string elementName)
    {
        State = state;
        _appropriateEndTagName.Clear();
        _appropriateEndTagName.Append(elementName);
    }

    /// <summary>
    /// Reads the next token. At the end of the text, the kind is
    /// <see cref="HtmlTokenKind.EndOfFile" />, also for every further call.
    /// </summary>
    /// <returns>
    /// The token. Every call returns the same instance with new content, so copy what you need
    /// before the next call.
    /// </returns>
    public HtmlToken ReadToken()
    {
        TokenStart = TokenEnd;
        _token.Clear();
        if (_pendingEndTagLength > 0)
        {
            BeginPendingEndTag();
            if (State is HtmlTokenizerState.Data)
            {
                return _token;
            }
        }

        ReadCurrent();
        var isComplete = false;
        while (!isComplete)
        {
            isComplete = ProcessState();
        }

        if (_findsTextElements && _token.Kind is HtmlTokenKind.StartTag)
        {
            SetStateAfterStartTag();
        }

        return _token;
    }

    /// <summary>
    /// Defines how to read the content of an element. This is only necessary if the name of the
    /// start tag is not enough to know it, for example for <c>title</c> in SVG or for an empty
    /// element such as <c>&lt;script/&gt;</c> in XML.
    /// </summary>
    /// <param name="mode">
    /// The mode. Except for <see cref="HtmlTextMode.PlainText" />, it applies until the end tag
    /// with the same name as the start tag.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// The last token is not a start tag. The method can also be called before the first token, and
    /// the mode then applies to the whole text.
    /// </exception>
    public void SetTextMode(HtmlTextMode mode)
    {
        if (_token.Kind is not (HtmlTokenKind.None or HtmlTokenKind.StartTag))
        {
            throw new InvalidOperationException("The mode can only change after a start tag or before the first token.");
        }

        State = mode switch
        {
            HtmlTextMode.Markup => HtmlTokenizerState.Data,
            HtmlTextMode.EscapableText => HtmlTokenizerState.RcData,
            HtmlTextMode.RawText => HtmlTokenizerState.RawText,
            HtmlTextMode.Script => HtmlTokenizerState.ScriptData,
            HtmlTextMode.PlainText => HtmlTokenizerState.PlainText,
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "The mode is not defined."),
        };
    }

    // An approximation of what the tree builder does after a start tag, for callers that only need
    // the tokens.
    private void SetStateAfterStartTag()
    {
        var tag = HtmlElementNames.Find(_token.Name)?.Tag;
        if (tag is HtmlTag.Title or HtmlTag.Textarea)
        {
            State = HtmlTokenizerState.RcData;
        }
        else if (tag is HtmlTag.Style or HtmlTag.Iframe or HtmlTag.Xmp or HtmlTag.Noembed or HtmlTag.Noframes || (tag is HtmlTag.Noscript && IsScriptingEnabled))
        {
            State = HtmlTokenizerState.RawText;
        }
        else if (tag is HtmlTag.Script)
        {
            State = HtmlTokenizerState.ScriptData;
        }
        else if (tag is HtmlTag.Plaintext)
        {
            State = HtmlTokenizerState.PlainText;
        }
    }

    // Moves past the current character. CR and LF together are one line break.
    private void SkipCurrent()
    {
        var isPair = _text[_position] is '\r' && _position + 1 < _text.Length && _text[_position + 1] is '\n';
        _position += isPair
            ? 2
            : 1;
    }

    // Whether a NUL is skipped depends on the state at the moment of reading, so transitions set
    // the state first.
    private void ReadCurrent()
    {
        while (_position < _text.Length)
        {
            var character = _text[_position];
            if (character is '\0' && SkipsNulls)
            {
                _position++;
                continue;
            }

            _current = character switch
            {
                '\0' => ReplacementCharacter,
                '\r' => '\n',
                _ => character,
            };
            return;
        }

        _current = EndOfInput;
    }

    // Moves past the current character and all that follow it up to one of the stops, and returns
    // those that follow. Every set of stops contains NUL and CR, because they need a change before
    // they can be used.
    private ReadOnlySpan<char> ReadRun(SearchValues<char> stops)
    {
        SkipCurrent();
        var rest = _text.AsSpan(_position);
        var length = rest.IndexOfAny(stops);
        var run = length < 0
            ? rest
            : rest[..length];
        _position += run.Length;
        ReadCurrent();
        return run;
    }

    private void SkipWhiteSpace()
    {
        while (IsWhiteSpace(_current))
        {
            SkipCurrent();
            ReadCurrent();
        }
    }

    private bool StartsWith(string keyword)
    {
        var rest = _text.AsSpan(_position);
        return rest.Length >= keyword.Length && Ascii.EqualsIgnoreCase(rest[..keyword.Length], keyword);
    }

    // The transitions return false, because they do not complete a token. A state can therefore end
    // with one.
    private bool AdvanceTo(HtmlTokenizerState state)
    {
        State = state;
        SkipCurrent();
        ReadCurrent();
        return false;
    }

    // Passes the current character to another state.
    private bool ReconsumeIn(HtmlTokenizerState state)
    {
        State = state;
        return false;
    }

    // For states that have already moved the position.
    private bool SwitchTo(HtmlTokenizerState state)
    {
        State = state;
        ReadCurrent();
        return false;
    }

    // The next two methods return true, because the token is complete.
    private bool Emit()
    {
        SaveStartTagName();
        State = HtmlTokenizerState.Data;
        SkipCurrent();
        return true;
    }

    private bool EmitAtEndOfInput()
    {
        State = HtmlTokenizerState.Data;
        return true;
    }

    // An unfinished tag or processing instruction is dropped. Text is reported first.
    private bool EmitEndOfFile()
    {
        if (HasText)
        {
            return true;
        }

        State = HtmlTokenizerState.Data;
        _token.Clear();
        _token.Begin(HtmlTokenKind.EndOfFile);
        return true;
    }

    private void SaveStartTagName()
    {
        if (_token.Kind is HtmlTokenKind.StartTag)
        {
            _appropriateEndTagName.Clear();
            _appropriateEndTagName.Append(_token.Name);
        }
    }

    private void BeginPendingEndTag()
    {
        _token.Begin(HtmlTokenKind.EndTag);
        _token.AppendToName(_text.AsSpan(_nameStart, _pendingEndTagLength));
        _pendingEndTagLength = 0;
        _appropriateEndTagName.Clear();
    }

    private bool ReadCharacterReference(bool isInAttribute, out CharacterReference reference)
    {
        if (!CharacterReferenceReader.Read(_text.AsSpan(_position), isInAttribute, out reference))
        {
            return false;
        }

        _position += reference.Length;
        return true;
    }

    // A CR never gets here, because it has already become an LF.
    private static bool IsWhiteSpace(char character)
    {
        return character is ' ' or '\n' or '\t' or '\f';
    }

    // The result is true when the token is complete.
    private bool ProcessState()
    {
        switch (State)
        {
            case HtmlTokenizerState.Data:
                return ReadData();
            case HtmlTokenizerState.CharacterReferenceInData:
                return ReadCharacterReferenceInText(HtmlTokenizerState.Data);
            case HtmlTokenizerState.RcData:
                return ReadRcData();
            case HtmlTokenizerState.CharacterReferenceInRcData:
                return ReadCharacterReferenceInText(HtmlTokenizerState.RcData);
            case HtmlTokenizerState.RawText:
                return ReadRawText(HtmlTokenizerState.RawTextLessThanSign);
            case HtmlTokenizerState.ScriptData:
                return ReadRawText(HtmlTokenizerState.ScriptDataLessThanSign);
            case HtmlTokenizerState.PlainText:
                return ReadPlainText();
            case HtmlTokenizerState.TagOpen:
                return ReadTagOpen();
            case HtmlTokenizerState.EndTagOpen:
                return ReadEndTagOpen();
            case HtmlTokenizerState.TagName:
                return ReadTagName();
            case HtmlTokenizerState.RcDataLessThanSign:
                return ReadLessThanSignInText(HtmlTokenizerState.RcDataEndTagOpen, HtmlTokenizerState.RcData);
            case HtmlTokenizerState.RcDataEndTagOpen:
                return ReadEndTagOpenInText(HtmlTokenizerState.RcDataEndTagName, HtmlTokenizerState.RcData);
            case HtmlTokenizerState.RcDataEndTagName:
                return ReadEndTagNameInText(HtmlTokenizerState.RcData);
            case HtmlTokenizerState.RawTextLessThanSign:
                return ReadLessThanSignInText(HtmlTokenizerState.RawTextEndTagOpen, HtmlTokenizerState.RawText);
            case HtmlTokenizerState.RawTextEndTagOpen:
                return ReadEndTagOpenInText(HtmlTokenizerState.RawTextEndTagName, HtmlTokenizerState.RawText);
            case HtmlTokenizerState.RawTextEndTagName:
                return ReadEndTagNameInText(HtmlTokenizerState.RawText);
            case HtmlTokenizerState.ScriptDataLessThanSign:
                return ReadScriptDataLessThanSign();
            case HtmlTokenizerState.ScriptDataEndTagOpen:
                return ReadEndTagOpenInText(HtmlTokenizerState.ScriptDataEndTagName, HtmlTokenizerState.ScriptData);
            case HtmlTokenizerState.ScriptDataEndTagName:
                return ReadEndTagNameInText(HtmlTokenizerState.ScriptData);
            case HtmlTokenizerState.ScriptDataEscapeStart:
                return ReadScriptDataEscapeStart(HtmlTokenizerState.ScriptDataEscapeStartDash);
            case HtmlTokenizerState.ScriptDataEscapeStartDash:
                return ReadScriptDataEscapeStart(HtmlTokenizerState.ScriptDataEscapedDashDash);
            case HtmlTokenizerState.ScriptDataEscaped:
                return ReadScriptDataEscaped();
            case HtmlTokenizerState.ScriptDataEscapedDash:
                return ReadScriptDataEscapedDash();
            case HtmlTokenizerState.ScriptDataEscapedDashDash:
                return ReadScriptDataEscapedDashDash();
            case HtmlTokenizerState.ScriptDataEscapedLessThanSign:
                return ReadScriptDataEscapedLessThanSign();
            case HtmlTokenizerState.ScriptDataEscapedEndTagOpen:
                return ReadEndTagOpenInText(HtmlTokenizerState.ScriptDataEscapedEndTagName, HtmlTokenizerState.ScriptDataEscaped);
            case HtmlTokenizerState.ScriptDataEscapedEndTagName:
                return ReadEndTagNameInText(HtmlTokenizerState.ScriptDataEscaped);
            case HtmlTokenizerState.ScriptDataDoubleEscapeStart:
                return ReadScriptDataDoubleEscapeStart();
            case HtmlTokenizerState.ScriptDataDoubleEscaped:
                return ReadScriptDataDoubleEscaped();
            case HtmlTokenizerState.ScriptDataDoubleEscapedDash:
                return ReadScriptDataDoubleEscapedDash();
            case HtmlTokenizerState.ScriptDataDoubleEscapedDashDash:
                return ReadScriptDataDoubleEscapedDashDash();
            case HtmlTokenizerState.ScriptDataDoubleEscapedLessThanSign:
                return ReadScriptDataDoubleEscapedLessThanSign();
            case HtmlTokenizerState.ScriptDataDoubleEscapeEnd:
                return ReadScriptDataDoubleEscapeEnd();
            case HtmlTokenizerState.BeforeAttributeName:
                return ReadBeforeAttributeName();
            case HtmlTokenizerState.AttributeName:
                return ReadAttributeName();
            case HtmlTokenizerState.AfterAttributeName:
                return ReadAfterAttributeName();
            case HtmlTokenizerState.BeforeAttributeValue:
                return ReadBeforeAttributeValue();
            case HtmlTokenizerState.AttributeValueDoubleQuoted:
                return ReadAttributeValueQuoted('"', DoubleQuotedValueStops);
            case HtmlTokenizerState.AttributeValueSingleQuoted:
                return ReadAttributeValueQuoted('\'', SingleQuotedValueStops);
            case HtmlTokenizerState.AttributeValueUnquoted:
                return ReadAttributeValueUnquoted();
            case HtmlTokenizerState.CharacterReferenceInAttributeValue:
                return ReadCharacterReferenceInAttributeValue();
            case HtmlTokenizerState.AfterAttributeValueQuoted:
                return ReadAfterAttributeValueQuoted();
            case HtmlTokenizerState.SelfClosingStartTag:
                return ReadSelfClosingStartTag();
            case HtmlTokenizerState.ProcessingInstructionOpen:
                return ReadProcessingInstructionOpen();
            case HtmlTokenizerState.ProcessingInstructionTarget:
                return ReadProcessingInstructionTarget();
            case HtmlTokenizerState.AfterProcessingInstructionTarget:
                return ReadAfterProcessingInstructionTarget();
            case HtmlTokenizerState.ProcessingInstructionData:
                return ReadProcessingInstructionData();
            case HtmlTokenizerState.ProcessingInstructionQuestionable:
                return ReadProcessingInstructionQuestionable();
            case HtmlTokenizerState.BogusComment:
                return ReadBogusComment();
            case HtmlTokenizerState.ContinueBogusComment:
                return ReadContinueBogusComment();
            case HtmlTokenizerState.MarkupDeclarationOpen:
                return ReadMarkupDeclarationOpen();
            case HtmlTokenizerState.CommentStart:
                return ReadCommentStart();
            case HtmlTokenizerState.CommentStartDash:
                return ReadCommentStartDash();
            case HtmlTokenizerState.Comment:
                return ReadComment();
            case HtmlTokenizerState.CommentEndDash:
                return ReadCommentEndDash();
            case HtmlTokenizerState.CommentEnd:
                return ReadCommentEnd();
            case HtmlTokenizerState.CommentEndBang:
                return ReadCommentEndBang();
            case HtmlTokenizerState.Doctype:
                return ReadDoctype();
            case HtmlTokenizerState.BeforeDoctypeName:
                return ReadBeforeDoctypeName();
            case HtmlTokenizerState.DoctypeName:
                return ReadDoctypeName();
            case HtmlTokenizerState.AfterDoctypeName:
                return ReadAfterDoctypeName();
            case HtmlTokenizerState.AfterDoctypePublicKeyword:
            case HtmlTokenizerState.BeforeDoctypePublicIdentifier:
                return ReadBeforeDoctypePublicIdentifier();
            case HtmlTokenizerState.DoctypePublicIdentifierDoubleQuoted:
                return ReadDoctypePublicIdentifier('"', DoubleQuotedIdentifierStops);
            case HtmlTokenizerState.DoctypePublicIdentifierSingleQuoted:
                return ReadDoctypePublicIdentifier('\'', SingleQuotedIdentifierStops);
            case HtmlTokenizerState.AfterDoctypePublicIdentifier:
            case HtmlTokenizerState.BetweenDoctypePublicAndSystemIdentifiers:
                return ReadBetweenDoctypePublicAndSystemIdentifiers();
            case HtmlTokenizerState.AfterDoctypeSystemKeyword:
            case HtmlTokenizerState.BeforeDoctypeSystemIdentifier:
                return ReadBeforeDoctypeSystemIdentifier();
            case HtmlTokenizerState.DoctypeSystemIdentifierDoubleQuoted:
                return ReadDoctypeSystemIdentifier('"', DoubleQuotedIdentifierStops);
            case HtmlTokenizerState.DoctypeSystemIdentifierSingleQuoted:
                return ReadDoctypeSystemIdentifier('\'', SingleQuotedIdentifierStops);
            case HtmlTokenizerState.AfterDoctypeSystemIdentifier:
                return ReadAfterDoctypeSystemIdentifier();
            case HtmlTokenizerState.BogusDoctype:
                return ReadBogusDoctype();
            case HtmlTokenizerState.CDataSection:
                return ReadCDataSection();
            case HtmlTokenizerState.CDataSectionBracket:
                return ReadCDataSectionBracket();
            case HtmlTokenizerState.CDataSectionEnd:
                return ReadCDataSectionEnd();
            default:
                throw new UnreachableException();
        }
    }
}
