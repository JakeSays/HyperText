using System;
using System.Linq;
using HyperText.Css.ObjectModel;
using Xunit;

namespace HyperText.Css.Tests.ObjectModel;

// Style sheets that an application reads and changes
public sealed class StyleSheetTests
{
    [Fact]
    public void RulesAreInOrder()
    {
        var styleSheet = new CssStyleSheetParser().Parse("""
            @charset "utf-8";
            @import url(a.css) layer(b)   print;
            @namespace svg "http://www.w3.org/2000/svg";
            @layer a, b;
            h1,h2>b { color: red; i { color: blue } margin: 0 }
            @media (width<600px)and (color) { p { color: red } }
            @unknown { p { color: red } }
            @supports (display:grid) { }
            @container  card (width > 1px) { }
            @starting-style { }
            @scope (.a) to (.b) { color: red; p { } }
            @layer c { }
            @keyframes fade { from,50% { opacity: 0 } to { opacity: 1 } }
            @page :first { margin: 1cm; @top-left { content: 'a' } }
            @font-face { font-family: x; src: url(x.woff2) }
            @font-palette-values --p { font-family: x }
            @font-feature-values X { @swash { a: 1 } }
            @counter-style /* a comment */ c { system: cyclic; symbols: '*' }
            @property --length { syntax: "<length>"; inherits: false; initial-value: 1px }
            @position-try --t { left: 0 }
            @view-transition { navigation: auto }
            @function --f(--x) { result: var(--x) }
            """);
        string[] expected =
        [
            "Import: url(\"a.css\") layer(b) print",
            "Namespace: svg \"http://www.w3.org/2000/svg\"",
            "LayerOrder: a, b",
            "Style: h1, h2 > b [color: red]",
            "  Style: & i [color: blue]",
            "  NestedDeclarations:  [margin: 0px]",
            "Media: (width < 600px) and (color)",
            "  Style: p [color: red]",
            "Supports: (display:grid)",
            "Container: card (width > 1px)",
            "StartingStyle: ",
            "Scope: (.a) to (.b)",
            "  NestedDeclarations:  [color: red]",
            "  Style: p []",
            "Layer: c",
            "Keyframes: fade",
            "  Keyframe: 0%, 50% [opacity: 0]",
            "  Keyframe: 100% [opacity: 1]",
            "Page: :first [margin: 1cm]",
            "  PageMargin:  [content: \"a\"]",
            "FontFace:  [font-family: x; src: url(\"x.woff2\")]",
            "FontPaletteValues: --p [font-family: x]",
            "FontFeatureValues: X",
            "CounterStyle: c [system: cyclic; symbols: \"*\"]",
            "Property: --length [syntax: \"<length>\"; inherits: false; initial-value: 1px]",
            "PositionTry: --t [left: 0px]",
            "ViewTransition:  [navigation: auto]",
            "Function: --f(--x)",
            "  FunctionDeclarations:  [result: var(--x)]",
        ];
        Assert.Equal(string.Join('\n', expected), string.Join('\n', styleSheet.Rules.SelectMany(static rule => Describe(rule, ""))));
    }

