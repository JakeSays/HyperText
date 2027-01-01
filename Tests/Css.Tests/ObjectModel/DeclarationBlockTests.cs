using System;
using System.Linq;
using Xunit;

namespace HyperText.Css.Tests.ObjectModel;

// The values in the block of a rule
public sealed class DeclarationBlockTests
{
    [Theory]
    [InlineData("color: RED", "color", "red")]
    [InlineData("color: RED", "Color", "red")]
    [InlineData("color: red", "width", null)]
    [InlineData("color: red", "unknown", null)]
    [InlineData("color: red; color: blue", "color", "blue")]
    [InlineData("color: red !important; color: blue", "color", "red")]
    [InlineData("color: red; color: error", "color", "red")]
    [InlineData("margin: 5px", "margin-left", "5px")]
    [InlineData("margin: 5px", "margin", "5px")]
    [InlineData("margin: 0 1px 0 1px", "margin", "0px 1px")]
    [InlineData("margin: 5px; margin-left: 0", "margin", "5px 5px 5px 0px")]
    [InlineData("margin: 5px; margin-left: 0 !important", "margin", null)]
    [InlineData("margin-top: 1px; margin-left: 2px", "margin", null)]
    [InlineData("margin: inherit", "margin", "inherit")]
    [InlineData("margin: inherit", "margin-top", "inherit")]
    [InlineData("margin: inherit; margin-top: 0", "margin", null)]
    [InlineData("margin: var(--x) 0", "margin", "var(--x) 0")]
    [InlineData("margin: var(--x) 0", "margin-top", null)]
    [InlineData("margin: var(--x) 0; margin-top: 0", "margin", null)]
    [InlineData("border: 1px solid red", "border", "1px solid red")]
    [InlineData("border: 1px solid red", "border-top-color", "red")]
    [InlineData("border: 1px solid red", "border-width", "1px")]
    [InlineData("background: red", "background-image", "none")]
    [InlineData("background: url(a.png) no-repeat", "background", "url(\"a.png\") no-repeat")]
    [InlineData("font: bold 12px/1.5 Arial, serif", "font", "bold 12px / 1.5 Arial, serif")]
    [InlineData("font: bold 12px/1.5 Arial, serif", "font-weight", "bold")]
    [InlineData("font: menu", "font", "menu")]
    [InlineData("font: menu", "font-size", null)]
    [InlineData("list-style: disc", "list-style", "disc")]
    [InlineData("list-style: none", "list-style", "none")]
    [InlineData("outline: red", "outline", "red")]
    [InlineData("border-left: thin", "border-left", "thin")]
    [InlineData("border-left: medium none", "border-left", "none")]
    [InlineData("border: 0; border-image-width: 2", "border", null)]
    [InlineData("border-image: none 1 / 2", "border-image", "none 1 / 2 / 0 stretch")]
    [InlineData("offset: normal none", "offset", "normal")]
    [InlineData("offset: none 10px", "offset", "none 10px")]
    [InlineData("column-rule: solid", "column-rule", "solid")]
    [InlineData("background: center / 10px, red", "background", "center center / 10px auto, red")]
    [InlineData("gap: 1px env(a)", "gap", "1px env(a)")]
    [InlineData("row-gap: 1px; column-gap: env(a)", "gap", null)]
    [InlineData("all: initial", "all", "initial")]
    [InlineData("all: initial", "color", "initial")]
    [InlineData("all: initial", "margin", "initial")]
    [InlineData("all: initial", "direction", null)]
    [InlineData("all: initial", "--a", null)]
    [InlineData("all: initial; color: red", "all", null)]
    [InlineData("all: initial; color: red", "color", "red")]
    [InlineData("color: red; all: initial", "color", "initial")]
    [InlineData("color: red !important; all: initial", "color", "red")]
    [InlineData("all: var(--a)", "color", null)]
    [InlineData("--Accent:  a  b ", "--Accent", "a  b")]
    [InlineData("--Accent: a", "--accent", null)]
    [InlineData("width: calc(1px + var(--x))", "width", "calc(1px + var(--x))")]
    public void ValueIsFound(string declarations, string name, string? expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse($"p {{ {declarations} }}");
        Assert.Equal(expected, styleSheet.Rules[0].Style!.FindValue(name));
    }

