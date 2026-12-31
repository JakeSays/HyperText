// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using HyperText.Css.Conditions;
using HyperText.Css.Syntax;
using HyperText.Css.Values;

namespace HyperText.Css.Properties;

// Values that stay as text, because they belong to a custom property or contain a function such as
// "var()". Their real value is different for each element. Only the arguments of these functions
// have to be valid here.
internal sealed partial class CssValueReader
{
    // The number of characters is limited because a value can refer to others, and grows each time.
    private const int MaximumUnparsedLength = 2_097_152;

    // Whether the current value contains such a function.
    private bool _hasReference;

    // Reads "inherit" and similar words, or any text. The value is behind the colon of the
    // declaration.
    public CssValue? ReadCustomProperty(bool allowsImportant, out bool isImportant)
    {
        if (ReadUniversalKeyword(allowsImportant, out isImportant) is { } keyword)
        {
            return keyword;
        }

        var options = allowsImportant
            ? CssUnparsedOptions.AllowsImportant
            : CssUnparsedOptions.None;
        return ReadUnparsed(options, out isImportant);
    }

    // Reads one of the keywords that every property has. It must be the only word of the value.
    public CssKeywordValue? ReadUniversalKeyword(bool allowsImportant, out bool isImportant)
    {
        isImportant = false;
        ref readonly var token = ref _stream.Peek();
        if (token.Kind is not CssTokenKind.Identifier || !CssIdentifierRules.IsUniversalKeyword(token.Text.Span))
        {
            return null;
        }

        var start = _stream.Position;
        var keyword = PeekKeyword().GetValueOrDefault();
        _stream.ReadAndSkipWhiteSpace();
        isImportant = allowsImportant && SkipImportant();
        if (_stream.IsAtEnd)
        {
            return CssKeywordValue.Create(keyword);
        }

        _stream.Restore(start);
        isImportant = false;
        return null;
    }

    // Skips the word "!important" after a value.
    public bool SkipImportant()
    {
        _stream.SkipWhiteSpace();
        if (_stream.IsAtEnd || !_stream.Peek().IsDelimiter('!'))
        {
            return false;
        }

        var start = _stream.Position;
        _stream.ReadAndSkipWhiteSpace();
        if (_stream.Peek().Kind is CssTokenKind.Identifier && _stream.Peek().Text.Span.Equals("important", StringComparison.OrdinalIgnoreCase))
        {
            _stream.ReadAndSkipWhiteSpace();
            return true;
        }

        _stream.Restore(start);
        return false;
    }

    // Reads everything up to the end of the declaration. If the result is null, the stream can be
    // anywhere.
    public CssUnparsedValue? ReadUnparsed(CssUnparsedOptions options, out bool isImportant)
    {
        isImportant = false;
        _hasReference = false;
        _stream.SkipWhiteSpace();
        var start = _stream.NextStart;
        var isRestricted = (options & CssUnparsedOptions.IsRestricted) != 0;
        if (!SkipUnparsed(isRestricted, CssTokenKind.EndOfFile, out var end))
        {
            return null;
        }

        if (!_hasReference && (options & CssUnparsedOptions.RequiresReference) != 0)
        {
            return null;
        }

        isImportant = (options & CssUnparsedOptions.AllowsImportant) != 0 && SkipImportant();
        _stream.SkipWhiteSpace();
        if (!_stream.IsAtEnd)
        {
            return null;
        }

        var text = TrimUnfinishedToken(_stream.GetText(start, int.Max(end - start, 0)));
        return text.Length > MaximumUnparsedLength
            ? null
            : new CssUnparsedValue(_stream.GetCompleteText(text), _hasReference, _context.BaseUri);
    }

    // Checks a text that consists only of a value.
    public CssUnparsedValue? ReadUnparsedText(string text)
    {
        var stream = new CssTokenStream(text, 0, _context.Options, []);
        return new CssValueReader(stream, _context, _mode).ReadUnparsed(CssUnparsedOptions.None, out _);
    }

    // If the end of a string or a URI is missing, white space at the end of the text belongs to it.
    // An escaped space is a character of a name, so that it stays.
    private static ReadOnlySpan<char> TrimUnfinishedToken(ReadOnlySpan<char> text)
    {
        var length = text.Length;
        while (length > 0 && CssCharacters.IsWhiteSpace(text[length - 1]))
        {
            var backslashCount = length - 1 - text[..(length - 1)].TrimEnd('\\').Length;
            if (backslashCount % 2 != 0)
            {
                break;
            }

            length--;
        }

        return text[..length];
    }

