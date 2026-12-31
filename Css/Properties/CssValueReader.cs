// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Reads the values of properties. One object reads all values of a style sheet.
//
// Each method starts at the next token. It returns null if the value does not start there, and then
// the stream is at the same place as before, unless a comment says otherwise. After a value, the
// stream is behind the white space.
internal sealed partial class CssValueReader
{
    private readonly CssTokenStream _stream;
    private readonly CssParserContext _context;
    private CssValueMode _mode;

    // The property that stands for the current one, if there is one.
    private CssPropertyId? _shorthand;

    // Whether the source has an old name of the property, such as "-webkit-transform". Some also
    // support old values.
    private bool _isAlias;

    // The name for values of "random()" that belong to the property.
    public string ScopeName { get; private set; } = "";

    // How many times the value used "random()" so far.
    public int RandomCount { get; set; }

    // Whether the value will belong to an element.
    public bool HasElement => _mode is not (CssValueMode.FontFace or CssValueMode.Descriptor);

    public CssValueReader(CssTokenStream stream, CssParserContext context, CssValueMode mode)
    {
        _stream = stream;
        _context = context;
        _mode = mode;
    }

    // Starts with a new property, which can be a shorthand.
    public void Start(CssPropertyId property, bool isAlias)
    {
        _shorthand = CssProperties.IsShorthand(property)
            ? property
            : null;
        _isAlias = isAlias;
        ScopeName = CssProperties.GetName(property);
        RandomCount = 0;
    }

    // Reads the value of a property that is not a shorthand, or of one part of the current
    // shorthand.
    public CssValue? ReadLonghand(CssPropertyId property)
    {
        if (PeekKeyword() is { } keyword && CssPropertyKeywords.IsValid(property, keyword))
        {
            _stream.ReadAndSkipWhiteSpace();
            return CssKeywordValue.Create(keyword);
        }

        return ReadProperty(property);
    }

    // The next token as a keyword. The result is null for other tokens and for unknown words.
    public CssValueKeyword? PeekKeyword()
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Identifier
            ? FindKeyword(token.Text.Span)
            : null;
    }

    // The name of the function that starts with the next token.
    public CssValueKeyword? PeekFunction()
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Function
            ? FindKeyword(token.Text.Span)
            : null;
    }

    public CssKeywordValue? ReadKeyword(params ReadOnlySpan<CssValueKeyword> keywords)
    {
        if (PeekKeyword() is not { } keyword || !keywords.Contains(keyword))
        {
            return null;
        }

        _stream.ReadAndSkipWhiteSpace();
        return CssKeywordValue.Create(keyword);
    }

    public bool SkipKeyword(CssValueKeyword keyword)
    {
        return ReadKeyword(keyword) is not null;
    }

    public bool SkipComma()
    {
        if (_stream.Peek().Kind is not CssTokenKind.Comma)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }

    public bool SkipSlash()
    {
        if (!_stream.Peek().IsDelimiter('/'))
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return true;
    }

    // A name that the author chose. It can be any word except the few with a meaning in every
    // property.
    public CssIdentifierValue? ReadIdentifier()
    {
        return CssIdentifierRules.IsCustom(_stream.Peek())
            ? new CssIdentifierValue(_stream.ReadAndSkipWhiteSpace().Text.ToString())
            : null;
    }

    // A name that starts with "--".
    public string? ReadDashedIdentifier()
    {
        ref readonly var token = ref _stream.Peek();
        return token.Kind is CssTokenKind.Identifier && token.Text.Span.StartsWith("--")
            ? _stream.ReadAndSkipWhiteSpace().Text.ToString()
            : null;
    }

    public CssStringValue? ReadString()
    {
        return _stream.Peek().Kind is CssTokenKind.String
            ? new CssStringValue(_stream.ReadAndSkipWhiteSpace().Text.ToString())
            : null;
    }

    // Reads the arguments of the function that starts with the next token. Nothing else can follow
    // them.
    private TResult? ReadFunction<TResult>(Func<TResult?> readArguments)
        where TResult : class
    {
        TResult? result;
        using (var block = _stream.EnterTentativeBlock())
        {
            _stream.SkipWhiteSpace();
            result = readArguments();
            if (result is null || !block.Complete())
            {
                return null;
            }
        }

        _stream.SkipWhiteSpace();
        return result;
    }

    // The case of the word does not matter.
    public static CssValueKeyword? FindKeyword(ReadOnlySpan<char> text)
    {
        if (text.Length > CssValueKeywords.MaximumLength)
        {
            return null;
        }

        Span<char> lowercaseText = stackalloc char[CssValueKeywords.MaximumLength];
        CssCharacters.ToLowercase(text, lowercaseText);
        return CssValueKeywords.Find(lowercaseText[..text.Length]);
    }
}