    // The new rule gets the format of its neighbors.
    [Theory]
    [InlineData("", 0, "a { }", "a { }")]
    [InlineData("\n", 0, "a { }", "\na { }\n")]
    [InlineData("b { }", 0, "a { }", "a { }\nb { }")]
    [InlineData("b { }", 1, "a { }", "b { }\na { }")]
    [InlineData("\n    b { }\n", 1, "a { }", "\n    b { }\n    a { }\n")]
    [InlineData("b { }\n\nc { }\n", 1, "a { }", "b { }\n\na { }\n\nc { }\n")]
    [InlineData("b { }\n\nc { }\n", 2, "a { }", "b { }\n\nc { }\n\na { }\n")]
    [InlineData("b { }\n/* c */\nc { }\n", 1, "a { }", "b { }\na { }\n/* c */\nc { }\n")]
    [InlineData("/* title */", 0, "a { }", "/* title */\na { }")]
    [InlineData("/* title */\n", 0, "a { }", "/* title */\na { }\n")]
    [InlineData("error", 0, "a { }", "a { }\nerror")]
    [InlineData("b { color: red", 1, "a { }", "b { color: red}\na { }")]
    [InlineData("b { color: 'red", 1, "a { }", "b { color: 'red'}\na { }")]
    [InlineData("b { } /* open", 1, "a { }", "b { }\na { } /* open*/")]
    [InlineData("b { top: url(x", 1, "a { }", "b { top: url(x)}\na { }")]
    [InlineData("b { top: url(x y", 1, "a { }", "b { top: url(x y)}\na { }")]
    [InlineData("b { }", 0, "@import 'a.css'", "@import 'a.css';\nb { }")]
    [InlineData("@import 'a.css';", 1, " /* x */ @import 'b.css' ; /* y */ ", "@import 'a.css';\n@import 'b.css' ;")]
    [InlineData("b { }", 1, "a { color: red", "b { }\na { color: red}")]
    [InlineData("b { }", 1, "@media print { a { color: 'x", "b { }\n@media print { a { color: 'x'}}")]
    public void RuleIsInserted(string text, int index, string rule, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var count = styleSheet.Rules.Length;
        var newRule = styleSheet.InsertRule(index, rule);
        Assert.NotNull(newRule);
        Assert.Equal(expected, styleSheet.ToString());
        Assert.Equal(count + 1, styleSheet.Rules.Length);
        Assert.Same(newRule, styleSheet.Rules[index]);
        Assert.Same(styleSheet, newRule.Parent);
    }

