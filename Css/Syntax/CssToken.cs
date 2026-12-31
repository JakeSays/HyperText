// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Globalization;
using System.Text;

namespace HyperText.Css.Syntax;

// The smallest unit of CSS, such as a word, a number or a bracket.
internal readonly struct CssToken : IEquatable<CssToken>
{
    private const int CodePointBits = 32;

    // The bits of a number, or the first and the last code point of a range.
    private readonly long _value;

    public CssTokenKind Kind { get; }

    public CssBlockKind BlockKind { get; }

    // The unit of a number, if it is a known one.
    public CssUnit Unit { get; }

    public CssSign Sign { get; }

    // The character of a delimiter.
    public char Delimiter { get; }

    // Whether a number lacks a fraction and an exponent, even if its value is a whole number.
    public bool IsInteger { get; }

    // Whether the text after "#" is a valid identifier, and not only the digits of a color.
    public bool IsId { get; }

    // A name, a string, a URI or the unit of a dimension. Escape sequences are already replaced.
    public CssText Text { get; }

    public double Number => BitConverter.Int64BitsToDouble(_value);

    public int FirstCodePoint => (int)(_value >> CodePointBits);

    public int LastCodePoint => (int)_value;

    public CssToken(CssTokenKind kind, CssBlockKind blockKind = CssBlockKind.None)
    {
        Kind = kind;
        BlockKind = blockKind;
    }

    public CssToken(CssTokenKind kind, CssText text, CssBlockKind blockKind = CssBlockKind.None)
    {
        Kind = kind;
        Text = text;
        BlockKind = blockKind;
    }

    private CssToken(char delimiter)
    {
        Kind = CssTokenKind.Delimiter;
        Delimiter = delimiter;
    }

    private CssToken(CssText hash, bool isId)
    {
        Kind = CssTokenKind.Hash;
        Text = hash;
        IsId = isId;
    }

    private CssToken(CssTokenKind kind, long value, bool isInteger, CssSign sign, CssUnit unit, CssText unitText)
    {
        Kind = kind;
        _value = value;
        IsInteger = isInteger;
        Sign = sign;
        Unit = unit;
        Text = unitText;
    }

    private CssToken(int firstCodePoint, int lastCodePoint)
    {
        Kind = CssTokenKind.UnicodeRange;
        _value = ((long)firstCodePoint << CodePointBits) | (uint)lastCodePoint;
    }

    public static CssToken CreateDelimiter(char character)
    {
        return new CssToken(character);
    }

    public static CssToken CreateHash(CssText text, bool isId)
    {
        return new CssToken(text, isId);
    }

    // Browsers do not support larger numbers than those of the type "float".
    public static CssToken CreateNumber(double number, bool isInteger, CssSign sign)
    {
        var value = double.Clamp(number, float.MinValue, float.MaxValue);
        return new CssToken(CssTokenKind.Number, BitConverter.DoubleToInt64Bits(value), isInteger, sign, CssUnit.Number, default);
    }

    public static CssToken CreateUnicodeRange(int firstCodePoint, int lastCodePoint)
    {
        return new CssToken(firstCodePoint, lastCodePoint);
    }

    // For a number with a unit directly after it.
    public CssToken ToDimension(CssText unit)
    {
        return new CssToken(CssTokenKind.Dimension, _value, IsInteger, Sign, CssUnits.Find(unit.Span), unit);
    }

    public CssToken ToPercentage()
    {
        return new CssToken(CssTokenKind.Percentage, _value, IsInteger, Sign, CssUnit.Percentage, default);
    }

    public bool Equals(CssToken other)
    {
        if (Kind != other.Kind)
        {
            return false;
        }

        return Kind switch
        {
            CssTokenKind.Delimiter => Delimiter == other.Delimiter,
            CssTokenKind.Hash => IsId == other.IsId && Text.Equals(other.Text),
            CssTokenKind.Identifier or CssTokenKind.Function or CssTokenKind.AtKeyword => Text.Equals(other.Text),
            CssTokenKind.String or CssTokenKind.Url => Text.Equals(other.Text),
            CssTokenKind.Dimension => HasSameNumber(other) && Text.Equals(other.Text),
            CssTokenKind.Number or CssTokenKind.Percentage => HasSameNumber(other),
            CssTokenKind.UnicodeRange => _value == other._value,
            CssTokenKind.BadUrl or
            CssTokenKind.IncludeMatch or
            CssTokenKind.DashMatch or
            CssTokenKind.PrefixMatch or
            CssTokenKind.SuffixMatch or
            CssTokenKind.SubstringMatch or
            CssTokenKind.Column or
            CssTokenKind.WhiteSpace or
            CssTokenKind.CommentOpen or
            CssTokenKind.CommentClose or
            CssTokenKind.Colon or
            CssTokenKind.Semicolon or
            CssTokenKind.Comma or
            CssTokenKind.LeftParenthesis or
            CssTokenKind.RightParenthesis or
            CssTokenKind.LeftBracket or
            CssTokenKind.RightBracket or
            CssTokenKind.LeftBrace or
            CssTokenKind.RightBrace or
            CssTokenKind.BadString or
            CssTokenKind.EndOfFile or
            CssTokenKind.Comment => true,
            _ => throw new InvalidOperationException("The kind of the token is not defined."),
        };
    }

    public override bool Equals(object? other)
    {
        return other is CssToken token && Equals(token);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, Text);
    }

    public override string ToString()
    {
        var output = new StringBuilder();
        AppendTo(output);
        return output.ToString();
    }

    // Appends the token in its shortest form. The result can differ from the source, for example in
    // escape sequences.
    public void AppendTo(StringBuilder output)
    {
        switch (Kind)
        {
            case CssTokenKind.Identifier:
                CssTextFormat.AppendIdentifier(output, Text.Span);
                break;
            case CssTokenKind.Function:
                CssTextFormat.AppendIdentifier(output, Text.Span);
                output.Append('(');
                break;
            case CssTokenKind.AtKeyword:
                output.Append('@');
                CssTextFormat.AppendIdentifier(output, Text.Span);
                break;
            case CssTokenKind.Hash:
                output.Append('#');
                CssTextFormat.AppendIdentifier(output, Text.Span, !IsId);
                break;
            case CssTokenKind.Url:
                output.Append("url(");
                CssTextFormat.AppendIdentifier(output, Text.Span);
                output.Append(')');
                break;
            case CssTokenKind.Delimiter:
                AppendDelimiter(output);
                break;
            case CssTokenKind.Number:
                AppendNumber(output);
                break;
            case CssTokenKind.Percentage:
                CssNumberFormat.AppendRounded(output, Number, CssNumberFormat.UsualDigitCount);
                output.Append('%');
                break;
            case CssTokenKind.Dimension:
                CssNumberFormat.AppendShortest(output, Number);
                CssTextFormat.AppendIdentifier(output, Text.Span);
                break;
            case CssTokenKind.UnicodeRange:
                output.Append(CultureInfo.InvariantCulture, $"U+{FirstCodePoint:X}-{LastCodePoint:X}");
                break;
            case CssTokenKind.String:
                CssTextFormat.AppendString(output, Text.Span);
                break;
            case CssTokenKind.BadUrl:
            case CssTokenKind.IncludeMatch:
            case CssTokenKind.DashMatch:
            case CssTokenKind.PrefixMatch:
            case CssTokenKind.SuffixMatch:
            case CssTokenKind.SubstringMatch:
            case CssTokenKind.Column:
            case CssTokenKind.WhiteSpace:
            case CssTokenKind.CommentOpen:
            case CssTokenKind.CommentClose:
            case CssTokenKind.Colon:
            case CssTokenKind.Semicolon:
            case CssTokenKind.Comma:
            case CssTokenKind.LeftParenthesis:
            case CssTokenKind.RightParenthesis:
            case CssTokenKind.LeftBracket:
            case CssTokenKind.RightBracket:
            case CssTokenKind.LeftBrace:
            case CssTokenKind.RightBrace:
            case CssTokenKind.BadString:
            case CssTokenKind.EndOfFile:
            case CssTokenKind.Comment:
                output.Append(GetFixedText(Kind));
                break;
            default:
                throw new InvalidOperationException("The kind of the token is not defined.");
        }
    }

    // Whether these two tokens would become others if they followed each other directly. A comment
    // between them helps.
    public bool NeedsSeparator(CssToken next)
    {
        if (Kind is CssTokenKind.Identifier)
        {
            return next.Kind is CssTokenKind.LeftParenthesis || IsJoinedToWord(next);
        }

        if (Kind is CssTokenKind.Number)
        {
            return next.IsDelimiter('%') || (!next.IsDelimiter('-') && IsJoinedToWord(next));
        }

        if (Kind is CssTokenKind.Delimiter)
        {
            return NeedsSeparatorAfterDelimiter(next);
        }

        return Kind is CssTokenKind.AtKeyword or CssTokenKind.Hash or CssTokenKind.Dimension && IsJoinedToWord(next);
    }

    public bool IsDelimiter(char character)
    {
        return Kind is CssTokenKind.Delimiter && Delimiter == character;
    }

    // The table is from the section "Serialization" of CSS Syntax.
    private bool NeedsSeparatorAfterDelimiter(CssToken next)
    {
        return Delimiter switch
        {
            '#' or '-' => IsJoinedToWord(next),
            '@' => IsJoinedToWord(next) && !IsNumeric(next.Kind),
            '.' or '+' => IsNumeric(next.Kind),
            '/' => next.IsDelimiter('*'),
            _ => false,
        };
    }

    private static bool IsJoinedToWord(CssToken next)
    {
        return next.Kind is CssTokenKind.Identifier or CssTokenKind.Function or CssTokenKind.Url or CssTokenKind.BadUrl or CssTokenKind.CommentClose
            || IsNumeric(next.Kind)
            || next.IsDelimiter('-');
    }

    private static bool IsNumeric(CssTokenKind kind)
    {
        return kind is CssTokenKind.Number or CssTokenKind.Percentage or CssTokenKind.Dimension;
    }

    private static string GetFixedText(CssTokenKind kind)
    {
        return kind switch
        {
            CssTokenKind.IncludeMatch => "~=",
            CssTokenKind.DashMatch => "|=",
            CssTokenKind.PrefixMatch => "^=",
            CssTokenKind.SuffixMatch => "$=",
            CssTokenKind.SubstringMatch => "*=",
            CssTokenKind.Column => "||",
            CssTokenKind.CommentOpen => "<!--",
            CssTokenKind.CommentClose => "-->",
            CssTokenKind.BadString => "'\n",
            CssTokenKind.BadUrl => "url(()",
            CssTokenKind.WhiteSpace => " ",
            CssTokenKind.Colon => ":",
            CssTokenKind.Semicolon => ";",
            CssTokenKind.Comma => ",",
            CssTokenKind.LeftParenthesis => "(",
            CssTokenKind.RightParenthesis => ")",
            CssTokenKind.LeftBracket => "[",
            CssTokenKind.RightBracket => "]",
            CssTokenKind.LeftBrace => "{",
            CssTokenKind.RightBrace => "}",
            CssTokenKind.EndOfFile => "",
            CssTokenKind.Comment => "/**/",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Tokens of this kind do not have a fixed text."),
        };
    }

    private bool HasSameNumber(CssToken other)
    {
        return Sign == other.Sign && IsInteger == other.IsInteger && Number == other.Number;
    }

    private void AppendDelimiter(StringBuilder output)
    {
        output.Append(Delimiter);
        if (Delimiter is '\\')
        {
            // Anything else after a backslash would become an escape sequence.
            output.Append('\n');
        }
    }

    private void AppendNumber(StringBuilder output)
    {
        if (IsInteger)
        {
            output.Append(CultureInfo.InvariantCulture, $"{(long)Number}");
            return;
        }

        // The result must not be an integer, because the number could be valid at a different place
        // then.
        var start = output.Length;
        CssNumberFormat.AppendShortest(output, Number);
        for (var i = start; i < output.Length; i++)
        {
            if (output[i] is '.' or 'e')
            {
                return;
            }
        }

        output.Append(".0");
    }
}
