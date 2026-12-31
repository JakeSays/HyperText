// Copyright 2016 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Text;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssTokenTests
{
    [Fact]
    public void TokensAreEqualIfTheirTextIsEqual()
    {
        var first = ReadFirst("foo");
        var escaped = ReadFirst("f\\6fo");
        Assert.Equal(first, escaped);
        Assert.Equal(first.GetHashCode(), escaped.GetHashCode());
        Assert.NotEqual(first, ReadFirst("bar"));
        Assert.NotEqual(first, ReadFirst("'foo'"));
        Assert.Equal(ReadFirst("1.0em"), ReadFirst("1.0\\65m"));
        Assert.NotEqual(ReadFirst("1em"), ReadFirst("1rem"));
        Assert.NotEqual(ReadFirst("2em"), ReadFirst("1em"));
        Assert.NotEqual(ReadFirst("1.0em"), ReadFirst("1em"));
        Assert.NotEqual(ReadFirst("+1"), ReadFirst("1"));
        Assert.NotEqual(ReadFirst("#a1"), ReadFirst("#1a"));
        Assert.NotEqual(ReadFirst("!"), ReadFirst("?"));
    }

    [Theory]
    [InlineData("1.500", "1.5")]
    [InlineData("2", "2")]
    [InlineData("2.0", "2.0")]
    [InlineData("-0", "0")]
    [InlineData("+3", "3")]
    [InlineData("1234567890.0", "1234567890.0")]
    [InlineData("1e30", "1e+30")]
    [InlineData("1e-7", "1e-7")]
    [InlineData("1000000000000000000000000", "9223372036854775807")]
    [InlineData("0.00001525878", "0.00001525878")]
    [InlineData("0.00001525878rad", "0.00001525878rad")]
    [InlineData("2.0px", "2px")]
    [InlineData("33.33333333%", "33.3333%")]
    [InlineData("1234567%", "1.23457e+6%")]
    [InlineData("0.0000001%", "1.00000e-7%")]
    [InlineData("50%", "50%")]
    [InlineData("a\\:b", "a\\:b")]
    [InlineData("\\31 a", "\\31 a")]
    [InlineData("-\\31 a", "-\\31 a")]
    [InlineData("\\-", "\\-")]
    [InlineData("rgb(", "rgb(")]
    [InlineData("@media", "@media")]
    [InlineData("#123", "#123")]
    [InlineData("#\\31 23", "#\\31 23")]
    [InlineData("'a\"b\\a c'", "\"a\\\"b\\a c\"")]
    [InlineData("url(a)", "url(a)")]
    [InlineData("\\", "\\\uFFFD")]
    [InlineData("\\\n", "\\\n")]
    [InlineData("!", "!")]
    [InlineData("||", "||")]
    [InlineData("  ", " ")]
    [InlineData("<!--", "<!--")]
    [InlineData("'\n", "'\n")]
    [InlineData("url(a b)", "url(()")]
    public void ATokenHasATextForm(string source, string expected)
    {
        // The end of the text after a backslash becomes a replacement character, which does not
        // need an escape sequence.
        var actualExpected = source is "\\"
            ? "\uFFFD"
            : expected;
        Assert.Equal(actualExpected, ReadFirst(source).ToString());
    }

    [Fact]
    public void ARangeHasATextForm()
    {
        var tokenizer = new CssTokenizer("u+2?")
        {
            AllowsUnicodeRanges = true,
        };
        Assert.Equal("U+20-2F", tokenizer.ReadToken().ToString());
    }

    // The table of the section "Serialization" of CSS Syntax. A token needs a separator if the text
    // of both together would have another meaning.
    [Theory]
    [InlineData("a", "b url(c) url(d'e) -g 1 2% 3px --> ( f(", ") ; # @ * 'x'")]
    [InlineData("@a", "b url(c) url(d'e) -g 1 2% 3px --> f(", "( ; # @ *")]
    [InlineData("#a", "b url(c) url(d'e) -g 1 2% 3px --> f(", "( ; # @ *")]
    [InlineData("1px", "b url(c) url(d'e) -g 1 2% 3px --> f(", "( ; # @ * %")]
    [InlineData("1", "b url(c) url(d'e) 1 2% 3px f( %", "( ; # @ *")]
    [InlineData("#", "b url(c) url(d'e) -g 1 2% 3px --> f(", "( ; # @ *")]
    [InlineData("-", "b url(c) url(d'e) -g 1 2% 3px --> f(", "( ; # @ *")]
    [InlineData("@", "b url(c) url(d'e) -g --> f(", "( ; # @ * 1 2% 3px")]
    [InlineData(".", "1 2% 3px", "b url(c) f( --> ( ; # @ *")]
    [InlineData("+", "1 2% 3px", "b url(c) f( --> ( ; # @ *")]
    [InlineData("/", "*", "b 1 ( ; / #")]
    [InlineData("'a'", "", "b 1 ( ; ' * -->")]
    [InlineData("5%", "", "b 1 ( ; * -->")]
    public void SomeTokensNeedASeparator(string source, string separated, string joined)
    {
        var token = ReadFirst(source);
        foreach (var next in separated.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Assert.True(token.NeedsSeparator(ReadFirst(next)), next);
        }

        foreach (var next in joined.Split(' '))
        {
            Assert.False(token.NeedsSeparator(ReadFirst(next)), next);
        }
    }

    [Theory]
    [InlineData("px", CssUnit.Pixel)]
    [InlineData("PX", CssUnit.Pixel)]
    [InlineData("Q", CssUnit.QuarterMillimeter)]
    [InlineData("dvmax", CssUnit.DynamicViewportMaximum)]
    [InlineData("__QEM", CssUnit.QuirkyEm)]
    [InlineData("x", CssUnit.PixelRatio)]
    [InlineData("fr", CssUnit.Fraction)]
    [InlineData("pxx", CssUnit.Unknown)]
    [InlineData("pixels", CssUnit.Unknown)]
    [InlineData("\u212A", CssUnit.Unknown)]
    [InlineData("@@", CssUnit.Unknown)]
    internal void AUnitIgnoresTheCase(string name, CssUnit expected)
    {
        // Characters that are not a part of a name end the number.
        var token = ReadFirst($"1{name}");
        var unit = token.Kind is CssTokenKind.Dimension
            ? token.Unit
            : CssUnit.Unknown;
        Assert.Equal(expected, unit);
    }

    [Fact]
    public void EveryUnitHasAName()
    {
        string[] names =
        [
            "em", "ex", "cap", "ch", "ic", "lh", "rem", "rex", "rcap", "rch", "ric", "rlh", "__qem", "px", "cm", "mm", "q", "in", "pt", "pc",
            "vw", "vh", "vi", "vb", "vmin", "vmax", "svw", "svh", "svi", "svb", "svmin", "svmax", "lvw", "lvh", "lvi", "lvb", "lvmin", "lvmax",
            "dvw", "dvh", "dvi", "dvb", "dvmin", "dvmax", "cqw", "cqh", "cqi", "cqb", "cqmin", "cqmax", "deg", "rad", "grad", "turn",
            "ms", "s", "hz", "khz", "dppx", "x", "dpi", "dpcm", "fr",
        ];
        var units = Array.ConvertAll(names, name => CssUnits.Find(name));
        var expected = Array.FindAll(Enum.GetValues<CssUnit>(), unit => unit is >= CssUnit.Em and not CssUnit.UserUnit);
        Assert.Equal(expected, units);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("a", "a")]
    [InlineData("1a", "\\31 a")]
    [InlineData("-1a", "-\\31 a")]
    [InlineData("--1a", "--1a")]
    [InlineData("-", "\\-")]
    [InlineData("a b", "a\\ b")]
    [InlineData("a\0b", "a\uFFFDb")]
    [InlineData("a\u0001\u007Fb", "a\\1 \\7f b")]
    [InlineData("\u0080\u00E9\U0001F600", "\u0080\u00E9\U0001F600")]
    [InlineData("a.b#c_d-e", "a\\.b\\#c_d-e")]
    public void AnIdentifierIsEscaped(string text, string expected)
    {
        var output = new StringBuilder();
        CssTextFormat.AppendIdentifier(output, text);
        Assert.Equal(expected, output.ToString());
    }

    [Theory]
    [InlineData("", "\"\"")]
    [InlineData("a'b", "\"a'b\"")]
    [InlineData("a\"b\\c", "\"a\\\"b\\\\c\"")]
    [InlineData("a\n\0\u001F", "\"a\\a \uFFFD\\1f \"")]
    public void AStringIsEscaped(string text, string expected)
    {
        var output = new StringBuilder();
        CssTextFormat.AppendString(output, text);
        Assert.Equal(expected, output.ToString());
    }

    private static CssToken ReadFirst(string source)
    {
        return new CssTokenizer(source).ReadToken();
    }
}