    [Theory]
    [InlineData("b { }", 0, "")]
    [InlineData("b { }", 0, "a")]
    [InlineData("b { }", 0, "color: red")]
    [InlineData("b { }", 0, "a { } c { }")]
    [InlineData("b { }", 0, "a { } }")]
    [InlineData("b { }", 0, "} a { }")]
    [InlineData("b { }", 0, "a { } junk")]
    [InlineData("b { }", 0, "a::unknown { }")]
    [InlineData("b { }", 0, "@unknown { }")]
    [InlineData("b { }", 1, "@import 'a.css';")]
    [InlineData("@import 'a.css';", 0, "a { }")]
    [InlineData("@import 'a.css'; svg|a { }", 1, "@import 'b.css'; @import 'c.css';")]
    [InlineData("b { }", 0, "50% { color: red }")]
    [InlineData("b { }", 0, "@property --a { syntax: '*' }")]
    public void InvalidRuleIsNotInserted(string text, int index, string rule)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var rules = styleSheet.Rules;
        Assert.Null(styleSheet.InsertRule(index, rule));
        Assert.Equal(text, styleSheet.ToString());
        Assert.Equal(rules, styleSheet.Rules);
    }

    [Theory]
    [InlineData("@media print { }", 0, "a { }", "@media print { a { } }")]
    [InlineData("@media print {}", 0, "a { }", "@media print { a { } }")]
    [InlineData("@media print {\n}", 0, "a { }", "@media print {\n    a { }\n}")]
    [InlineData("\t@media print {\n\t}", 0, "a { }", "\t@media print {\n\t\ta { }\n\t}")]
    [InlineData("@media print {\n  b { }\n}", 1, "a { }", "@media print {\n  b { }\n  a { }\n}")]
    [InlineData("@media print {\n  b { }\n}", 0, "a { }", "@media print {\n  a { }\n  b { }\n}")]
    [InlineData("@media print {\n  /* b */\n}", 0, "a { }", "@media print {\n  /* b */\n    a { }\n}")]
    [InlineData("@keyframes a { from { top: 0 } }", 1, "50% { top: 1px }", "@keyframes a { from { top: 0 } 50% { top: 1px } }")]
    [InlineData("@page { margin: 0 }", 0, "@top-left { content: 'a' }", "@page { margin: 0; @top-left { content: 'a' } }")]
    [InlineData("p { color: red }", 0, "b { }", "p { color: red; b { } }")]
    [InlineData("p {\n    color: red;\n}", 0, "b { }", "p {\n    color: red;\n    b { }\n}")]
    [InlineData("p { color: red; b { } margin: 0 }", 2, "i { }", "p { color: red; b { } margin: 0; i { } }")]
    [InlineData("p { color: red; b { } margin: 0 }", 1, "i { }", "p { color: red; b { } i { } margin: 0 }")]
    [InlineData("p { color: red; b { } }", 0, "i { }", "p { color: red; i { } b { } }")]
    [InlineData("p { b { } }", 1, "color: red", "p { b { } color: red; }")]
    [InlineData("p { @media print { } }", 0, "color: red; margin: 0", "p { @media print { color: red; margin: 0; } }")]
    [InlineData("@function --f() { }", 0, "result: 1", "@function --f() { result: 1; }")]
    public void InnerRuleIsInserted(string text, int index, string rule, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        RuleContainer container = styleSheet.Rules[0];
        if (text.Contains("p { @media", StringComparison.Ordinal))
        {
            container = container.Rules[0];
        }

        var newRule = container.InsertRule(index, rule);
        Assert.NotNull(newRule);
        Assert.Equal(expected, styleSheet.ToString());
        Assert.Same(newRule, container.Rules[index]);
        Assert.Same(container, newRule.Parent);
        Assert.Same(styleSheet, newRule.StyleSheet);
    }

    [Theory]
    [InlineData("@media print { }", 0, "@import 'a.css';")]
    [InlineData("@media print { }", 0, "a { } } b { }")]
    [InlineData("@media print { }", 0, "a { } } @unknown {")]
    [InlineData("@media print { }", 0, "color: red")]
    [InlineData("@keyframes a { }", 0, "a { }")]
    [InlineData("@font-face { }", 0, "a { }")]
    [InlineData("@layer a;", 0, "a { }")]
    [InlineData("p { b { } color: red }", 2, "margin: 0")]
    [InlineData("p { b { } color: red }", 1, "margin: 0")]
    [InlineData("p { color: red }", 0, "margin: 0")]
    public void InvalidInnerRuleIsNotInserted(string text, int index, string rule)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        Assert.Null(styleSheet.Rules[0].InsertRule(index, rule));
        Assert.Equal(text, styleSheet.ToString());
    }

    [Theory]
    [InlineData("a { }", 0, "")]
    [InlineData("a { }\nb { }", 0, "b { }")]
    [InlineData("a { }\nb { }\n", 1, "a { }\n")]
    [InlineData("\n    a { }\n    b { }\n", 0, "\n    b { }\n")]
    [InlineData("a { }\n/* b */\nb { }", 1, "a { }\n/* b */")]
    [InlineData("@import 'a.css';\n@import 'b.css';\nb { }", 1, "@import 'a.css';\nb { }")]
    [InlineData("a { } b { color: red", 0, "b { color: red}")]
    public void RuleIsRemoved(string text, int index, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var rule = styleSheet.Rules[index];
        var ruleText = rule.ToString();
        Assert.True(styleSheet.RemoveRule(rule));
        Assert.Equal(expected, styleSheet.ToString());
        Assert.DoesNotContain(rule, styleSheet.Rules);
        Assert.Null(rule.Parent);
        Assert.Null(rule.StyleSheet);
        Assert.Equal(ruleText, rule.ToString());
        Assert.False(styleSheet.RemoveRule(rule));
    }

    // Two groups of declarations become one if the rule between them disappears.
    [Theory]
    [InlineData("p { b { } color: red; i { } margin: 0 }", 2, "p { b { } color: red; margin: 0 }", 2)]
    [InlineData("p { b { } color: red; i { } margin: 0 }", 0, "p { color: red; i { } margin: 0 }", 2)]
    [InlineData("p { b { } color: red; i { } margin: 0 }", 1, "p { b { } i { } margin: 0 }", 3)]
    [InlineData("p { b { } color: red; i { } margin: 0 }", 3, "p { b { } color: red; i { } }", 3)]
    [InlineData("p { top: 0; b { } color: red }", 0, "p { top: 0; color: red }", 0)]
    [InlineData("@scope { b { } color: red; }", 0, "@scope { color: red; }", 1)]
    public void DeclarationsJoinAfterRemoval(string text, int index, string expected, int expectedCount)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var container = styleSheet.Rules[0];
        Assert.True(container.RemoveRule(container.Rules[index]));
        Assert.Equal(expected, styleSheet.ToString());
        Assert.Equal(expectedCount, container.Rules.Length);
    }

    [Fact]
    public void RuleOfAnotherContainerIsNotRemoved()
    {
        var styleSheet = new CssStyleSheetParser().Parse("@media print { a { } } b { }");
        Assert.False(styleSheet.RemoveRule(styleSheet.Rules[0].Rules[0]));
        Assert.False(styleSheet.Rules[0].RemoveRule(styleSheet.Rules[1]));
        Assert.False(new CssStyleSheetParser().Parse("b { }").RemoveRule(styleSheet.Rules[1]));
    }

    // The selector is only valid together with the namespace.
    [Fact]
    public void NecessaryRuleIsNotRemoved()
    {
        const string Text = "@namespace svg 'x'; svg|a { }";
        var styleSheet = new CssStyleSheetParser().Parse(Text);
        Assert.False(styleSheet.RemoveRule(styleSheet.Rules[0]));
        Assert.Equal(Text, styleSheet.ToString());
        Assert.True(styleSheet.RemoveRule(styleSheet.Rules[1]));
        Assert.True(styleSheet.RemoveRule(styleSheet.Rules[0]));
        Assert.Equal("", styleSheet.ToString());
    }

    [Theory]
    [InlineData("a { }", "h1,h2", "h1,h2 { }", "h1, h2")]
    [InlineData("a{}", " .x > b /* y */", ".x > b{}", ".x > b")]
    [InlineData("@media print { }", "screen", "@media screen { }", "screen")]
    [InlineData("@media{ }", "screen", "@media screen{ }", "screen")]
    [InlineData("@media { }", "(width > 1px", "@media (width > 1px) { }", "(width > 1px)")]
    [InlineData("@media print { }", "", "@media  { }", "")]
    [InlineData("@media/* a */print/* b */{ }", "screen", "@media/* a */screen/* b */{ }", "screen")]
    [InlineData("@keyframes a { }", "'b c'", "@keyframes 'b c' { }", "\"b c\"")]
    [InlineData("@import 'a.css';", "url(b.css) print", "@import url(b.css) print;", "url(\"b.css\") print")]
    [InlineData("@page { }", "x:first", "@page x:first { }", "x:first")]
    public void PreludeChanges(string text, string prelude, string expected, string expectedPrelude)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var rule = styleSheet.Rules[0];
        Assert.True(rule.SetPrelude(prelude));
        Assert.Equal(expected, styleSheet.ToString());
        Assert.Equal(expectedPrelude, rule.Prelude);
        Assert.Same(rule, styleSheet.Rules[0]);
    }

    [Theory]
    [InlineData("a { }", "")]
    [InlineData("a { }", "b { } c")]
    [InlineData("a { }", "b; c")]
    [InlineData("a { }", "b }")]
    [InlineData("a { }", "::unknown")]
    [InlineData("a { }", "@media print")]
    [InlineData("@layer a;", "a b")]
    [InlineData("@font-face { }", "a")]
    [InlineData("@keyframes a { }", "none")]
    public void InvalidPreludeDoesNotChangeRule(string text, string prelude)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        Assert.False(styleSheet.Rules[0].SetPrelude(prelude));
        Assert.Equal(text, styleSheet.ToString());
    }

    // An application can keep the objects.
    [Fact]
    public void ObjectsStaySame()
    {
        var styleSheet = new CssStyleSheetParser().Parse("a { } @media print { b { } c { color: red } } d { }");
        var media = styleSheet.Rules[1];
        var inner = media.Rules[1];
        var last = styleSheet.Rules[2];
        Assert.True(styleSheet.RemoveRule(styleSheet.Rules[0]));
        Assert.NotNull(styleSheet.InsertRule(0, "e { }"));
        Assert.NotNull(styleSheet.InsertRule(0, "f { }"));
        Assert.NotNull(media.InsertRule(0, "g { }"));
        Assert.Same(media, styleSheet.Rules[2]);
        Assert.Same(inner, media.Rules[2]);
        Assert.Same(last, styleSheet.Rules[3]);
        Assert.Equal("red", inner.Style!.FindValue("color"));
        Assert.True(inner.Style.SetValue("color", "blue"));
        Assert.Equal("f { } e { } @media print { g { } b { } c { color: blue } } d { }", styleSheet.ToString());
    }

    // Changes at several places, in rules that already have a new text and in those that do not
    [Fact]
    public void FormatStaysAfterSeveralChanges()
    {
        var styleSheet = new CssStyleSheetParser().Parse("\n  a {\n    top: 0;\n  }\n\n  /* b */\n  @media print {\n    b {\n    }\n  }\n  c { }\n");
        var first = styleSheet.Rules[0];
        var media = styleSheet.Rules[1];
        var last = styleSheet.Rules[2];
        Assert.True(first.Style!.RemoveValue("top"));
        Assert.True(first.Style.SetValue("left", "0"));
        Assert.True(media.Rules[0].Style!.SetValue("color", "red"));
        Assert.True(media.Rules[0].Style!.RemoveValue("color"));
        Assert.True(media.Rules[0].Style!.SetValue("width", "1px"));
        Assert.True(last.SetPrelude("d"));
        Assert.NotNull(media.AddRule("e { }"));
        Assert.NotNull(styleSheet.InsertRule(1, "f { }"));
        Assert.True(last.Style!.SetValue("right", "0"));
        Assert.Equal(
            "\n  a {\n      left: 0;\n  }\n  f { }\n\n  /* b */\n  @media print {\n    b {\n        width: 1px;\n    }\n    e { }\n  }\n  d { right: 0 }\n",
            styleSheet.ToString());
    }

    // An import behind another rule is an error, and removing that rule would make it valid.
    [Fact]
    public void IgnoredRuleStaysIgnored()
    {
        const string Text = "a { } @import 'x.css'; b { }";
        var styleSheet = new CssStyleSheetParser().Parse(Text);
        Assert.Equal(2, styleSheet.Rules.Length);
        Assert.False(styleSheet.RemoveRule(styleSheet.Rules[0]));
        Assert.Equal(Text, styleSheet.ToString());
        Assert.True(styleSheet.RemoveRule(styleSheet.Rules[1]));
        Assert.Equal("a { } @import 'x.css';", styleSheet.ToString());
    }

    // The prefix of a new selector refers to the namespace at the start.
    [Fact]
    public void NewRuleUsesNamespace()
    {
        var styleSheet = new CssStyleSheetParser().Parse("@namespace svg 'x';");
        Assert.Null(styleSheet.AddRule("n|a { }"));
        Assert.NotNull(styleSheet.AddRule("svg|a { }"));
        Assert.NotNull(styleSheet.InsertRule(1, "@namespace n 'y';"));
        Assert.True(styleSheet.Rules[2].SetPrelude("n|b"));
        Assert.False(styleSheet.RemoveRule(styleSheet.Rules[1]));
        Assert.True(styleSheet.RemoveRule(styleSheet.Rules[0]));
        Assert.Equal("@namespace n 'y';\nn|b { }", styleSheet.ToString());
    }

    // A rule in a removed one belongs to it, but not to the style sheet.
    [Fact]
    public void RemovedRuleDoesNotChange()
    {
        var styleSheet = new CssStyleSheetParser().Parse("@media print { b { color: red } }");
        var media = styleSheet.Rules[0];
        var inner = media.Rules[0];
        Assert.True(styleSheet.RemoveRule(media));
        Assert.Same(media, inner.Parent);
        Assert.Null(inner.StyleSheet);
        Assert.Same(inner, media.Rules[0]);
        Assert.Equal("red", inner.Style!.FindValue("color"));
        Assert.False(inner.Style.SetValue("color", "blue"));
        Assert.False(inner.Style.RemoveValue("color"));
        Assert.False(inner.SetPrelude("c"));
        Assert.False(media.RemoveRule(inner));
        Assert.Null(media.AddRule("c { }"));
        Assert.Equal("@media print { b { color: red } }", media.ToString());
    }

    [Fact]
    public void WrongIndexThrows()
    {
        var styleSheet = new CssStyleSheetParser().Parse("a { }");
        Assert.Throws<ArgumentOutOfRangeException>(() => styleSheet.InsertRule(2, "b { }"));
        Assert.Throws<ArgumentOutOfRangeException>(() => styleSheet.InsertRule(-1, "b { }"));
    }

    private static string[] Describe(StyleSheetRule rule, string indentation)
    {
        var style = rule.Style is { } declarations
            ? $" [{declarations}]"
            : "";
        return
        [
            $"{indentation}{rule.Kind}: {rule.Prelude}{style}",
            .. rule.Rules.SelectMany(inner => Describe(inner, $"{indentation}  ")),
        ];
    }
}
