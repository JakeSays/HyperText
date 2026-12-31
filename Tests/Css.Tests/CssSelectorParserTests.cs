// Copyright 2015 The Chromium Authors
// Use of this source code is governed by a BSD-style license that can be
// found in the LICENSE file.
// Modifications Copyright (c) Jake Helfert.

using System.Linq;
using HyperText.Css.Selectors;
using HyperText.Css.Syntax;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssSelectorParserTests
{
    // Some of these are from the Web Platform Tests, css/selectors/parsing.
    [Theory]
    [InlineData("*")]
    [InlineData("div")]
    [InlineData("h1 em")]
    [InlineData("div * p")]
    [InlineData("div p *[href]", "div p [href]")]
    [InlineData("body > p")]
    [InlineData("div ol>li p", "div ol > li p")]
    [InlineData("math + p")]
    [InlineData("h1 ~ pre")]
    [InlineData("a/**/b", null)]
    [InlineData("a /**/ b", "a b")]
    [InlineData("  a  ,b", "a, b")]
    [InlineData("DIV.A", "div.A")]
    [InlineData("h1#chapter1")]
    [InlineData("*#z98y", "#z98y")]
    [InlineData("*.pastoral", ".pastoral")]
    [InlineData("p.pastoral.marine")]
    [InlineData(".\\31 a", ".\\31 a")]
    [InlineData("*:hover", ":hover")]
    [InlineData("*:host")]
    [InlineData("*:host-context(.x)")]
    [InlineData("*|*:has(*)", ":has(*)")]
    [InlineData("|*")]
    [InlineData("|div")]
    [InlineData("*|div", "div")]
    [InlineData(".a.b .c, #d")]
    [InlineData("#1a", null)]
    [InlineData(".1a", null)]
    [InlineData("a >", null)]
    [InlineData("> a", null)]
    [InlineData("a > > b", null)]
    [InlineData("a,", null)]
    [InlineData(",a", null)]
    [InlineData("a,,b", null)]
    [InlineData("", null)]
    [InlineData("a b!", null)]
    [InlineData("a%", null)]
    [InlineData("div | .c", null)]
    [InlineData("| div", null)]
    [InlineData("ns|div", null)]
    [InlineData("div ns|div ", null)]
    public void SelectorsHaveATextForm(string source, string? expected = "")
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData("[att]")]
    [InlineData("[ATT=val]", "[att=\"val\"]")]
    [InlineData("[ att = 'val' ]", "[att=\"val\"]")]
    [InlineData("[att~=val]", "[att~=\"val\"]")]
    [InlineData("[att|=val]", "[att|=\"val\"]")]
    [InlineData("[att^=\"val\"]")]
    [InlineData("[att$=\"val\"]")]
    [InlineData("[att*=\"val\"]")]
    [InlineData("[att=\"val\" i]")]
    [InlineData("[att='val'I]", "[att=\"val\" i]")]
    [InlineData("[*|att]")]
    [InlineData("[|att]", "[att]")]
    [InlineData("[att=val x]", null)]
    [InlineData("[att=val s]", null)]
    [InlineData("[att=val i i]", null)]
    [InlineData("[att=1]", null)]
    [InlineData("[att=]", null)]
    [InlineData("[=val]", null)]
    [InlineData("[att val]", null)]
    [InlineData("[*]", null)]
    [InlineData("[*|*]", null)]
    [InlineData("[ns|att]", null)]
    [InlineData("[att", "[att]")]
    public void AttributesHaveATextForm(string source, string? expected = "")
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData(":HOVER", ":hover")]
    [InlineData(":-webkit-any-link")]
    [InlineData(":-webkit-any(.a, b)")]
    [InlineData(":-webkit-any(.a b)", null)]
    [InlineData(":host")]
    [InlineData(":host(.a)")]
    [InlineData(":host(.a, .b)", null)]
    [InlineData(":host-context(.a .b)", null)]
    [InlineData(":lang(en)")]
    [InlineData(":lang( zh-Hant )", ":lang(zh-Hant)")]
    [InlineData(":lang(\\*-US)")]
    [InlineData(":lang(*)", null)]
    [InlineData(":lang(en, fr)")]
    [InlineData(":lang('en')", ":lang(en)")]
    [InlineData(":lang('*-US', '')", ":lang(\\*-US, \"\")")]
    [InlineData(":lang(en,)", null)]
    [InlineData(":lang(en fr)", null)]
    [InlineData(":lang(1)", null)]
    [InlineData(":dir(rtl)")]
    [InlineData(":state(--foo)")]
    [InlineData(":state()", null)]
    [InlineData(":active-view-transition-type(a, b)")]
    [InlineData(":active-view-transition-type(a,)", null)]
    [InlineData(":active-view-transition-type(a b)", null)]
    [InlineData(":-internal-text-field")]
    [InlineData(":-internal-list-box", null)]
    [InlineData(":-internal-is-html", null)]
    [InlineData(":-webkit-foo", null)]
    [InlineData(":unknown", null)]
    [InlineData(":unknown(a)", null)]
    [InlineData(":hover(a)", null)]
    [InlineData(":is", null)]
    [InlineData(":not", null)]
    [InlineData(":heading", null)]
    [InlineData(":has-slotted", null)]
    [InlineData(":marker", null)]
    [InlineData(": hover", null)]
    public void PseudoClassesHaveATextForm(string source, string? expected = "")
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData(":not(a)")]
    [InlineData("*|*:not(*)", ":not(*)")]
    [InlineData(":not(:hover)")]
    [InlineData(":not(.a .b ~ c, .d .e)")]
    [InlineData(":not(:host(:not(.a)))")]
    [InlineData(":host(:not(.a .b))", null)]
    [InlineData(":not()", null)]
    [InlineData(":not(.a, :unknown)", null)]
    [InlineData(":not(::before)", null)]
    [InlineData(":host(::before)", null)]
    [InlineData(":-webkit-any(::after, ::before)", null)]
    [InlineData(":has(.a)")]
    [InlineData(":has(> .a, + b, ~ c)")]
    [InlineData(".a:has(.b:is(.c .d))")]
    [InlineData(":has(:not(.b)):has(.c)")]
    [InlineData(":has", null)]
    [InlineData(":has()", null)]
    [InlineData(":has(123)", null)]
    [InlineData(":has(.a, 123)", null)]
    [InlineData(":has(:has(.a))", null)]
    [InlineData(":has(:is(:has(.a)))", ":has(:is())")]
    [InlineData(":has(::after)", null)]
    [InlineData(":has(:before)", null)]
    [InlineData(":has(,.a)", null)]
    [InlineData(":has((.b), .a)", null)]
    [InlineData("::slotted(:has(.a))", null)]
    [InlineData(":host(:has(.a))", null)]
    [InlineData("::part(foo):has(:hover)", null)]
    public void NegationAndHasRequireValidArguments(string source, string? expected = "")
    {
        Check(source, expected);
    }

    // Chromium leaves out the arguments with an error, unless they contain "&" or ":scope".
    [Theory]
    [InlineData(":is():where()")]
    [InlineData(":is(.a, .b):where(.c)")]
    [InlineData(":IS(ul,ol) > [hidden]", ":is(ul, ol) > [hidden]")]
    [InlineData(".a.b ~ :is(.c.d ~ .e.f)")]
    [InlineData(":is(.a, :unknown, .b)", ":is(.a, .b)")]
    [InlineData(":where(:unknown)", ":where()")]
    [InlineData(":is(:unknown, :where(:unknown))", ":is(:where())")]
    [InlineData(":is(.a, :is(.b, :unknown), .c)", ":is(.a, :is(.b), .c)")]
    [InlineData(":host(:is(.a, .b + .c, .d))", ":host(:is(.a, .d))")]
    [InlineData(":host(:is(,,,,))", ":host(:is())")]
    [InlineData(":is(,,.a,,)", ":is(.a)")]
    [InlineData(":is(@x {,.b,}, .a)", ":is(.a)")]
    [InlineData(":is({,.b,} @x, .a)", ":is(.a)")]
    [InlineData(":is((.b), .a)", ":is(.a)")]
    [InlineData(":is(::before)", ":is()")]
    [InlineData(":is( !& , .a)", ":is(!&, .a)")]
    [InlineData(":is([ :SCOPE ] x, .a)", ":is([ :SCOPE ] x, .a)")]
    [InlineData(":is(scope, (&))", ":is(scope, (&))")]
    [InlineData(":is(.a {})", null)]
    [InlineData("a:is(.b", "a:is(.b)")]
    [InlineData("::part(foo):is(ul)", "::part(foo):is()")]
    [InlineData("::part(foo):where(:hover, :first-child)", "::part(foo):where(:hover)")]
    public void ErrorsInAForgivingListAreLeftOut(string source, string? expected = "")
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData("a:before", "a::before")]
    [InlineData("::AFTER", "::after")]
    [InlineData("*::before", "::before")]
    [InlineData("::slotted(foo)::before")]
    [InlineData("::slotted(*)")]
    [InlineData("::slotted(div)::scroll-button(up)")]
    [InlineData("::slotted(div):not(:where(#id))", "::slotted(div):not(:where())")]
    [InlineData("::slotted", null)]
    [InlineData("::slotted()", null)]
    [InlineData("::slotted(a b)", null)]
    [InlineData("::slotted(a, b)", null)]
    [InlineData("::slotted(foo):hover", null)]
    [InlineData("::slotted(foo) + ::slotted(bar)", null)]
    [InlineData("::slotted(foo)::slotted(bar)", null)]
    [InlineData("::slotted(*)::first-letter", null)]
    [InlineData("::part(foo bar)")]
    [InlineData("::part(foo):hover::before")]
    [InlineData("host::part(ident):hover")]
    [InlineData("::part(foo)::first-line")]
    [InlineData("::part(foo):first-child", null)]
    [InlineData("::part(foo)::part(bar)", null)]
    [InlineData("::part()", null)]
    [InlineData("::part(0)", null)]
    [InlineData(":part(foo)", null)]
    [InlineData("::cue(i)")]
    [InlineData("::cue(i, .a)")]
    [InlineData("*::cue(i)", "::cue(i)")]
    [InlineData("|*::cue(i)")]
    [InlineData("::cue:hover")]
    [InlineData("::cue(i):hover", null)]
    [InlineData("::picker(SELECT)", "::picker(select)")]
    [InlineData("::picker(input)", null)]
    [InlineData("::highlight(*)")]
    [InlineData("::highlight(\\*)")]
    [InlineData("::scroll-button(*)")]
    [InlineData("::scroll-button(UP):disabled")]
    [InlineData("::scroll-button(top)", null)]
    [InlineData("::column::scroll-marker")]
    [InlineData("::column:is(a)", null)]
    [InlineData("div::before::column", null)]
    [InlineData("::before::marker")]
    [InlineData("::view-transition-group(*)")]
    [InlineData("::view-transition-old(foo.a.b)")]
    [InlineData("::view-transition-new(.a)", "::view-transition-new(*.a)")]
    [InlineData("::view-transition-new( foo ):only-child", "::view-transition-new(foo):only-child")]
    [InlineData("::view-transition-group(inherit)", null)]
    [InlineData("::view-transition-group(default)", null)]
    [InlineData("::view-transition-group(* .a)", null)]
    [InlineData("::view-transition-group(foo):hover", null)]
    [InlineData("::-webkit-unknown")]
    [InlineData("::-webkit-unknown:hover")]
    [InlineData("::-webkit-unknown.a", null)]
    [InlineData("::-webkit-unknown(a)", null)]
    [InlineData("::-webkit-any-link", null)]
    [InlineData("::-webkit-scrollbar:horizontal")]
    [InlineData("::-webkit-scrollbar:first-child", null)]
    [InlineData("::-webkit-scrollbar:vertical:not(:first-child)", null)]
    [InlineData("::selection:window-inactive")]
    [InlineData("::selection:window-inactive::before", null)]
    [InlineData("::search-text:not(:current)")]
    [InlineData("::search-text:hover", null)]
    [InlineData("::-internal-whatever", null)]
    [InlineData(":-internal-has-datalist", null)]
    [InlineData(":-internal-multi-select-focus", null)]
    [InlineData("::-webkit-meter-bar:-internal-shadow-host-has-non-auto-appearance", null)]
    [InlineData("::-moz-selection", null)]
    [InlineData("::before#id", null)]
    [InlineData("::after:hover", null)]
    [InlineData("::before *", null)]
    [InlineData("div ::before.a", null)]
    [InlineData("::before:not(.a)", null)]
    [InlineData("::before:is(div)", "::before:is()")]
    public void PseudoElementsHaveATextForm(string source, string? expected = "")
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData("odd", 2, 1)]
    [InlineData("OdD", 2, 1)]
    [InlineData("EveN", 2, 0)]
    [InlineData("0", 0, 0)]
    [InlineData("8", 0, 8)]
    [InlineData("+12", 0, 12)]
    [InlineData("-14", 0, -14)]
    [InlineData("0n", 0, 0)]
    [InlineData("16N", 16, 0)]
    [InlineData("-19n", -19, 0)]
    [InlineData("+23n", 23, 0)]
    [InlineData("n", 1, 0)]
    [InlineData("+n", 1, 0)]
    [InlineData("-N", -1, 0)]
    [InlineData("6n-3", 6, -3)]
    [InlineData("-26N-33", -26, -33)]
    [InlineData("+N-5", 1, -5)]
    [InlineData("-n-7", -1, -7)]
    [InlineData("10n+5", 10, 5)]
    [InlineData("10N +5", 10, 5)]
    [InlineData("10n -5", 10, -5)]
    [InlineData("N+6", 1, 6)]
    [InlineData("+n -7", 1, -7)]
    [InlineData("-n+9", -1, 9)]
    [InlineData("33N- 22", 33, -22)]
    [InlineData("+n- 25", 1, -25)]
    [InlineData("n- 0", 1, 0)]
    [InlineData("-n- 951", -1, -951)]
    [InlineData("29N + 77", 29, 77)]
    [InlineData("+n/**/- 48", 1, -48)]
    [InlineData("-N - 88", -1, -88)]
    [InlineData("3091970736n + 1", int.MaxValue, 1)]
    [InlineData("-3091970736n + 1", int.MinValue, 1)]
    [InlineData("N- 3091970736", 1, -int.MaxValue)]
    [InlineData("N+ 3091970736", 1, int.MaxValue)]
    public void APositionConsistsOfAStepAndAnOffset(string source, int step, int offset)
    {
        Assert.True(CssPositionFormula.Read(new CssTokenStream(source), out var formula));
        Assert.Equal(step, formula.Step);
        Assert.Equal(offset, formula.Offset);
        Assert.Equal($":nth-child({formula})", ReadText($":nth-child({source})"));
    }

    [Theory]
    [InlineData(" odd")]
    [InlineData("+ n")]
    [InlineData("3m+4")]
    [InlineData("12n--34")]
    [InlineData("12n- -34")]
    [InlineData("12n- +34")]
    [InlineData("23n-+43")]
    [InlineData("10n 5")]
    [InlineData("10n + +5")]
    [InlineData("10n + -5")]
    [InlineData("n-99999999999")]
    [InlineData("1.0")]
    [InlineData("(1)")]
    [InlineData(")")]
    [InlineData("")]
    public void APositionCanBeWrong(string source)
    {
        Assert.False(CssPositionFormula.Read(new CssTokenStream(source), out _));
    }

    [Theory]
    [InlineData("2n+1", "1 3 5 7")]
    [InlineData("-n+3", "1 2 3")]
    [InlineData("n+3", "3 4 5 6 7")]
    [InlineData("3", "3")]
    [InlineData("-2n+4", "2 4")]
    [InlineData("0n-1", "")]
    [InlineData("n", "1 2 3 4 5 6 7")]
    [InlineData("n-2147483648", "1 2 3 4 5 6 7")]
    [InlineData("-n-2147483648", "")]
    [InlineData("-2147483648n+10", "")]
    public void APositionMatchesNumbers(string source, string expected)
    {
        Assert.True(CssPositionFormula.Read(new CssTokenStream(source), out var formula));
        Assert.Equal(expected, string.Join(' ', Enumerable.Range(1, 7).Where(position => formula.Matches(position))));
    }

    [Theory]
    [InlineData(":nth-child(2n+1 of .a, .b c)", ":nth-child(2n+1 of .a, .b c)")]
    [InlineData(":nth-last-child( odd  of  .a )", ":nth-last-child(2n+1 of .a)")]
    [InlineData(":nth-child(n of&)", ":nth-child(n of &)")]
    [InlineData(":nth-child(n OF .a)", null)]
    [InlineData(":nth-child(n of)", null)]
    [InlineData(":nth-child(n .a)", null)]
    [InlineData(":nth-of-type(n of .a)", null)]
    [InlineData(":nth-child()", null)]
    public void APositionCanCountOnlySomeElements(string source, string? expected)
    {
        Check(source, expected);
    }

    [Theory]
    [InlineData("div", "div")]
    [InlineData("*", "*")]
    [InlineData(".a", ".a")]
    [InlineData("n|div", "n|div")]
    [InlineData("n|*.a", "n|*.a")]
    [InlineData("d|div", "div")]
    [InlineData("*|div", "*|div")]
    [InlineData("*|*.a", "*|*.a")]
    [InlineData("|*.a", "|*.a")]
    [InlineData("N|div", null)]
    [InlineData("[n|a]", "[n|a]")]
    [InlineData("[d|a]", "[d|a]")]
    [InlineData("n|*::cue(i)", "n|*::cue(i)")]
    [InlineData("*|*::-webkit-volume-slider", "*|*::-webkit-volume-slider")]
    public void PrefixesStandForNamespaces(string source, string? expected)
    {
        Assert.Equal(expected, CssSelectorParser.Parse(source, CssParserContext.Default, CreateNamespaces())?.ToString());
    }

    // The default namespace is a part of each compound, except of the ones inside of ":is()" for
    // the element itself.
    [Theory]
    [InlineData(".a", "urn:default")]
    [InlineData("n|a", "urn:n")]
    [InlineData("|a", "")]
    [InlineData("*|a", "*")]
    [InlineData("*|*:is(.a)", "* missing")]
    [InlineData("*|*:is(*)", "* urn:default")]
    [InlineData("*|*:is(.b .a)", "* missing urn:default")]
    [InlineData("*|*::cue(b)", "missing * *")]
    [InlineData(":host", "missing")]
    public void TheDefaultNamespaceAppliesToMostCompounds(string source, string expected)
    {
        var selectors = CssSelectorParser.Parse(source, CssParserContext.Default, CreateNamespaces());
        Assert.NotNull(selectors);
        Assert.Equal(expected, DescribeNamespaces(selectors));
    }

    [Theory]
    [InlineData("*::placeholder", "InnerElement:::placeholder None:")]
    [InlineData("div::slotted(*)", "SlottedElement:::slotted(*) None:div")]
    [InlineData("::slotted(*)::placeholder", "InnerElement:::placeholder SlottedElement:::slotted(*) None:")]
    [InlineData("a > span.b::part(c):hover", "Part:::part(c):hover Child:span.b None:a")]
    [InlineData("video::-webkit-media-controls", "InnerElement:::-webkit-media-controls None:video")]
    [InlineData("a b::before", "Descendant:b::before None:a")]
    [InlineData("a + b ~ c", "SubsequentSibling:c NextSibling:b None:a")]
    public void SomePseudoElementsAreCompoundsOfTheirOwn(string source, string expected)
    {
        var selector = Assert.Single(ReadList(source)!.Selectors);
        Assert.Equal(expected, string.Join(' ', selector.Compounds.Select(compound => $"{compound.Combinator}:{compound}")));
    }

    [Theory]
    [InlineData(".foo", "& .foo", ".foo")]
    [InlineData(".foo:is(.bar)", "& .foo:is(.bar)", ".foo:is(.bar)")]
    [InlineData("> .foo", "& > .foo", "> .foo")]
    [InlineData("+ .foo ~ b", "& + .foo ~ b", "+ .foo ~ b")]
    [InlineData(".foo > &", ".foo > &", ".foo > &")]
    [InlineData("&.foo", "&.foo", "&.foo")]
    [InlineData("& .foo", "& .foo", "& .foo")]
    [InlineData(".foo > :is(.b, &)", ".foo > :is(.b, &)", ".foo > :is(.b, &)")]
    [InlineData(".foo > :is(.b, !&)", ".foo > :is(.b, !&)", ".foo > :is(.b, !&)")]
    [InlineData(".foo > :is(.b, !:SCOPE)", "& .foo > :is(.b, !:SCOPE)", ".foo > :is(.b, !:SCOPE)")]
    [InlineData(":scope .foo", "& :scope .foo", ":scope .foo")]
    [InlineData(".a, > .b", "& .a, & > .b", ".a, > .b")]
    [InlineData("> > .a", null, null)]
    [InlineData(">", null, null)]
    public void ANestedSelectorRelatesToItsParent(string source, string? inRule, string? inScope)
    {
        Assert.Equal(inRule, ReadText(source, CssNestingKind.Rule));
        Assert.Equal(inScope, ReadText(source, CssNestingKind.Scope));
    }

    [Fact]
    public void AnImplicitScopeIsAPartOfTheSelector()
    {
        var selector = Assert.Single(ReadList("a", CssNestingKind.Scope)!.Selectors);
        Assert.Equal(2, selector.Compounds.Length);
        Assert.True(selector.Compounds[1].IsImplicit);
        Assert.Equal(CssCombinator.Descendant, selector.Compounds[0].Combinator);
        Assert.False(selector.IsRelative);
        Assert.Equal(CssNestingKind.Scope, selector.NestingKind);
        Assert.Equal(CssNestingKind.None, Assert.Single(ReadList("a")!.Selectors).NestingKind);

        var has = Assert.IsType<CssPseudoClassSelector>(ReadList(":has(a)")!.Selectors[0].Compounds[0].Selectors[0]);
        Assert.True(has.Selectors!.Selectors[0].IsRelative);
    }

    [Theory]
    [InlineData("a , .b:is(c, d)  /**/ { }", "a|.b:is(c, d)", CssTokenKind.LeftBrace)]
    [InlineData(" a>b{", "a>b", CssTokenKind.LeftBrace)]
    [InlineData("a", "a", CssTokenKind.EndOfFile)]
    [InlineData("a !, b {", null, CssTokenKind.Comma)]
    [InlineData("a; b {", null, CssTokenKind.LeftBrace)]
    [InlineData("{", null, CssTokenKind.LeftBrace)]
    internal void ThePreludeOfARuleEndsAtTheBlock(string source, string? expected, CssTokenKind next)
    {
        var stream = new CssTokenStream(source);
        var selectors = CssSelectorParser.ReadPrelude(stream, CssParserContext.Default, new CssNamespaces(), CssNestingKind.None, true);
        var texts = selectors?.Selectors.Select(selector => source[selector.Range.Start..selector.Range.End]);
        var text = texts is null
            ? null
            : string.Join('|', texts);
        Assert.Equal(expected, text);
        Assert.Equal(next, stream.Peek().Kind);
    }

    [Fact]
    public void ASemicolonEndsANestedSelector()
    {
        var stream = new CssTokenStream("//color: red; b {");
        Assert.Null(CssSelectorParser.ReadPrelude(stream, CssParserContext.Default, new CssNamespaces(), CssNestingKind.Rule, true));
        Assert.Equal(CssTokenKind.Semicolon, stream.Peek().Kind);
        stream.Reset("//color: red; b {");
        Assert.Null(CssSelectorParser.ReadPrelude(stream, CssParserContext.Default, new CssNamespaces(), CssNestingKind.Rule, false));
        Assert.Equal(CssTokenKind.LeftBrace, stream.Peek().Kind);
    }

    [Theory]
    [InlineData("a > .b", "a > .b")]
    [InlineData("> .b, &", "> .b, &")]
    [InlineData("a::before", null)]
    [InlineData("a {", null)]
    [InlineData("", null)]
    public void AScopeCannotStartAtAPseudoElement(string source, string? expected)
    {
        var stream = new CssTokenStream(source);
        var selectors = CssSelectorParser.ReadScopeBoundary(stream, CssParserContext.Default, new CssNamespaces(), CssNestingKind.Scope);
        Assert.Equal(expected, selectors?.ToString());
    }

    [Theory]
    [InlineData("a > b", true)]
    [InlineData("::-webkit-slider-thumb", true)]
    [InlineData("::cue", true)]
    [InlineData("::-webkit-unknown", false)]
    [InlineData(":is(.a)", true)]
    [InlineData(":is(:unknown)", false)]
    [InlineData(":is(.a, :unknown)", false)]
    [InlineData(":host(:is(:unknown))", false)]
    [InlineData(":is()", false)]
    [InlineData("a, b", false)]
    [InlineData("", false)]
    public void ATestForSupportIsStricter(string source, bool expected)
    {
        Assert.Equal(expected, CssSelectorParser.IsSupported(new CssTokenStream(source), CssParserContext.Default, new CssNamespaces()));
    }

    [Fact]
    public void XmlKeepsTheCaseOfNames()
    {
        var context = new CssParserContext(false, false, CssParserOptions.Default);
        Assert.Equal("DIV[Att]", CssSelectorParser.Parse("DIV[Att]", context, new CssNamespaces())?.ToString());

        // Only ASCII letters have a lowercase form. The first character is the sign for Kelvin.
        Assert.Equal("\u212Abd[\u212Alass]", ReadText("\u212ABD[\u212ALASS]"));
    }

    [Fact]
    public void DeeplyNestedSelectorsEnd()
    {
        const int Depth = 100_000;
        var nested = string.Concat(Enumerable.Repeat(":is(", Depth));
        Assert.StartsWith(":is(:is(", ReadText(nested));
        Assert.Null(ReadText(string.Concat(Enumerable.Repeat(":not(", Depth))));
        Assert.Null(ReadText(string.Concat(Enumerable.Repeat(":has(> :not(", Depth))));
        Assert.Equal(":is()", ReadText($":is({new string('(', Depth)}"));

        var options = new CssParserOptions(2);
        var context = new CssParserContext(true, false, options);
        Assert.Equal(":is(:is(a))", CssSelectorParser.Parse(":is(:is(a))", context, new CssNamespaces())?.ToString());
        Assert.Equal(":is(:is(:is()))", CssSelectorParser.Parse(":is(:is(:is(a)))", context, new CssNamespaces())?.ToString());
    }

    // An empty second argument stands for a text that does not change, and null for an error.
    private static void Check(string source, string? expected)
    {
        var expectedText = expected is ""
            ? source
            : expected;
        Assert.Equal(expectedText, ReadText(source));
        if (expectedText is not null)
        {
            // The text form is stable.
            Assert.Equal(expectedText, ReadText(expectedText));
        }
    }

    private static CssNamespaces CreateNamespaces()
    {
        var namespaces = new CssNamespaces
        {
            Default = "urn:default",
        };
        namespaces.Add("n", "urn:n");
        namespaces.Add("d", "urn:default");
        return namespaces;
    }

    private static string? ReadText(string source, CssNestingKind nestingKind = CssNestingKind.None)
    {
        return ReadList(source, nestingKind)?.ToString();
    }

    private static CssSelectorList? ReadList(string source, CssNestingKind nestingKind = CssNestingKind.None)
    {
        return CssSelectorParser.Parse(source, CssParserContext.Default, new CssNamespaces(), nestingKind);
    }

    // The namespace of each compound: its URI, "*" for all, or "missing" for a compound that lacks
    // a type selector.
    private static string DescribeNamespaces(CssSelectorList selectors)
    {
        var parts = selectors.Selectors.SelectMany(selector => selector.Compounds).SelectMany(DescribeNamespaces);
        return string.Join(' ', parts);
    }

    private static string[] DescribeNamespaces(CssCompoundSelector compound)
    {
        var own = compound.Selectors[0] is CssTypeSelector type
            ? type.Namespace ?? "*"
            : "missing";
        var nested = compound.Selectors
            .Select(selector => (selector as CssPseudoClassSelector)?.Selectors ?? (selector as CssPseudoElementSelector)?.Selectors)
            .OfType<CssSelectorList>()
            .Select(DescribeNamespaces);
        return [own, .. nested];
    }
}
