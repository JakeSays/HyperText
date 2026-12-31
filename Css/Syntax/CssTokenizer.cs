// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HyperText.Css.Syntax;

// The tokenizer of CSS Syntax. The standard first replaces NUL and lone surrogates in the whole
// text. Here that happens where such a character is found, so that a token can be a part of the
// original text.
internal sealed class CssTokenizer
{
    // The end of the text. A NUL in the text itself becomes a replacement character first.
    private const char EndOfText = '\0';
    private const char ReplacementCharacter = '\uFFFD';
    private const string UrlName = "url";
    private const string CommentEnd = "*/";
    private const int DecimalBase = 10;
    private const int HexadecimalBase = 16;
    private const int MaximumHexadecimalDigitCount = 6;

    // Integers of this length are always exact, so they do not need the slower general conversion.
    private const int ExactDigitCount = 15;

    private static readonly SearchValues<char> SingleQuotedStringEnds = SearchValues.Create("'\\\n\r\f\0");
    private static readonly SearchValues<char> DoubleQuotedStringEnds = SearchValues.Create("\"\\\n\r\f\0");

    private readonly List<CssTokenKind> _openBlocks = [];
    private string _source;

    // The place after the last token.
    public int Position { get; private set; }

    // Where the last token starts. Comments in front of it do not count.
    public int TokenStart { get; private set; }

    // Only the descriptor "unicode-range" allows these tokens. Everywhere else, "u+a" can be a part
    // of a selector.
    public bool AllowsUnicodeRanges { get; set; }

    public bool IsAtEnd => Position >= _source.Length;

    public CssTokenizer(string source, int position = 0)
    {
        _source = source;
        Position = position;
    }

    public void Reset(string source, int position)
    {
        _source = source;
        Position = position;
        TokenStart = position;
        AllowsUnicodeRanges = false;
        _openBlocks.Clear();
    }

    public ReadOnlySpan<char> GetText(int start, int length)
    {
        return _source.AsSpan(start, length);
    }

    public CssToken ReadToken()
    {
        while (true)
        {
            var token = ReadTokenOrComment();
            if (token.Kind is not CssTokenKind.Comment)
            {
                return token;
            }
        }
    }

    public CssToken ReadTokenOrComment()
    {
        TokenStart = Position;
        if (Position >= _source.Length)
        {
            return new CssToken(CssTokenKind.EndOfFile);
        }

        var character = _source[Position];
        switch (character)
        {
            case '\t':
            case '\n':
            case '\f':
            case '\r':
            case ' ':
                SkipWhiteSpace();
                return new CssToken(CssTokenKind.WhiteSpace);
            case '\'':
            case '"':
                return ReadString(character);
            case >= '0' and <= '9':
                return ReadNumeric();
            case '(':
                return StartBlock(CssTokenKind.LeftParenthesis);
            case ')':
                return EndBlock(CssTokenKind.RightParenthesis, CssTokenKind.LeftParenthesis);
            case '[':
                return StartBlock(CssTokenKind.LeftBracket);
            case ']':
                return EndBlock(CssTokenKind.RightBracket, CssTokenKind.LeftBracket);
            case '{':
                return StartBlock(CssTokenKind.LeftBrace);
            case '}':
                return EndBlock(CssTokenKind.RightBrace, CssTokenKind.LeftBrace);
            case '+':
            case '.':
                return StartsNumber(character)
                    ? ReadNumeric()
                    : ReadDelimiter();
            case '-':
                return ReadAfterHyphen();
            case '*':
                return ReadMatch('=', CssTokenKind.SubstringMatch);
            case '^':
                return ReadMatch('=', CssTokenKind.PrefixMatch);
            case '$':
                return ReadMatch('=', CssTokenKind.SuffixMatch);
            case '~':
                return ReadMatch('=', CssTokenKind.IncludeMatch);
            case '|':
                return Peek(1) is '|'
                    ? ReadSymbol(CssTokenKind.Column, 2)
                    : ReadMatch('=', CssTokenKind.DashMatch);
            case '<':
                return _source.AsSpan(Position).StartsWith("<!--")
                    ? ReadSymbol(CssTokenKind.CommentOpen, 4)
                    : ReadDelimiter();
            case ',':
                return ReadSymbol(CssTokenKind.Comma, 1);
            case ':':
                return ReadSymbol(CssTokenKind.Colon, 1);
            case ';':
                return ReadSymbol(CssTokenKind.Semicolon, 1);
            case '/':
                return Peek(1) is '*'
                    ? ReadComment()
                    : ReadDelimiter();
            case '\\':
                return CssCharacters.IsEscape(character, Peek(1))
                    ? ReadWord()
                    : ReadDelimiter();
            case '#':
                return ReadHash();
            case '@':
                return ReadAtKeyword();
            case 'u':
            case 'U':
                return StartsUnicodeRange()
                    ? ReadUnicodeRange()
                    : ReadWord();
            default:
                return CssCharacters.IsNameStart(character) || character is '\0'
                    ? ReadWord()
                    : ReadDelimiter();
        }
    }