    [Fact]
    public void DeclarationsAreThoseOfText()
    {
        var styleSheet = new CssStyleSheetParser().Parse("p { margin: 0 /* a */ ! important; -webkit-border-radius: 3px; error: 1; COLOR: Red; color: blue; b { top: 0 } --x: {a} }");
        var rule = styleSheet.Rules[0];
        Assert.Equal(
            ["margin: 0px !important", "border-radius: 3px", "color: red", "color: blue"],
            rule.Style!.Declarations.Select(static declaration => declaration.ToString()));
        Assert.Equal("--x: {a}", rule.Rules[1].Style!.ToString());
        Assert.True(rule.Style.IsImportant("margin"));
        Assert.True(rule.Style.IsImportant("margin-left"));
        Assert.False(rule.Style.IsImportant("color"));
        Assert.False(rule.Style.IsImportant("top"));
        Assert.False(rule.Style.IsImportant("error"));
    }

    [Theory]
    [InlineData("p{}", "color", "red", "p{ color: red }")]
    [InlineData("p { }", "color", "red", "p { color: red }")]
    [InlineData("p {\n}", "color", "red", "p {\n    color: red;\n}")]
    [InlineData("  p {\n  }", "color", "red", "  p {\n      color: red;\n  }")]
    [InlineData("p{top:0}", "color", "red", "p{top:0;color: red}")]
    [InlineData("p { top: 0 }", "color", "red", "p { top: 0; color: red }")]
    [InlineData("p { top: 0; }", "color", "red", "p { top: 0; color: red; }")]
    [InlineData("p {\n  top: 0;\n}", "color", "red", "p {\n  top: 0;\n  color: red;\n}")]
    [InlineData("p {\n  top: 0 /* a */\n}", "color", "red", "p {\n  top: 0;\n  color: red /* a */\n}")]
    [InlineData("p { /* a */ }", "color", "red", "p { color: red; /* a */ }")]
    [InlineData("p { error: 1 }", "color", "red", "p { color: red; error: 1 }")]
    [InlineData("p { b { } }", "color", "red", "p { color: red; b { } }")]
    [InlineData("p {b { }}", "color", "red", "p {color: red; b { }}")]
    [InlineData("p { top: 0; b { } }", "color", "red", "p { top: 0; color: red; b { } }")]
    [InlineData("p { color: blue; /* a */ top: 0 }", "color", "red", "p { color: red; /* a */ top: 0 }")]
    [InlineData("p { color /* a */ : blue /* b */ ; top: 0 }", "color", "red", "p { color: red /* b */ ; top: 0 }")]
    [InlineData("p { color: green; color: blue; top: 0 }", "color", "red", "p { color: red; top: 0 }")]
    [InlineData("p{color:green;color:blue}", "color", "red", "p{color: red}")]
    [InlineData("p { color: blue !important; top: 0 }", "color", "red", "p { color: red; top: 0 }")]
    [InlineData("p { margin: 0; top: 0 }", "margin-left", "1px", "p { margin: 0; top: 0; margin-left: 1px }")]
    [InlineData("p { margin-left: 0; margin: 0 }", "margin-left", "1px", "p { margin: 0; margin-left: 1px }")]
    [InlineData("p { margin-left: 0; margin: 0 }", "margin", "1px", "p { margin: 1px }")]
    [InlineData("p { margin: 0 !important }", "margin-left", "1px", "p { margin-top: 0px !important; margin-right: 0px !important; margin-bottom: 0px !important; margin-left: 1px }")]
    [InlineData("p { margin-left: 0; margin-inline-start: 2px }", "margin-left", "1px", "p { margin-inline-start: 2px; margin-left: 1px }")]
    [InlineData("p { margin-left: 0; margin-inline: 2px; top: 0 }", "margin-left", "1px", "p { margin-inline: 2px; top: 0; margin-left: 1px }")]
    [InlineData("p { margin-left: 0; margin-right: 2px }", "margin-left", "1px", "p { margin-left: 1px; margin-right: 2px }")]
    [InlineData("p { overflow-x: hidden; width: 0 }", "margin-left", "1px", "p { overflow-x: hidden; width: 0; margin-left: 1px }")]
    [InlineData("p { overflow-x: hidden; overflow-block: clip }", "overflow-x", "auto", "p { overflow-block: clip; overflow-x: auto }")]
    [InlineData("p { color: blue; direction: rtl; margin: 0 !important; --a: 1 }", "all", "initial", "p { direction: rtl; all: initial; --a: 1 }")]
    [InlineData("p { color: blue; all: initial }", "color", "red", "p { all: initial; color: red }")]
    [InlineData("p { --a: 1; --A: 2 }", "--A", "3", "p { --a: 1; --A: 3 }")]
    [InlineData("p { }", "--a", "", "p { --a: }")]
    [InlineData("p { }", "--a", "{ b: c; }", "p { --a: { b: c; } }")]
    [InlineData("p { }", "content", "'a", "p { content: 'a' }")]
    [InlineData("p { }", "background", "url(a.png", "p { background: url(a.png) }")]
    [InlineData("p { }", "COLOR", " red ", "p { color: red }")]
    [InlineData("p { top: 0", "color", "red", "p { top: 0; color: red}")]
    [InlineData("@media print {\n    p { top: 0 }\n}", "color", "red", "@media print {\n    p { top: 0; color: red }\n}")]
    [InlineData("@font-face { src: url(a) }", "src", "url(b)", "@font-face { src: url(b) }")]
    [InlineData("@font-face { src: url(a) }", "font-family", "x", "@font-face { src: url(a); font-family: x }")]
    [InlineData("@page { margin: 0; @top-left { } }", "size", "a4", "@page { margin: 0; size: a4; @top-left { } }")]
    [InlineData("@page { @top-left { } }", "size", "a4", "@page { size: a4; @top-left { } }")]
    [InlineData("@page { @top-left { } margin: 0 }", "size", "a4", "@page { @top-left { } margin: 0; size: a4 }")]
    public void ValueIsSet(string text, string name, string value, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var rule = styleSheet.Rules[0];
        if (text.StartsWith("@media", StringComparison.Ordinal))
        {
            rule = rule.Rules[0];
        }

        Assert.True(rule.Style!.SetValue(name, value));
        Assert.Equal(expected, styleSheet.ToString());
        Assert.NotNull(rule.Style.FindValue(name));
    }