    // Stops at "!", at a semicolon, at a boundary of the caller and at the other kind of token,
    // unless they are in a block. The end is the place after the last token that is not white
    // space.
    //
    // A block with braces that is next to something else is "positioned". Only custom properties
    // can contain such a block, because a declaration would look like a nested rule otherwise.
    private bool SkipUnparsed(bool isRestricted, CssTokenKind stop, out int end)
    {
        end = _stream.Position;
        var depth = 0;
        var componentCount = 0;
        var hasBrace = false;
        var isValid = true;
        while (_stream.Peek().Kind is not CssTokenKind.EndOfFile)
        {
            if (_stream.Peek().Kind is CssTokenKind.Function && SkipReference(out var isValidReference))
            {
                _hasReference = true;
                isValid &= isValidReference;
                end = _stream.Position;
                continue;
            }

            var isAtTop = depth == 0;
            var token = _stream.Peek();
            if (token.BlockKind is CssBlockKind.Start)
            {
                depth++;
            }
            else if (token.BlockKind is CssBlockKind.End)
            {
                if (isAtTop)
                {
                    break;
                }

                depth--;
            }
            else if (isAtTop && (_stream.IsAtEnd || token.Kind == stop || token.Kind is CssTokenKind.Semicolon || token.IsDelimiter('!')))
            {
                return isValid;
            }
            else if (IsUnusable(token.Kind))
            {
                isValid = false;
            }

            if (isAtTop)
            {
                if (!isValid)
                {
                    return false;
                }

                componentCount++;
                hasBrace |= token.Kind is CssTokenKind.LeftBrace;
                if (isRestricted && hasBrace && componentCount > 1)
                {
                    return false;
                }
            }

            _stream.ReadRaw();
            if (token.Kind is not CssTokenKind.WhiteSpace)
            {
                end = _stream.Position;
            }
        }

        return isValid;
    }

    private static bool IsUnusable(CssTokenKind kind)
    {
        return kind is
            CssTokenKind.RightParenthesis or
            CssTokenKind.RightBrace or
            CssTokenKind.RightBracket or
            CssTokenKind.BadString or
            CssTokenKind.BadUrl;
    }

    // Skips the function if its value depends on the element. The result is false for all other
    // functions.
    private bool SkipReference(out bool isValid)
    {
        switch (PeekFunction())
        {
            case CssValueKeyword.Var:
                isValid = SkipVariable();
                return true;
            case CssValueKeyword.Env:
                isValid = SkipEnvironmentVariable();
                return true;
            case CssValueKeyword.Attr:
                isValid = SkipAttribute();
                return true;
            case CssValueKeyword.If:
                isValid = SkipIf();
                return true;
            case null when CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span):
                isValid = SkipCustomFunction();
                return true;
            default:
                isValid = false;
                return false;
        }
    }

    // "var(--name, fallback)"
    private bool SkipVariable()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        if (_stream.Peek().Kind is not CssTokenKind.Identifier || !CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        return _stream.IsAtEnd || SkipFallback();
    }

    // "env(name 0 1, fallback)", where the numbers belong to a screen with several parts.
    private bool SkipEnvironmentVariable()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        while (_stream.Peek().Kind is CssTokenKind.Number)
        {
            var number = _stream.ReadAndSkipWhiteSpace();
            if (!number.IsInteger || number.Number < 0)
            {
                return false;
            }
        }

        return _stream.IsAtEnd || SkipFallback();
    }

    // "attr(name type(<length>), fallback)"
    private bool SkipAttribute()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        if (_stream.Peek().Kind is not CssTokenKind.Identifier)
        {
            return false;
        }

        _stream.ReadAndSkipWhiteSpace();
        if (_stream.IsAtEnd)
        {
            return true;
        }

        var type = CssAttributeType.Read(_stream);
        return (type is not null && _stream.IsAtEnd) || SkipFallback();
    }

    // The comma and any text up to the end of the function.
    private bool SkipFallback()
    {
        return SkipComma() && SkipUnparsed(false, CssTokenKind.EndOfFile, out _) && _stream.IsAtEnd;
    }

    // "if(media(print): black; else: red)"
    private bool SkipIf()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        var parser = new CssIfConditionParser(_stream, _context);
        while (!_stream.IsAtEnd)
        {
            if (parser.ReadTest() is null || _stream.Peek().Kind is not CssTokenKind.Colon)
            {
                return false;
            }

            _stream.ReadAndSkipWhiteSpace();
            if (!SkipUnparsed(false, CssTokenKind.EndOfFile, out _))
            {
                return false;
            }

            if (_stream.IsAtEnd)
            {
                return true;
            }

            if (_stream.Peek().Kind is not CssTokenKind.Semicolon)
            {
                return false;
            }

            _stream.ReadAndSkipWhiteSpace();
            if (_stream.IsAtEnd)
            {
                return true;
            }
        }

        return false;
    }

    // "--name(first, {second, with a comma})"
    private bool SkipCustomFunction()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        while (!_stream.IsAtEnd)
        {
            var isValid = _stream.Peek().Kind is CssTokenKind.LeftBrace
                ? SkipArgumentInBraces()
                : SkipArgument();
            if (!isValid)
            {
                return false;
            }

            if (_stream.IsAtEnd)
            {
                return true;
            }

            // An argument cannot be empty.
            if (!SkipComma() || _stream.IsAtEnd || _stream.Peek().Kind is CssTokenKind.Comma)
            {
                return false;
            }
        }

        return true;
    }

    private bool SkipArgumentInBraces()
    {
        using var block = _stream.EnterBlock();
        _stream.SkipWhiteSpace();
        return !_stream.IsAtEnd && SkipUnparsed(false, CssTokenKind.EndOfFile, out _) && _stream.IsAtEnd;
    }

    private bool SkipArgument()
    {
        // The form "--name: value" is reserved for later versions of CSS.
        if (_stream.Peek().Kind is CssTokenKind.Identifier && CssIdentifierRules.IsCustomProperty(_stream.Peek().Text.Span))
        {
            var start = _stream.Position;
            _stream.ReadAndSkipWhiteSpace();
            if (_stream.Peek().Kind is CssTokenKind.Colon)
            {
                return false;
            }

            _stream.Restore(start);
        }

        return SkipUnparsed(true, CssTokenKind.Comma, out _);
    }
}