    // Goes back to an earlier place and returns the token there. In between, blocks can only have
    // been entered and left completely. So the last token is the only one whose effect on the open
    // blocks has to be reversed.
    public CssToken Restore(CssToken lastToken, int position)
    {
        switch (lastToken.BlockKind)
        {
            case CssBlockKind.Start:
                LeaveBlock();
                break;
            case CssBlockKind.End:
                _openBlocks.Add(GetStartKind(lastToken.Kind));
                break;
            case CssBlockKind.None:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(lastToken), lastToken.BlockKind, "The kind is not defined.");
        }

        Position = position;
        return ReadToken();
    }

    public void LeaveBlock()
    {
        _openBlocks.RemoveAt(_openBlocks.Count - 1);
    }

    private static CssTokenKind GetStartKind(CssTokenKind endKind)
    {
        return endKind switch
        {
            CssTokenKind.RightParenthesis => CssTokenKind.LeftParenthesis,
            CssTokenKind.RightBracket => CssTokenKind.LeftBracket,
            CssTokenKind.RightBrace => CssTokenKind.LeftBrace,
            _ => throw new ArgumentOutOfRangeException(nameof(endKind), endKind, "The token does not end a block."),
        };
    }

    // The character at a distance from the current place. NUL can be a character of the text or
    // stand for its end.
    private char Peek(int distance)
    {
        var index = Position + distance;
        return index < _source.Length
            ? _source[index]
            : EndOfText;
    }

    // The next character, in the form that the standard defines.
    private char PeekReplaced()
    {
        if (Position >= _source.Length)
        {
            return EndOfText;
        }

        var character = _source[Position];
        var isLone = char.IsSurrogate(character) && IsLoneSurrogate(character);
        return character is '\0' || isLone
            ? ReplacementCharacter
            : character;
    }

    private bool IsLoneSurrogate(char character)
    {
        return char.IsHighSurrogate(character)
            ? !char.IsLowSurrogate(Peek(1))
            : Position == 0 || !char.IsHighSurrogate(_source[Position - 1]);
    }

    private char ReadCharacter()
    {
        var character = PeekReplaced();
        if (Position < _source.Length)
        {
            Position++;
        }

        return character;
    }

    private CssToken ReadSymbol(CssTokenKind kind, int length)
    {
        Position += length;
        return new CssToken(kind);
    }

    private CssToken ReadDelimiter()
    {
        var character = _source[Position];
        Position++;
        return CssToken.CreateDelimiter(character);
    }

    // For characters that form a special token together with the next one.
    private CssToken ReadMatch(char next, CssTokenKind kind)
    {
        return Peek(1) == next
            ? ReadSymbol(kind, 2)
            : ReadDelimiter();
    }

    private CssToken StartBlock(CssTokenKind kind)
    {
        Position++;
        _openBlocks.Add(kind);
        return new CssToken(kind, CssBlockKind.Start);
    }

    private CssToken EndBlock(CssTokenKind kind, CssTokenKind startKind)
    {
        Position++;
        if (_openBlocks.Count == 0 || _openBlocks[^1] != startKind)
        {
            return new CssToken(kind);
        }

        LeaveBlock();
        return new CssToken(kind, CssBlockKind.End);
    }

    private CssToken ReadAfterHyphen()
    {
        if (StartsNumber('-'))
        {
            return ReadNumeric();
        }

        if (Peek(1) is '-' && Peek(2) is '>')
        {
            return ReadSymbol(CssTokenKind.CommentClose, 3);
        }

        return StartsIdentifier(0)
            ? ReadWord()
            : ReadDelimiter();
    }

    private CssToken ReadHash()
    {
        var next = Peek(1);
        var hasName = CssCharacters.IsName(next) || CssCharacters.IsEscape(next, Peek(2)) || (next is '\0' && Position + 1 < _source.Length);
        if (!hasName)
        {
            return ReadDelimiter();
        }

        var isId = StartsIdentifier(1);
        Position++;
        return CssToken.CreateHash(ReadName(), isId);
    }

    private CssToken ReadAtKeyword()
    {
        if (!StartsIdentifier(1))
        {
            return ReadDelimiter();
        }

        Position++;
        return new CssToken(CssTokenKind.AtKeyword, ReadName());
    }

    private CssToken ReadComment()
    {
        var length = _source.AsSpan(Position + 2).IndexOf(CommentEnd);
        Position = length < 0
            ? _source.Length
            : Position + 2 + length + CommentEnd.Length;
        return new CssToken(CssTokenKind.Comment);
    }

    private CssToken ReadNumeric()
    {
        var number = ReadNumber();
        if (StartsIdentifier(0))
        {
            return number.ToDimension(ReadName());
        }

        if (Peek(0) is not '%')
        {
            return number;
        }

        Position++;
        return number.ToPercentage();
    }

    private CssToken ReadNumber()
    {
        var sign = Peek(0) switch
        {
            '+' => CssSign.Plus,
            '-' => CssSign.Minus,
            _ => CssSign.None,
        };
        if (sign is not CssSign.None)
        {
            Position++;
        }

        var digitsStart = Position;
        SkipDigits();
        var isInteger = true;
        if (Peek(0) is '.' && char.IsAsciiDigit(Peek(1)))
        {
            isInteger = false;
            Position++;
            SkipDigits();
        }

        var exponentSignLength = Peek(1) is '+' or '-'
            ? 1
            : 0;
        if (Peek(0) is 'e' or 'E' && char.IsAsciiDigit(Peek(1 + exponentSignLength)))
        {
            isInteger = false;
            Position += 1 + exponentSignLength;
            SkipDigits();
        }

        var text = _source.AsSpan(digitsStart, Position - digitsStart);
        var absoluteNumber = isInteger && text.Length <= ExactDigitCount
            ? ConvertDigits(text)
            : double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        var number = sign is CssSign.Minus
            ? -absoluteNumber
            : absoluteNumber;
        return CssToken.CreateNumber(number, isInteger, sign);
    }

    private static double ConvertDigits(ReadOnlySpan<char> digits)
    {
        var number = 0L;
        foreach (var digit in digits)
        {
            number = (number * DecimalBase) + (digit - '0');
        }

        return number;
    }

    private void SkipDigits()
    {
        while (char.IsAsciiDigit(Peek(0)))
        {
            Position++;
        }
    }

    private void SkipWhiteSpace()
    {
        while (CssCharacters.IsWhiteSpace(Peek(0)))
        {
            Position++;
        }
    }

    // An identifier, a function or an unquoted URI.
    private CssToken ReadWord()
    {
        var name = ReadName();
        if (Peek(0) is not '(')
        {
            return new CssToken(CssTokenKind.Identifier, name);
        }

        Position++;
        if (name.Span.Equals(UrlName, StringComparison.OrdinalIgnoreCase))
        {
            // The standard keeps the white space in front of a quoted URI as a token, but nothing
            // would use that.
            SkipWhiteSpace();
            if (Peek(0) is not ('"' or '\''))
            {
                return ReadUrl();
            }
        }

        _openBlocks.Add(CssTokenKind.LeftParenthesis);
        return new CssToken(CssTokenKind.Function, name, CssBlockKind.Start);
    }

    private CssToken ReadString(char quote)
    {
        Position++;
        var rest = _source.AsSpan(Position);
        var length = quote is '"'
            ? rest.IndexOfAny(DoubleQuotedStringEnds)
            : rest.IndexOfAny(SingleQuotedStringEnds);
        if (length >= 0 && rest[length] == quote)
        {
            var text = new CssText(_source, Position, length);
            Position += length + 1;
            return new CssToken(CssTokenKind.String, text);
        }

        if (length >= 0 && CssCharacters.IsNewLine(rest[length]))
        {
            Position += length;
            return new CssToken(CssTokenKind.BadString);
        }

        return ReadReplacedString(quote);
    }

    // For a string with escape sequences or a NUL, or one that does not end.
    private CssToken ReadReplacedString(char quote)
    {
        var output = new StringBuilder();
        while (true)
        {
            var character = ReadCharacter();
            if (character == quote || character is EndOfText)
            {
                return new CssToken(CssTokenKind.String, new CssText(output.ToString()));
            }

            if (CssCharacters.IsNewLine(character))
            {
                Position--;
                return new CssToken(CssTokenKind.BadString);
            }

            if (character is not '\\')
            {
                output.Append(character);
            }
            else if (CssCharacters.IsNewLine(Peek(0)))
            {
                // A line break after a backslash is not a part of the string.
                SkipSingleWhiteSpace();
            }
            else if (Position < _source.Length)
            {
                AppendEscape(output);
            }
        }
    }

    private CssToken ReadUrl()
    {
        SkipWhiteSpace();
        var end = Position;
        while (end < _source.Length && IsPlainUrlCharacter(_source[end]))
        {
            end++;
        }

        if (end < _source.Length && _source[end] is ')')
        {
            var text = new CssText(_source, Position, end - Position);
            Position = end + 1;
            return new CssToken(CssTokenKind.Url, text);
        }

        return ReadReplacedUrl();
    }

    private static bool IsPlainUrlCharacter(char character)
    {
        return character is > ' ' and not ('\\' or '"' or '\'' or '(' or ')' or '\u007F');
    }

    // For a URI with escape sequences or a NUL, or one that does not end directly after its text.
    private CssToken ReadReplacedUrl()
    {
        var output = new StringBuilder();
        while (true)
        {
            var character = ReadCharacter();
            if (character is ')' or EndOfText)
            {
                return new CssToken(CssTokenKind.Url, new CssText(output.ToString()));
            }

            if (CssCharacters.IsWhiteSpace(character))
            {
                SkipWhiteSpace();
                if (Position < _source.Length && _source[Position] is not ')')
                {
                    break;
                }

                ReadCharacter();
                return new CssToken(CssTokenKind.Url, new CssText(output.ToString()));
            }

            if (character is '"' or '\'' or '(' || CssCharacters.IsNonPrintable(character))
            {
                break;
            }

            if (character is not '\\')
            {
                output.Append(character);
            }
            else if (CssCharacters.IsEscape(character, Peek(0)))
            {
                AppendEscape(output);
            }
            else
            {
                break;
            }
        }

        SkipBadUrl();
        return new CssToken(CssTokenKind.BadUrl);
    }

    private void SkipBadUrl()
    {
        while (true)
        {
            var character = ReadCharacter();
            if (character is ')' or EndOfText)
            {
                return;
            }

            if (CssCharacters.IsEscape(character, Peek(0)))
            {
                ReadEscape();
            }
        }
    }

    private bool StartsUnicodeRange()
    {
        return AllowsUnicodeRanges && Peek(1) is '+' && (Peek(2) is '?' || char.IsAsciiHexDigit(Peek(2)));
    }

    // Reads a range such as "U+26", "U+0-7F" or "U+4??".
    private CssToken ReadUnicodeRange()
    {
        Position += 2;
        var first = ReadHexadecimal(MaximumHexadecimalDigitCount, out var digitCount);
        var last = first;
        if (digitCount < MaximumHexadecimalDigitCount && Peek(0) is '?')
        {
            while (digitCount < MaximumHexadecimalDigitCount && Peek(0) is '?')
            {
                first *= HexadecimalBase;
                last = (last * HexadecimalBase) + HexadecimalBase - 1;
                digitCount++;
                Position++;
            }
        }
        else if (Peek(0) is '-' && char.IsAsciiHexDigit(Peek(1)))
        {
            Position++;
            last = ReadHexadecimal(MaximumHexadecimalDigitCount, out _);
        }

        return CssToken.CreateUnicodeRange(first, last);
    }

    private int ReadHexadecimal(int maximumDigitCount, out int digitCount)
    {
        var number = 0;
        digitCount = 0;
        while (digitCount < maximumDigitCount && char.IsAsciiHexDigit(Peek(0)))
        {
            number = (number * HexadecimalBase) + GetHexadecimalValue(Peek(0));
            digitCount++;
            Position++;
        }

        return number;
    }

    private static int GetHexadecimalValue(char digit)
    {
        return char.IsAsciiDigit(digit)
            ? digit - '0'
            : char.ToLowerInvariant(digit) - 'a' + DecimalBase;
    }

    // The result is a part of the source, unless the name contains an escape sequence.
    private CssText ReadName()
    {
        var end = Position;
        while (end < _source.Length)
        {
            var character = _source[end];
            if (char.IsHighSurrogate(character) && end + 1 < _source.Length && char.IsLowSurrogate(_source[end + 1]))
            {
                end += 2;
                continue;
            }

            if (character is '\0' or '\\' || char.IsSurrogate(character))
            {
                return ReadReplacedName();
            }

            if (!CssCharacters.IsName(character))
            {
                break;
            }

            end++;
        }

        var name = new CssText(_source, Position, end - Position);
        Position = end;
        return name;
    }

    private CssText ReadReplacedName()
    {
        var output = new StringBuilder();
        while (true)
        {
            var character = PeekReplaced();
            if (CssCharacters.IsName(character))
            {
                Position++;
                output.Append(character);
            }
            else if (CssCharacters.IsEscape(character, Peek(1)))
            {
                Position++;
                AppendEscape(output);
            }
            else
            {
                return new CssText(output.ToString());
            }
        }
    }

    private void AppendEscape(StringBuilder output)
    {
        var codePoint = ReadEscape();
        if (codePoint <= char.MaxValue)
        {
            output.Append((char)codePoint);
        }
        else
        {
            output.Append(new Rune(codePoint));
        }
    }

    // Reads the rest of an escape sequence after the backslash. The result can be the first half of
    // a surrogate pair. Then the other half follows in the text.
    private int ReadEscape()
    {
        if (!char.IsAsciiHexDigit(Peek(0)))
        {
            var character = ReadCharacter();
            return character is EndOfText
                ? ReplacementCharacter
                : character;
        }

        var codePoint = ReadHexadecimal(MaximumHexadecimalDigitCount, out _);
        SkipSingleWhiteSpace();
        return codePoint == 0 || !Rune.IsValid(codePoint)
            ? ReplacementCharacter
            : codePoint;
    }

    // A carriage return and a line feed together count as one line break.
    private void SkipSingleWhiteSpace()
    {
        if (Peek(0) is '\r' && Peek(1) is '\n')
        {
            Position += 2;
        }
        else if (CssCharacters.IsWhiteSpace(Peek(0)))
        {
            Position++;
        }
    }

    // Whether the current character, which is a sign or a decimal point, starts a number.
    private bool StartsNumber(char first)
    {
        return first is '.'
            ? char.IsAsciiDigit(Peek(1))
            : char.IsAsciiDigit(Peek(1)) || (Peek(1) is '.' && char.IsAsciiDigit(Peek(2)));
    }

    // Whether an identifier starts at a distance from the current place.
    private bool StartsIdentifier(int distance)
    {
        var first = Peek(distance);
        if (first is '-')
        {
            return Peek(distance + 1) is '-' || StartsName(distance + 1);
        }

        return StartsName(distance);
    }

    // A NUL in the text becomes a replacement character, which can start a name.
    private bool StartsName(int distance)
    {
        var first = Peek(distance);
        return CssCharacters.IsNameStart(first)
            || CssCharacters.IsEscape(first, Peek(distance + 1))
            || (first is '\0' && Position + distance < _source.Length);
    }
}
