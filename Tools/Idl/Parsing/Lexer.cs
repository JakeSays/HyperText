// Copyright (c) Jake Helfert
// Licensed under the MIT License.

using System;
using System.Collections.Frozen;
using System.Collections.Generic;
using HyperText.Idl.Diagnostics;
using HyperText.Idl.Text;

namespace HyperText.Idl.Parsing;

/// <summary>
/// Hands out tokens one at a time, on demand from the parser. Whitespace and comments are dropped,
/// since the spec allows them between any two terminals and ignores them.
/// </summary>
/// <remarks>
/// Two rules from the spec drive the shape of this. **Longest match wins**, so a leading <c>-</c>
/// or <c>.</c> cannot be classified until the characters after it have been examined: <c>-1</c> is
/// an integer, <c>-Infinity</c> an identifier, <c>-.5</c> a decimal and a bare <c>-</c> a
/// punctuator. And **a match that could be a keyword is the keyword**, which is why every scanned
/// identifier goes through the keyword table before it is handed back.
///
/// Pulling rather than producing a whole array leaves room for the parser to steer scanning, since
/// nothing is read until it is asked for. Nothing steers it today: the spec defines tokenization
/// without reference to context, and the case that looks like it needs a mode — a keyword standing
/// where the grammar wants a name, as in <c>attribute long required;</c> — is settled by the parser
/// accepting keyword tokens in those positions, not by lexing them differently.
///
/// Almost nothing is a lexical error, because the grammar's <c>other</c> terminal accepts any
/// single character that is neither whitespace nor alphanumeric. The two exceptions are an
/// unterminated string literal and an unterminated block comment, which the regexes simply fail to
/// match; reporting them beats emitting the pile of junk tokens a literal reading would produce.
///
/// One document per instance.
/// </remarks>
internal sealed class Lexer
{
    private static readonly FrozenDictionary<string, TokenKind> Keywords = CreateKeywords();

    private static readonly FrozenDictionary<string, TokenKind>.AlternateLookup<ReadOnlySpan<char>>
        KeywordLookup = Keywords.GetAlternateLookup<ReadOnlySpan<char>>();

    private readonly SourceDocument _document;
    private readonly DiagnosticBag _diagnostics;
    private readonly string _content;

    private int _offset;
    private int _line = 1;
    private int _lineStart;

    private bool AtEnd => _offset >= _content.Length;

    private SourcePosition Position => new(_offset, _line, _offset - _lineStart + 1);

    public Lexer(SourceDocument document, DiagnosticBag diagnostics)
    {
        _document = document;
        _diagnostics = diagnostics;
        _content = document.Content;
    }

    /// <summary>
    /// Reads the next token. Once the document runs out this keeps returning
    /// <see cref="TokenKind.EndOfFile"/> rather than failing, so a parser recovering from an error
    /// cannot run off the end.
    /// </summary>
    /// <remarks>
    /// There is deliberately no peek. The caller holds the one token of lookahead an LL(1) parser
    /// needs; buffering it here would mean scanning a token before the parser has had a chance to
    /// say anything about how it should be scanned.
    /// </remarks>
    public Token Next()
    {
        SkipTrivia();

        var start = Position;

        if (AtEnd)
        {
            return new Token(TokenKind.EndOfFile, _document, start, start);
        }

        var kind = ScanToken();
        return new Token(kind, _document, start, Position);
    }

    private TokenKind ScanToken()
    {
        var c = _content[_offset];

        if (c == '"')
        {
            ScanStringLiteral();
            return TokenKind.StringLiteral;
        }

        // Ahead of the number scan, which would otherwise take the first two characters of "..."
        // for a malformed decimal, and ahead of the plain period.
        if (c == '.' && Matches("..."))
        {
            _offset += 3;
            return TokenKind.Ellipsis;
        }

        if (TryScanNumber(out var numberKind))
        {
            return numberKind;
        }

        if (TryScanIdentifier(out var identifierKind))
        {
            return identifierKind;
        }

        if (c == '#' && OnlyWhitespaceSinceLineStart())
        {
            _offset++;
            return TokenKind.Hash;
        }

        _offset++;
        return PunctuatorKind(c);
    }

    private void ScanStringLiteral()
    {
        var start = Position;

        AdvanceOne();

        while (!AtEnd)
        {
            var closing = _content[_offset] == '"';
            AdvanceOne();

            if (closing)
            {
                return;
            }
        }

        _diagnostics.AddError("unterminated string literal", _document, start, Position);
    }

    /// <summary>
    /// Matches <c>decimal</c> and <c>integer</c> at the current position and takes whichever ran
    /// longer, which is what makes <c>1</c> an integer and <c>1.</c> a decimal.
    /// </summary>
    private bool TryScanNumber(out TokenKind kind)
    {
        var afterSign = _content[_offset] == '-'
            ? _offset + 1
            : _offset;

        var decimalEnd = MatchDecimal(afterSign);
        var integerEnd = MatchInteger(afterSign);

        if (decimalEnd > integerEnd)
        {
            _offset = decimalEnd;
            kind = TokenKind.DecimalLiteral;
            return true;
        }

        if (integerEnd > afterSign)
        {
            _offset = integerEnd;
            kind = TokenKind.IntegerLiteral;
            return true;
        }

        kind = TokenKind.Other;
        return false;
    }

