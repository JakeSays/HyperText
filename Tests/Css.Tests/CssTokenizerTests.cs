// Copyright 2014 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System;
using System.Linq;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssTokenizerTests
{
    private const char Replacement = '\uFFFD';
    private const char HighSurrogate = '\uD800';
    private const char LastHighSurrogate = '\uDBFF';
    private const char LowSurrogate = '\uDC00';
    private const char LastLowSurrogate = '\uDFFF';
    private const int LargeCount = 1_000_000;
    private const int AttemptCount = 3;

    [Theory]
    [InlineData("(", "(")]
    [InlineData(")", ")")]
    [InlineData("[", "[")]
    [InlineData("]", "]")]
    [InlineData(",", ",")]
    [InlineData(":", ":")]
    [InlineData(";", ";")]
    [InlineData(")[", ") [")]
    [InlineData("[)", "[ )")]
    [InlineData("{}", "{ }")]
    [InlineData(",,", ", ,")]
    [InlineData("~=", "~=")]
    [InlineData("|=", "|=")]
    [InlineData("^=", "^=")]
    [InlineData("$=", "$=")]
    [InlineData("*=", "*=")]
    [InlineData("||", "||")]
    [InlineData("|||", "|| delim(|)")]
    [InlineData("<!--", "<!--")]
    [InlineData("<!---", "<!-- delim(-)")]
    [InlineData("-->", "-->")]
    [InlineData("^", "delim(^)")]
    [InlineData("*", "delim(*)")]
    [InlineData("%", "delim(%)")]
    [InlineData("~", "delim(~)")]
    [InlineData("|", "delim(|)")]
    [InlineData("&", "delim(&)")]
    [InlineData("\u007F", "delim(\u007F)")]
    [InlineData("\u0001", "delim(\u0001)")]
    [InlineData("~-", "delim(~) delim(-)")]
    [InlineData("^|", "delim(^) delim(|)")]
    [InlineData("$~", "delim($) delim(~)")]
    [InlineData("*^", "delim(*) delim(^)")]
    public void SymbolsAreTokens(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("   ", "space")]
    [InlineData("\n\rS", "space ident(S)")]
    [InlineData("   *", "space delim(*)")]
    [InlineData("\r\n\f\t2", "space integer(2)")]
    [InlineData("/*comment*/a", "ident(a)")]
    [InlineData("/**\\2f**//", "delim(/)")]
    [InlineData("/**y*a*y**/ ", "space")]
    [InlineData(",/* \n :) \n */)", ", )")]
    [InlineData(":/*/*/", ":")]
    [InlineData("/**/*", "delim(*)")]
    [InlineData(";/******", ";")]
    [InlineData("/*", "")]
    [InlineData("/", "delim(/)")]
    [InlineData("a /**/ b", "ident(a) space space ident(b)")]
    public void WhiteSpaceAndCommentsAreSkipped(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("hel\\6Co", "ident(hello)")]
    [InlineData("\\26 B", "ident(&B)")]
    [InlineData("'hel\\6c o'", "string(hello)")]
    [InlineData("'spac\\65\r\ns'", "string(spaces)")]
    [InlineData("spac\\65\r\ns", "ident(spaces)")]
    [InlineData("spac\\65\n\rs", "ident(space) space ident(s)")]
    [InlineData("sp\\61\tc\\65\fs", "ident(spaces)")]
    [InlineData("hel\\6c  o", "ident(hell) space ident(o)")]
    [InlineData("test\\\n", "ident(test) delim(\\) space")]
    [InlineData("test\\D799", "ident(test\uD799)")]
    [InlineData("\\E000", "ident(\uE000)")]
    [InlineData("te\\s\\t", "ident(test)")]
    [InlineData("spaces\\ in\\\tident", "ident(spaces in\tident)")]
    [InlineData("\\.\\,\\:\\!", "ident(.,:!)")]
    [InlineData("\\\r", "delim(\\) space")]
    [InlineData("\\\f", "delim(\\) space")]
    [InlineData("\\\r\n", "delim(\\) space")]
    [InlineData("null\\\0", "ident(null\uFFFD)")]
    [InlineData("null\\\0\0", "ident(null\uFFFD\uFFFD)")]
    [InlineData("null\\0", "ident(null\uFFFD)")]
    [InlineData("null\\0000", "ident(null\uFFFD)")]
    [InlineData("large\\110000", "ident(large\uFFFD)")]
    [InlineData("large\\23456a", "ident(large\uFFFD)")]
    [InlineData("surrogate\\D800", "ident(surrogate\uFFFD)")]
    [InlineData("surrogate\\0DABC", "ident(surrogate\uFFFD)")]
    [InlineData("\\00DFFFsurrogate", "ident(\uFFFDsurrogate)")]
    [InlineData("\\10fFfF", "ident(\U0010FFFF)")]
    [InlineData("\\10fFfF0", "ident(\U0010FFFF0)")]
    [InlineData("\\10000000", "ident(\U0010000000)")]
    [InlineData("eof\\", "ident(eof\uFFFD)")]
    [InlineData("abcdefghijklmnop\\:x", "ident(abcdefghijklmnop:x)")]
    [InlineData("\\:abcdefghijklmnopqrstuvwxyz", "ident(:abcdefghijklmnopqrstuvwxyz)")]
    [InlineData("caf\u00E9\\:x", "ident(caf\u00E9:x)")]
    [InlineData("na\\:\u00EFve", "ident(na:\u00EFve)")]
    [InlineData("a\\:\u2026b", "ident(a:\u2026b)")]
    [InlineData("a\\:\U0001F600b", "ident(a:\U0001F600b)")]
    [InlineData("a\\\U0001F600b", "ident(a\U0001F600b)")]
    [InlineData("\u2026\\:a", "ident(\u2026:a)")]
    [InlineData("a\\e9 b", "ident(a\u00E9b)")]
    [InlineData("a\\2026 b", "ident(a\u2026b)")]
    [InlineData("a\\:\\", "ident(a:\uFFFD)")]
    [InlineData("a\\:\\\n", "ident(a:) delim(\\) space")]
    [InlineData("a\\:\0b", "ident(a:\uFFFDb)")]
    [InlineData("a\\:b\\\0", "ident(a:b\uFFFD)")]
    public void EscapeSequencesAreReplaced(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Fact]
    public void ALongNameCanContainManyEscapeSequences()
    {
        const int Count = 2_000;
        var source = string.Concat(Enumerable.Repeat("abcdefghijklmnop\\.", Count));
        var expected = string.Concat(Enumerable.Repeat("abcdefghijklmnop.", Count));
        Assert.Equal($"ident({expected})", TokenLog.Read(source));
    }

    [Theory]
    [InlineData("simple-ident", "ident(simple-ident)")]
    [InlineData("testing123", "ident(testing123)")]
    [InlineData("hello!", "ident(hello) delim(!)")]
    [InlineData("world\u0005", "ident(world) delim(\u0005)")]
    [InlineData("_under score", "ident(_under) space ident(score)")]
    [InlineData("-_underscore", "ident(-_underscore)")]
    [InlineData("-text", "ident(-text)")]
    [InlineData("-\\6d", "ident(-m)")]
    [InlineData("--abc", "ident(--abc)")]
    [InlineData("--", "ident(--)")]
    [InlineData("--11", "ident(--11)")]
    [InlineData("---", "ident(---)")]
    [InlineData("\u2003", "ident(\u2003)")]
    [InlineData("\u00A0", "ident(\u00A0)")]
    [InlineData("\u1234", "ident(\u1234)")]
    [InlineData("\U00012345", "ident(\U00012345)")]
    [InlineData("\0", "ident(\uFFFD)")]
    [InlineData("-\0", "ident(-\uFFFD)")]
    [InlineData("ab\0c", "ident(ab\uFFFDc)")]
    [InlineData("foo\U0001F600", "ident(foo\U0001F600)")]
    [InlineData("\U0001F600foo", "ident(\U0001F600foo)")]
    [InlineData("\U0010FFFF", "ident(\U0010FFFF)")]
    [InlineData("abcdefghijklmnopqr\U0001F600suffix", "ident(abcdefghijklmnopqr\U0001F600suffix)")]
    [InlineData("scale(2)", "function(scale) integer(2) )")]
    [InlineData("foo-bar\\ baz(", "function(foo-bar baz)")]
    [InlineData("fun\\(ction(", "function(fun(ction)")]
    [InlineData("-foo(", "function(-foo)")]
    [InlineData("foo(  'bar.gif'", "function(foo) space string(bar.gif)")]
    [InlineData("@at-keyword", "at(at-keyword)")]
    [InlineData("@testing123", "at(testing123)")]
    [InlineData("@hello!", "at(hello) delim(!)")]
    [InlineData("@-text", "at(-text)")]
    [InlineData("@--abc", "at(--abc)")]
    [InlineData("@--", "at(--)")]
    [InlineData("@--11", "at(--11)")]
    [InlineData("@---", "at(---)")]
    [InlineData("@\\ ", "at( )")]
    [InlineData("@-\\ ", "at(- )")]
    [InlineData("@-\0", "at(-\uFFFD)")]
    [InlineData("@\0", "at(\uFFFD)")]
    [InlineData("@@", "delim(@) delim(@)")]
    [InlineData("@2", "delim(@) integer(2)")]
    [InlineData("@-1", "delim(@) integer(-1)")]
    public void NamesAreTokens(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    // An attribute cannot contain half of a surrogate pair, so these cases are not in the list
    // above.
    [Fact]
    public void ALoneSurrogateIsReplacedInANameButNotAlwaysInAString()
    {
        Assert.Equal($"ident({Replacement})", TokenLog.Read($"{HighSurrogate}"));
        Assert.Equal($"ident(foo{Replacement})", TokenLog.Read($"foo{HighSurrogate}"));
        Assert.Equal($"ident({Replacement}foo)", TokenLog.Read($"{HighSurrogate}foo"));
        Assert.Equal($"ident(f{Replacement}oo)", TokenLog.Read($"f{HighSurrogate}oo"));
        Assert.Equal($"ident({Replacement})", TokenLog.Read($"{LastHighSurrogate}"));
        Assert.Equal($"ident({Replacement})", TokenLog.Read($"{LowSurrogate}"));
        Assert.Equal($"ident({Replacement})", TokenLog.Read($"{LastLowSurrogate}"));
        Assert.Equal($"ident(abcdefghijklmnopqr{Replacement}suffix)", TokenLog.Read($"abcdefghijklmnopqr{HighSurrogate}suffix"));
        Assert.Equal($"ident({Replacement}\U0001F600)", TokenLog.Read($"{HighSurrogate}\U0001F600"));
        Assert.Equal($"ident(\U0001F600{Replacement})", TokenLog.Read($"\U0001F600{LowSurrogate}"));
        Assert.Equal($"ident({Replacement})", TokenLog.Read($"\\{HighSurrogate}"));

        // Chromium only replaces it if the string contains an escape sequence too.
        Assert.Equal($"string({HighSurrogate}a)", TokenLog.Read($"'{HighSurrogate}a'"));
        Assert.Equal($"string({Replacement}a)", TokenLog.Read($"'{HighSurrogate}\\61'"));
    }

    [Theory]
    [InlineData("url(foo.gif)", "url(foo.gif)")]
    [InlineData("urL(https://example.com/cats.png)", "url(https://example.com/cats.png)")]
    [InlineData("uRl(what-a.crazy^URL~this\\ is!)", "url(what-a.crazy^URL~this is!)")]
    [InlineData("uRL(123#test)", "url(123#test)")]
    [InlineData("Url(escapes\\ \\\"\\'\\)\\()", "url(escapes \"')()")]
    [InlineData("UrL(   whitespace   )", "url(whitespace)")]
    [InlineData("URl( whitespace-eof ", "url(whitespace-eof)")]
    [InlineData("URL(eof", "url(eof)")]
    [InlineData("url(not/*a*/comment)", "url(not/*a*/comment)")]
    [InlineData("urL()", "url()")]
    [InlineData("u\\72l(a)", "url(a)")]
    [InlineData("url(a\0b)", "url(a\uFFFDb)")]
    [InlineData("uRl(white space),", "bad-url ,")]
    [InlineData("Url(b(ad),", "bad-url ,")]
    [InlineData("uRl(ba'd):", "bad-url :")]
    [InlineData("urL(b\"ad):", "bad-url :")]
    [InlineData("Url(b\\\rad):", "bad-url :")]
    [InlineData("url(b\\\nad):", "bad-url :")]
    [InlineData("url(b\u0001ad):", "bad-url :")]
    [InlineData("url(/*'bad')*/", "bad-url delim(*) delim(/)")]
    [InlineData("url(ba'd\\\\))", "bad-url )")]
    [InlineData("url(ba'd\\))", "bad-url")]
    [InlineData("url(\"foo.gif\"", "function(url) string(foo.gif)")]
    [InlineData("url(  'bar.gif'", "function(url) string(bar.gif)")]
    [InlineData("src(a)", "function(src) ident(a) )")]
    public void AnUnquotedUriIsOneToken(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("'text'", "string(text)")]
    [InlineData("\"text\"", "string(text)")]
    [InlineData("'testing, 123!'", "string(testing, 123!)")]
    [InlineData("'es\\'ca\\\"pe'", "string(es'ca\"pe)")]
    [InlineData("'\"quotes\"'", "string(\"quotes\")")]
    [InlineData("\"'quotes'\"", "string('quotes')")]
    [InlineData("\"mismatch'", "string(mismatch')")]
    [InlineData("'text\u0005\t\u000B'", "string(text\u0005\t\u000B)")]
    [InlineData("\"end on eof", "string(end on eof)")]
    [InlineData("'end on eof\\", "string(end on eof)")]
    [InlineData("'esca\\\nped'", "string(escaped)")]
    [InlineData("\"esc\\\faped\"", "string(escaped)")]
    [InlineData("'new\\\rline'", "string(newline)")]
    [InlineData("\"new\\\r\nline\"", "string(newline)")]
    [InlineData("'bad\nstring", "bad-string space ident(string)")]
    [InlineData("'bad\rstring", "bad-string space ident(string)")]
    [InlineData("'bad\r\nstring", "bad-string space ident(string)")]
    [InlineData("'bad\fstring", "bad-string space ident(string)")]
    [InlineData("'b\\61 d\nstring", "bad-string space ident(string)")]
    [InlineData("'\0'", "string(\uFFFD)")]
    [InlineData("'hel\0lo'", "string(hel\uFFFDlo)")]
    [InlineData("'h\\65l\0lo'", "string(hel\uFFFDlo)")]
    public void QuotedTextIsOneToken(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("#id-selector", "id(id-selector)")]
    [InlineData("#FF7700", "id(FF7700)")]
    [InlineData("#3377FF", "hash(3377FF)")]
    [InlineData("#-3", "hash(-3)")]
    [InlineData("#--3", "id(--3)")]
    [InlineData("#\\ ", "id( )")]
    [InlineData("#\0", "id(\uFFFD)")]
    [InlineData("#-\0", "id(-\uFFFD)")]
    [InlineData("# ", "delim(#) space")]
    [InlineData("#\\\n", "delim(#) delim(\\) space")]
    [InlineData("#\\\r\n", "delim(#) delim(\\) space")]
    [InlineData("#!", "delim(#) delim(!)")]
    [InlineData("#", "delim(#)")]
    public void ANumberSignStartsAnIdOrAColor(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("10", "integer(10)")]
    [InlineData("12.0", "number(12)")]
    [InlineData("+45.6", "number(+45.6)")]
    [InlineData("-7", "integer(-7)")]
    [InlineData("-0", "integer(-0)")]
    [InlineData("010", "integer(10)")]
    [InlineData("10e0", "number(10)")]
    [InlineData("12e3", "number(12000)")]
    [InlineData("3e+1", "number(30)")]
    [InlineData("12E-1", "number(1.2)")]
    [InlineData(".7", "number(0.7)")]
    [InlineData("-.3", "number(-0.3)")]
    [InlineData("+637.54e-2", "number(+6.3754)")]
    [InlineData("-12.34E+2", "number(-1234)")]
    [InlineData("+ 5", "delim(+) space integer(5)")]
    [InlineData("-+12", "delim(-) integer(+12)")]
    [InlineData("+-21", "delim(+) integer(-21)")]
    [InlineData("++22", "delim(+) integer(+22)")]
    [InlineData("13.", "integer(13) delim(.)")]
    [InlineData("1.e2", "integer(1) delim(.) ident(e2)")]
    [InlineData("2e3.5", "number(2000) number(0.5)")]
    [InlineData("2e3.", "number(2000) delim(.)")]
    [InlineData("1000000000000000000000000", "integer(1E+24)")]
    [InlineData("1e999", "number(3.4028234663852886E+38)")]
    [InlineData("-1e999", "number(-3.4028234663852886E+38)")]
    [InlineData("10px", "integer(10)px")]
    [InlineData("12.0em", "number(12)em")]
    [InlineData("-12.0em", "number(-12)em")]
    [InlineData("+45.6__qem", "number(+45.6)__qem")]
    [InlineData("5e", "integer(5)e")]
    [InlineData("5px-2px", "integer(5)px-2px")]
    [InlineData("5e-", "integer(5)e-")]
    [InlineData("5\\ ", "integer(5) ")]
    [InlineData("40\\70\\78", "integer(40)px")]
    [InlineData("4e3e2", "number(4000)e2")]
    [InlineData("0x10px", "integer(0)x10px")]
    [InlineData("4unit ", "integer(4)unit space")]
    [InlineData("1-\0", "integer(1)-\uFFFD")]
    [InlineData("5e+", "integer(5)e delim(+)")]
    [InlineData("2e.5", "integer(2)e number(0.5)")]
    [InlineData("2e+.5", "integer(2)e number(+0.5)")]
    [InlineData("10%", "integer(10)%")]
    [InlineData("+12.0%", "number(+12)%")]
    [InlineData("-48.99%", "number(-48.99)%")]
    [InlineData("6e-1%", "number(0.6)%")]
    [InlineData("5%%", "integer(5)% delim(%)")]
    public void NumbersCanHaveAUnit(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Theory]
    [InlineData("u+012345-123456", "range(12345-123456)")]
    [InlineData("U+1234-2345", "range(1234-2345)")]
    [InlineData("u+222-111", "range(222-111)")]
    [InlineData("U+CafE-d00D", "range(cafe-d00d)")]
    [InlineData("U+2??", "range(200-2ff)")]
    [InlineData("U+ab12??", "range(ab1200-ab12ff)")]
    [InlineData("u+??????", "range(0-ffffff)")]
    [InlineData("u+??", "range(0-ff)")]
    [InlineData("u+222+111", "range(222-222) integer(+111)")]
    [InlineData("u+12345678", "range(123456-123456) integer(78)")]
    [InlineData("u+123-12345678", "range(123-123456) integer(78)")]
    [InlineData("u+cake", "range(ca-ca) ident(ke)")]
    [InlineData("u+1234-gggg", "range(1234-1234) ident(-gggg)")]
    [InlineData("U+ab12???", "range(ab1200-ab12ff) delim(?)")]
    [InlineData("u+a1?-123", "range(a10-a1f) integer(-123)")]
    [InlineData("u+1??4", "range(100-1ff) integer(4)")]
    [InlineData("u+a", "range(a-a)")]
    public void ARangeOfCharactersIsOnlyATokenOnRequest(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source, true));
        Assert.DoesNotContain("range", TokenLog.Read(source));
    }

    [Theory]
    [InlineData("u+z", "ident(u) delim(+) ident(z)")]
    [InlineData("u+", "ident(u) delim(+)")]
    [InlineData("u+-543", "ident(u) delim(+) integer(-543)")]
    [InlineData("u+012345", "ident(u) integer(+12345)")]
    [InlineData("u+a", "ident(u) delim(+) ident(a)")]
    public void TextLikeARangeConsistsOfSeveralTokens(string source, string expected)
    {
        Assert.Equal(expected, TokenLog.Read(source));
    }

    [Fact]
    public void ABracketWithoutACounterpartIsNotABlock()
    {
        var tokenizer = new CssTokenizer("a(b]{c})}");
        var kinds = TokenLog.ReadAll(tokenizer).ConvertAll(token => token.BlockKind);
        CssBlockKind[] expected =
        [
            CssBlockKind.Start,
            CssBlockKind.None,
            CssBlockKind.None,
            CssBlockKind.Start,
            CssBlockKind.None,
            CssBlockKind.End,
            CssBlockKind.End,
            CssBlockKind.None,
        ];
        Assert.Equal(expected, kinds);
    }

    // Each of these is slow if any part of the tokenizer reads the same input again and again.
    [Theory]
    [InlineData("", "(")]
    [InlineData("", ")")]
    [InlineData("", "\\")]
    [InlineData("", "url(")]
    [InlineData("", "url(a ")]
    [InlineData("", "'\n")]
    [InlineData("'", "\\\n")]
    [InlineData("'", "a")]
    [InlineData("url(", "\\)")]
    [InlineData("", "/*")]
    [InlineData("", "/* */")]
    [InlineData("", "<!-")]
    [InlineData("", "1e")]
    [InlineData("1", "1")]
    [InlineData(".", "1")]
    [InlineData("#", "\\a ")]
    [InlineData("", "u+")]
    [InlineData("", "@-")]
    public void LargeInputsTakeLinearTime(string start, string repeated)
    {
        var source = start + string.Concat(Enumerable.Repeat(repeated, LargeCount));
        var isFastEnough = false;

        // Other tests can keep the processors busy. Repeated reads are too slow in every attempt.
        for (var attempt = 0; attempt < AttemptCount && !isFastEnough; attempt++)
        {
            var startTime = TimeProvider.System.GetTimestamp();
            Assert.NotEmpty(TokenLog.ReadAll(new CssTokenizer($"{source} x")));
            isFastEnough = TimeProvider.System.GetElapsedTime(startTime) < TimeSpan.FromSeconds(5);
        }

        Assert.True(isFastEnough);
    }
}