    [Theory]
    [InlineData("p { color: blue }", "p { color: red !important }")]
    [InlineData("p { color: blue !important }", "p { color: red !important }")]
    [InlineData("p { all: initial !important }", "p { all: initial !important; color: red !important }")]
    public void ImportantValueIsSet(string text, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        Assert.True(styleSheet.Rules[0].Style!.SetValue("color", "red", true));
        Assert.Equal(expected, styleSheet.ToString());
    }

    [Theory]
    [InlineData("p { top: 0 }", "color", "", false)]
    [InlineData("p { top: 0 }", "color", "error", false)]
    [InlineData("p { top: 0 }", "color", "red; left: 0", false)]
    [InlineData("p { top: 0 }", "color", "red;", false)]
    [InlineData("p { top: 0 }", "color", "red } b { left: 0", false)]
    [InlineData("p { top: 0 }", "color", "red !important", false)]
    [InlineData("p { top: 0 }", "color", "red !important", true)]
    [InlineData("p { top: 0 }", "error", "red", false)]
    [InlineData("p { top: 0 }", "left: 0; color", "red", false)]
    [InlineData("p { top: 0 }", "", "red", false)]
    [InlineData("p { top: 0 }", "--a", "b } c", false)]
    [InlineData("p { top: 0 }", "--a", "b; c", false)]
    [InlineData("p { top: 0 }", "--a", "b !important", false)]
    [InlineData("p { margin: var(--a) !important }", "margin-left", "1px", false)]
    [InlineData("p { all: initial !important }", "margin-left", "1px", false)]
    [InlineData("@font-face { src: url(a) }", "color", "red", false)]
    [InlineData("@font-face { src: url(a) }", "src", "url(b)", true)]
    [InlineData("@position-try --a { top: 0 }", "color", "red", false)]
    [InlineData("@position-try --a { top: 0 }", "left", "0", true)]
    [InlineData("@property --a { syntax: '*'; inherits: false }", "syntax", "'<error>'", false)]
    public void InvalidValueIsNotSet(string text, string name, string value, bool isImportant)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        Assert.False(styleSheet.Rules[0].Style!.SetValue(name, value, isImportant));
        Assert.Equal(text, styleSheet.ToString());
    }

    [Theory]
    [InlineData("p { color: red }", "color", "p { }")]
    [InlineData("p { color: red; }", "color", "p { }")]
    [InlineData("p {\n    color: red;\n    top: 0;\n}", "color", "p {\n    top: 0;\n}")]
    [InlineData("p {\n    color: red;\n    top: 0;\n}", "top", "p {\n    color: red;\n}")]
    [InlineData("p { color: red; top: 0 }", "top", "p { color: red; }")]
    [InlineData("p{color:red; top:0}", "color", "p{top:0}")]
    [InlineData("p{color:red; color:blue; top:0}", "color", "p{top:0}")]
    [InlineData("p { color: red; color: blue; top: 0 }", "color", "p { top: 0 }")]
    [InlineData("p { color: red; top: 0; color: blue }", "color", "p { top: 0; }")]
    [InlineData("p { color: red; color: blue }", "color", "p { }")]
    [InlineData("p { margin: 5px }", "margin-left", "p { margin-top: 5px; margin-right: 5px; margin-bottom: 5px }")]
    [InlineData("p {\n    margin: 5px;\n}", "margin-left", "p {\n    margin-top: 5px;\n    margin-right: 5px;\n    margin-bottom: 5px;\n}")]
    [InlineData("p { margin: inherit !important }", "margin-left", "p { margin-top: inherit !important; margin-right: inherit !important; margin-bottom: inherit !important }")]
    [InlineData("p { margin-left: 5px; margin-right: 0; margin-top: 1px }", "margin", "p { }")]
    [InlineData("p { overflow: hidden }", "overflow-x", "p { overflow-y: hidden }")]
    [InlineData("p { --a: 1; --A: 2 }", "--a", "p { --A: 2 }")]
    [InlineData("@font-face { src: url(a); font-family: x }", "SRC", "@font-face { font-family: x }")]
    public void ValueIsRemoved(string text, string name, string expected)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        var style = styleSheet.Rules[0].Style!;
        Assert.True(style.RemoveValue(name));
        Assert.Equal(expected, styleSheet.ToString());
        Assert.Null(style.FindValue(name));
        Assert.False(style.RemoveValue(name));
    }

    // The parts of a large shorthand use smaller ones where that is possible.
    [Fact]
    public void LargeShorthandIsDivided()
    {
        var styleSheet = new CssStyleSheetParser().Parse("p { border: 1px solid red }");
        var style = styleSheet.Rules[0].Style!;
        Assert.True(style.RemoveValue("border-top-color"));
        Assert.Null(style.FindValue("border"));
        Assert.Null(style.FindValue("border-color"));
        Assert.Equal("1px", style.FindValue("border-width"));
        Assert.Equal("solid", style.FindValue("border-style"));
        Assert.Equal("none", style.FindValue("border-image"));
        Assert.Equal("red", style.FindValue("border-left-color"));
        Assert.True(style.Declarations.Length <= 6, style.ToString());
    }

    [Theory]
    [InlineData("p { color: red }", "top")]
    [InlineData("p { color: red }", "error")]
    [InlineData("p { margin: var(--a) }", "margin-left")]
    [InlineData("p { all: initial }", "margin-left")]
    [InlineData("p { font: menu }", "font-size")]
    [InlineData("@property --a { syntax: '*'; inherits: false }", "syntax")]
    public void MissingValueIsNotRemoved(string text, string name)
    {
        var styleSheet = new CssStyleSheetParser().Parse(text);
        Assert.False(styleSheet.Rules[0].Style!.RemoveValue(name));
        Assert.Equal(text, styleSheet.ToString());
    }

    // Declarations after a rule only exist as long as there is at least one.
    [Fact]
    public void EmptyDeclarationsDisappear()
    {
        var styleSheet = new CssStyleSheetParser().Parse("p { b { } color: red; top: 0; i { } }");
        var rule = styleSheet.Rules[0];
        var declarations = rule.Rules[1];
        Assert.True(declarations.Style!.RemoveValue("top"));
        Assert.True(declarations.Style.SetValue("left", "0"));
        Assert.Equal("p { b { } color: red; left: 0; i { } }", styleSheet.ToString());
        Assert.True(declarations.Style.RemoveValue("left"));
        Assert.True(declarations.Style.RemoveValue("color"));
        Assert.Equal("p { b { } i { } }", styleSheet.ToString());
        Assert.Equal(2, rule.Rules.Length);
        Assert.Null(declarations.Parent);
        Assert.False(declarations.Style.SetValue("left", "0"));
    }
}