    /// <summary>
    /// <c>([0-9]+\.[0-9]*|[0-9]*\.[0-9]+)([Ee][+-]?[0-9]+)?|[0-9]+[Ee][+-]?[0-9]+</c>. Returns the
    /// index after the match, or <paramref name="start"/> when there is none.
    /// </summary>
    private int MatchDecimal(int start)
    {
        var afterFraction = MatchFraction(start);

        if (afterFraction > start)
        {
            var afterExponent = MatchExponent(afterFraction);

            return afterExponent > afterFraction
                ? afterExponent
                : afterFraction;
        }

        // The second alternative has no fractional part, so the exponent is not optional.
        var afterDigits = MatchDigits(start);

        if (afterDigits > start)
        {
            var afterExponent = MatchExponent(afterDigits);

            if (afterExponent > afterDigits)
            {
                return afterExponent;
            }
        }

        return start;
    }

    /// <summary><c>[0-9]+\.[0-9]*|[0-9]*\.[0-9]+</c> — digits on at least one side of the dot.
    /// </summary>
    private int MatchFraction(int start)
    {
        var afterLeading = MatchDigits(start);

        if (afterLeading >= _content.Length || _content[afterLeading] != '.')
        {
            return start;
        }

        var afterDot = afterLeading + 1;
        var afterTrailing = MatchDigits(afterDot);

        if (afterLeading > start || afterTrailing > afterDot)
        {
            return afterTrailing;
        }

        return start;
    }

    /// <summary><c>[Ee][+-]?[0-9]+</c>.</summary>
    private int MatchExponent(int start)
    {
        if (start >= _content.Length || _content[start] is not ('e' or 'E'))
        {
            return start;
        }

        var afterSign = start + 1;

        if (afterSign < _content.Length && _content[afterSign] is '+' or '-')
        {
            afterSign++;
        }

        var afterDigits = MatchDigits(afterSign);

        return afterDigits > afterSign
            ? afterDigits
            : start;
    }

    /// <summary><c>[1-9][0-9]*|0[Xx][0-9A-Fa-f]+|0[0-7]*</c>.</summary>
    private int MatchInteger(int start)
    {
        if (start >= _content.Length)
        {
            return start;
        }

        var c = _content[start];

        if (c != '0')
        {
            return char.IsAsciiDigit(c)
                ? MatchDigits(start)
                : start;
        }

        var afterZero = start + 1;

        if (afterZero < _content.Length && _content[afterZero] is 'x' or 'X')
        {
            var afterHex = MatchHexDigits(afterZero + 1);

            if (afterHex > afterZero + 1)
            {
                return afterHex;
            }
        }

        var end = afterZero;

        while (end < _content.Length && _content[end] is >= '0' and <= '7')
        {
            end++;
        }

        return end;
    }

    private int MatchDigits(int start)
    {
        var end = start;

        while (end < _content.Length && char.IsAsciiDigit(_content[end]))
        {
            end++;
        }

        return end;
    }

    private int MatchHexDigits(int start)
    {
        var end = start;

        while (end < _content.Length && char.IsAsciiHexDigit(_content[end]))
        {
            end++;
        }

        return end;
    }

    /// <summary>
    /// <c>[_-]?[A-Za-z][0-9A-Z_a-z-]*</c>, then the keyword table. The leading <c>_</c> is an
    /// escape and stays in the token text; dropping it to recover the real name is the parser's
    /// job.
    /// </summary>
    private bool TryScanIdentifier(out TokenKind kind)
    {
        var start = _offset;
        var end = start;

        if (_content[end] is '_' or '-')
        {
            end++;
        }

        if (end >= _content.Length || !char.IsAsciiLetter(_content[end]))
        {
            kind = TokenKind.Other;
            return false;
        }

        end++;

        while (end < _content.Length && IsIdentifierPart(_content[end]))
        {
            end++;
        }

        var text = _content.AsSpan(start, end - start);
        _offset = end;

        kind = KeywordLookup.TryGetValue(text, out var keyword)
            ? keyword
            : TokenKind.Identifier;
        return true;
    }

    private static bool IsIdentifierPart(char c) =>
        char.IsAsciiLetterOrDigit(c) || c is '_' or '-';

    /// <summary>
    /// Whether the current position is the first non-whitespace on its line, which is what makes a
    /// <c>#</c> a directive rather than the grammar's <c>other</c>. Comments do not count as
    /// whitespace here: a <c>#</c> after <c>/* x */</c> is not opening a directive.
    /// </summary>
    private bool OnlyWhitespaceSinceLineStart()
    {
        for (var index = _lineStart; index < _offset; index++)
        {
            if (_content[index] is not ('\t' or ' '))
            {
                return false;
            }
        }

        return true;
    }

