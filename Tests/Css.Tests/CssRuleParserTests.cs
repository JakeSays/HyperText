using System.Collections.Generic;
using System.Linq;
using HyperText.Css.Rules;
using HyperText.Css.Values;
using Xunit;

namespace HyperText.Css.Tests;

public sealed class CssRuleParserTests
{
    [Fact]
    public void ReadsStyleSheetsLikeChrome()
    {
        var differences = new List<string>();
        foreach (var fields in CaseFile.Read("StyleSheets.txt"))
        {
            var actual = StyleSheetText.Create(fields[0]);
            if (actual != fields[1])
            {
                differences.Add($"{string.Join(" | ", fields)} | {actual}");
            }
        }

        Assert.Empty(differences);
    }

    [Fact]
    public void RulesHaveTheirRange()
    {
        const string Source = "/* a */ p { color: red } @media print { a { color: blue } }  b{}";
        var sheet = CssStyleSheet.Parse(Source, CssParserContext.Default);

        var texts = sheet.Rules.Select(rule => Source[rule.Range.Start..rule.Range.End]);
        Assert.Equal(["p { color: red }", "@media print { a { color: blue } }", "b{}"], texts);
        var media = Assert.IsType<CssMediaRule>(sheet.Rules[1]);
        Assert.Equal("a { color: blue }", Source[media.Rules[0].Range.Start..media.Rules[0].Range.End]);
    }

    [Theory]
    [InlineData(1, "a{@media print{b{clear:left}}}", "a{@media print{}}")]
    [InlineData(2, "a{@media print{b{clear:left}}}", "a{@media print{& b{}}}")]
    [InlineData(3, "a{@media print{b{clear:left}}}", "a{@media print{& b{clear:left;}}}")]
    public void DeepBlocksAreEmpty(int maximumDepth, string source, string expected)
    {
        var context = new CssParserContext(true, false, new CssParserOptions(maximumBlockDepth: maximumDepth));
        var sheet = CssStyleSheet.Parse(source, context);

        Assert.Equal(expected, StyleSheetText.Create(sheet));
    }

    [Fact]
    public void VeryDeepBlocksDoNotEndTheProcess()
    {
        const int Depth = 100_000;
        var source = string.Concat(Enumerable.Repeat("@media print{", Depth)) + "a{}";
        var sheet = CssStyleSheet.Parse(source, CssParserContext.Default);

        Assert.Single(sheet.Rules);
    }

    [Fact]
    public void ImportHasAllParts()
    {
        var sheet = CssStyleSheet.Parse("@import url('a.css') layer(b.c) supports((foo: bar)) print;", CssParserContext.Default);

        var rule = Assert.IsType<CssImportRule>(Assert.Single(sheet.Rules));
        Assert.Equal("a.css", rule.Address.Address);
        Assert.Equal("b.c", rule.Layer);
        Assert.Equal("(foo: bar)", rule.Condition);
        Assert.False(rule.IsSupported);
        Assert.Equal("print", rule.Media.ToString());
    }

    [Fact]
    public void LayerNameKeepsEscapedDot()
    {
        var sheet = CssStyleSheet.Parse("@layer a\\.b, a.b;", CssParserContext.Default);

        var rule = Assert.IsType<CssLayerOrderRule>(Assert.Single(sheet.Rules));
        Assert.Equal(["a\\.b", "a.b"], rule.Names);
    }

    [Fact]
    public void RegisteredPropertyHasTypedValue()
    {
        var sheet = CssStyleSheet.Parse("@property --a { syntax: '<length>'; inherits: true; initial-value: 1in }", CssParserContext.Default);

        var rule = Assert.IsType<CssPropertyRule>(Assert.Single(sheet.Rules));
        Assert.True(rule.IsInherited);
        Assert.IsType<CssNumericValue>(rule.InitialValue);
        Assert.Equal("1in", rule.InitialValue.ToString());
    }
}
