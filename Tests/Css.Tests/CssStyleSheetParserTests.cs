using System;
using System.Linq;
using HyperText.Css.ObjectModel;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssStyleSheetParserTests
{
    [Fact]
    public void ResultContainsRulesAndDeclarations()
    {
        const string Text = "@import url(a.css);\nh1, h2 { color: red; margin: 0 }\n@media print { p { top: 1px } }";
        var styleSheet = new CssStyleSheetParser().Parse(Text);
        Assert.Equal([StyleSheetRuleKind.Import, StyleSheetRuleKind.Style, StyleSheetRuleKind.Media], styleSheet.Rules.Select(static rule => rule.Kind));
        Assert.Equal("h1, h2", styleSheet.Rules[1].Prelude);
        Assert.Equal("red", styleSheet.Rules[1].Style!.FindValue("color"));
        Assert.Equal("1px", styleSheet.Rules[2].Rules[0].Style!.FindValue("top"));
        Assert.Equal(Text, styleSheet.ToString());
        Assert.Null(styleSheet.OwnerElement);
        Assert.Null(styleSheet.Uri);
    }

    [Fact]
    public void InvalidPartsAreOnlyInText()
    {
        const string Text = "a { color: red; error: 1; top } } b { left: 0";
        var styleSheet = new CssStyleSheetParser().Parse(Text);
        Assert.Equal("red", styleSheet.Rules[0].Style!.FindValue("color"));
        Assert.Null(styleSheet.Rules[0].Style!.FindValue("error"));
        Assert.Equal(Text, styleSheet.ToString());
    }

    [Fact]
    public void ResultsDoNotDependOnEachOther()
    {
        var parser = new CssStyleSheetParser();
        var first = parser.Parse("a { color: red }");
        var second = parser.Parse("a { color: red }");
        Assert.True(first.Rules[0].Style!.SetValue("color", "blue"));
        Assert.Equal("a { color: blue }", first.ToString());
        Assert.Equal("a { color: red }", second.ToString());
    }

    [Theory]
    [InlineData(10, true)]
    [InlineData(1, false)]
    public void OptionsLimitCalculations(int maximumMathDepth, bool isValid)
    {
        var parser = new CssStyleSheetParser(new CssParserOptions(maximumMathDepth: maximumMathDepth));
        var style = parser.Parse("a { width: calc(1px * (1 + (2 + 3))) }").Rules[0].Style!;
        Assert.Equal(isValid, style.FindValue("width") is not null);
    }

    [Fact]
    public void TextIsNecessary()
    {
        Assert.Throws<ArgumentNullException>(static () => new CssStyleSheetParser().Parse(null!));
    }
}