    private void SkipTrivia()
    {
        while (!AtEnd)
        {
            var c = _content[_offset];

            if (c is '\t' or '\n' or '\r' or ' ')
            {
                AdvanceOne();
                continue;
            }

            if (c != '/' || _offset + 1 >= _content.Length)
            {
                return;
            }

            var next = _content[_offset + 1];

            if (next == '/')
            {
                SkipLineComment();
                continue;
            }

            if (next == '*')
            {
                SkipBlockComment();
                continue;
            }

            return;
        }
    }

    /// <summary>Leaves the line break in place, since it is whitespace in its own right.</summary>
    private void SkipLineComment()
    {
        while (!AtEnd && _content[_offset] is not ('\n' or '\r'))
        {
            _offset++;
        }
    }

    private void SkipBlockComment()
    {
        var start = Position;

        _offset += 2;

        while (!AtEnd)
        {
            if (_content[_offset] == '*' && Matches("*/"))
            {
                _offset += 2;
                return;
            }

            AdvanceOne();
        }

        _diagnostics.AddError("unterminated block comment", _document, start, Position);
    }

    /// <summary>
    /// Consumes one character, keeping the line and column bookkeeping right. Only the scanners
    /// that can cross a line break need this — a string literal may contain one, and a block
    /// comment usually does.
    /// </summary>
    private void AdvanceOne()
    {
        var c = _content[_offset];
        _offset++;

        if (c == '\r')
        {
            if (!AtEnd && _content[_offset] == '\n')
            {
                _offset++;
            }
        }
        else if (c != '\n')
        {
            return;
        }

        _line++;
        _lineStart = _offset;
    }

    private bool Matches(string text) =>
        _content.AsSpan(_offset).StartsWith(text, StringComparison.Ordinal);

    private static TokenKind PunctuatorKind(char c) => c switch
    {
        '(' => TokenKind.OpenParen,
        ')' => TokenKind.CloseParen,
        '[' => TokenKind.OpenBracket,
        ']' => TokenKind.CloseBracket,
        '{' => TokenKind.OpenBrace,
        '}' => TokenKind.CloseBrace,
        ',' => TokenKind.Comma,
        ':' => TokenKind.Colon,
        ';' => TokenKind.Semicolon,
        '.' => TokenKind.Period,
        '<' => TokenKind.LessThan,
        '>' => TokenKind.GreaterThan,
        '=' => TokenKind.Equals,
        '?' => TokenKind.QuestionMark,
        '*' => TokenKind.Asterisk,
        '-' => TokenKind.Minus,
        _ => TokenKind.Other,
    };

    /// <summary>
    /// The words that get a kind of their own: the definition and member introducers, and the six
    /// literals.
    /// </summary>
    /// <remarks>
    /// Type names are not here. <c>DOMString</c> and <c>ArrayBuffer</c> name types rather than
    /// steering the grammar, and whether a word is a type depends on the position it appears in —
    /// which is the parser's business, not this table's. Classifying them here is what would make
    /// <c>DOMString string</c> fail to parse, since the argument name is not in type position and
    /// so is not a type at all.
    /// </remarks>
    private static FrozenDictionary<string, TokenKind> CreateKeywords()
    {
        var keywords = new Dictionary<string, TokenKind>(StringComparer.Ordinal)
        {
            ["Infinity"] = TokenKind.Infinity,
            ["-Infinity"] = TokenKind.NegativeInfinity,
            ["NaN"] = TokenKind.Nan,
            ["async_iterable"] = TokenKind.AsyncIterable,
            ["attribute"] = TokenKind.Attribute,
            ["callback"] = TokenKind.Callback,
            ["const"] = TokenKind.Const,
            ["constructor"] = TokenKind.Constructor,
            ["deleter"] = TokenKind.Deleter,
            ["dictionary"] = TokenKind.Dictionary,
            ["enum"] = TokenKind.Enum,
            ["false"] = TokenKind.False,
            ["getter"] = TokenKind.Getter,
            ["includes"] = TokenKind.Includes,
            ["inherit"] = TokenKind.Inherit,
            ["interface"] = TokenKind.Interface,
            ["iterable"] = TokenKind.Iterable,
            ["maplike"] = TokenKind.Maplike,
            ["mixin"] = TokenKind.Mixin,
            ["namespace"] = TokenKind.Namespace,
            ["null"] = TokenKind.Null,
            ["optional"] = TokenKind.Optional,
            ["or"] = TokenKind.Or,
            ["partial"] = TokenKind.Partial,
            ["readonly"] = TokenKind.ReadOnly,
            ["required"] = TokenKind.Required,
            ["setlike"] = TokenKind.Setlike,
            ["setter"] = TokenKind.Setter,
            ["static"] = TokenKind.Static,
            ["stringifier"] = TokenKind.Stringifier,
            ["true"] = TokenKind.True,
            ["typedef"] = TokenKind.Typedef,
        };

        return keywords.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
