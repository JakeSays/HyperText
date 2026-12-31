using System.Linq;
using HyperText.Css.Rules;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssUnfinishedTextTests
{
    [Theory]
    [InlineData("a", "a")]
    [InlineData("a(b) [c] {d}", "a(b) [c] {d}")]
    [InlineData("a(b [c {d", "a(b [c {d}])")]
    [InlineData("(a) (b", "(a) (b)")]
    [InlineData("(\")\"", "(\")\")")]
    [InlineData("'", "''")]
    [InlineData("'a", "'a'")]
    [InlineData("(\"a", "(\"a\")")]
    [InlineData("\"a\\\"", "\"a\\\"\"")]
    [InlineData("\"a\\\\\"", "\"a\\\\\"")]
    // A backslash at the end of the input does not belong to a string, but a name has an unknown
    // character there.
    [InlineData("'a\\", "'a'")]
    [InlineData("a\\", "a\uFFFD")]
    [InlineData("a\\\\", "a\\\\")]
    [InlineData("url(a", "url(a)")]
    [InlineData("url(a\\)", "url(a\\))")]
    [InlineData("url(a\\", "url(a\uFFFD)")]
    [InlineData("url(a)", "url(a)")]
    [InlineData("{url(a b", "{url(a b)}")]
    [InlineData("{url(a b\\)", "{url(a b\\))}")]
    [InlineData("{url(a b)", "{url(a b)}")]
    [InlineData("(a /* b", "(a /* b*/)")]
    [InlineData("(a /*/", "(a /*/*/)")]
    [InlineData("(a /* b */", "(a /* b */)")]
    public void EndIsComplete(string text, string expected)
    {
        Assert.Equal(expected, CssUnfinishedText.Complete(text, true));
    }

    // In the middle of the input, only a line break can follow a backslash that does not start an
    // escape sequence.
    [Theory]
    [InlineData("a", "a")]
    [InlineData("a\\", "a\\\n")]
    [InlineData("a\\\\", "a\\\\")]
    public void LineBreakStaysAfterBackslash(string text, string expected)
    {
        Assert.Equal(expected, CssUnfinishedText.Complete(text, false));
    }

    // A declaration after the last one must not become a part of its value.
    [Theory]
    [InlineData("--a: (b; c", "--a: (b; c);")]
    [InlineData("color: red; --a: 'b; c", "color: red;--a: 'b; c';")]
    [InlineData("width: var(--a", "width: var(--a);")]
    [InlineData("--a: b\\\n; color: red", "--a: b\\\n;color: red;")]
    [InlineData("--a: b !important", "--a: b !important;")]
    public void LastValueIsComplete(string style, string expected)
    {
        var first = Write(style);
        Assert.Equal(expected, first);
        Assert.Equal($"{expected}top: 1px;", Write($"{first}top: 1px"));
    }

    [Theory]
    [InlineData("@import 'a' supports(display: grid", "@import a|null|display: grid|;")]
    [InlineData("@import 'a' (b: c", "@import a|null|null|(b: c);")]
    public void LastConditionIsComplete(string sheet, string expected)
    {
        Assert.Equal(expected, StyleSheetText.Create(sheet));
    }

    private static string Write(string style)
    {
        var declarations = new CssRuleParser(style, CssParserContext.Default).ReadInlineStyle();
        return string.Concat(declarations.Select(declaration => declaration.ToString()));
    }
}
