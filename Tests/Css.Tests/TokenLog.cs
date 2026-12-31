using System;
using System.Collections.Generic;
using System.Globalization;
using HyperText.Css.Syntax;

namespace HyperText.Css.Tests;

// Describes tokens as text, for example "ident(margin) : integer(0)px", so that a test can compare
// a whole list at once.
internal static class TokenLog
{
    public static string Read(string source, bool allowsUnicodeRanges = false)
    {
        var tokenizer = new CssTokenizer(source)
        {
            AllowsUnicodeRanges = allowsUnicodeRanges,
        };
        return Describe(ReadAll(tokenizer));
    }

    public static List<CssToken> ReadAll(CssTokenizer tokenizer)
    {
        var tokens = new List<CssToken>();
        for (var token = tokenizer.ReadToken(); token.Kind is not CssTokenKind.EndOfFile; token = tokenizer.ReadToken())
        {
            tokens.Add(token);
        }

        return tokens;
    }

    public static string Describe(List<CssToken> tokens)
    {
        return string.Join(' ', tokens.ConvertAll(Describe));
    }

    private static string Describe(CssToken token)
    {
        return token.Kind switch
        {
            CssTokenKind.Identifier => $"ident({token.Text})",
            CssTokenKind.Function => $"function({token.Text})",
            CssTokenKind.AtKeyword => $"at({token.Text})",
            CssTokenKind.Hash => token.IsId
                ? $"id({token.Text})"
                : $"hash({token.Text})",
            CssTokenKind.Url => $"url({token.Text})",
            CssTokenKind.BadUrl => "bad-url",
            CssTokenKind.String => $"string({token.Text})",
            CssTokenKind.BadString => "bad-string",
            CssTokenKind.Delimiter => $"delim({token.Delimiter})",
            CssTokenKind.Number => DescribeNumber(token),
            CssTokenKind.Percentage => $"{DescribeNumber(token)}%",
            CssTokenKind.Dimension => $"{DescribeNumber(token)}{token.Text}",
            CssTokenKind.UnicodeRange => $"range({token.FirstCodePoint:x}-{token.LastCodePoint:x})",
            CssTokenKind.WhiteSpace => "space",
            _ => token.ToString(),
        };
    }

    private static string DescribeNumber(CssToken token)
    {
        var kind = token.IsInteger
            ? "integer"
            : "number";
        var sign = token.Sign switch
        {
            CssSign.None => "",
            CssSign.Plus => "+",
            CssSign.Minus => "-",
            _ => throw new ArgumentOutOfRangeException(nameof(token), token.Sign, "The sign is not defined."),
        };
        var digits = double.Abs(token.Number).ToString(CultureInfo.InvariantCulture);
        return $"{kind}({sign}{digits})";
    }
}
