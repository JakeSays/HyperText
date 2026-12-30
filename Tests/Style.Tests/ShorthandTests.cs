using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Style.Tests;

// The values of properties such as "margin", which consist of several others
public sealed class ShorthandTests
{
    // The file contains the results of "getComputedStyle" in Chrome.
    [Fact]
    public void ValuesAreThoseOfChrome()
    {
        var failures = new List<string>();
        foreach (var fields in ReadCases())
        {
            var actual = FindValue(fields[1], fields[0]);
            if (actual != fields[2])
            {
                failures.Add($"{fields[0]} for '{fields[1]}' is '{actual}' instead of '{fields[2]}'");
            }
        }

        Assert.Empty(failures);
    }

    // The text is valid CSS that describes the same values.
    [Fact]
    public void ParsedTextHasSameValue()
    {
        var failures = new List<string>();
        foreach (var fields in ReadCases())
        {
            if (fields[2].Length == 0)
            {
                continue;
            }

            // A shorthand such as "margin-block" depends on the direction of the text.
            var directions = fields[1].Split("; ").Where(static text => text.StartsWith("writing-mode", StringComparison.Ordinal) || text.StartsWith("direction", StringComparison.Ordinal));
            var actual = FindValue($"{string.Join("; ", directions)}; {fields[0]}: {fields[2]}", fields[0]);
            if (actual != fields[2])
            {
                failures.Add($"{fields[0]}: {fields[2]} turned into '{actual}'");
            }
        }

        Assert.Empty(failures);
    }

    // Chrome returns texts for these that are not valid, or that mean something else.
    [Theory]
    [InlineData("grid", "", "none")]
    [InlineData("grid", "grid-template: 10px / 20px", "10px / 20px")]
    [InlineData("grid", "grid-template: 'a b' 10px 'c c' / 1fr 2fr", "\"a b\" 10px \"c c\" / 1fr 2fr")]
    [InlineData("grid", "grid-auto-flow: column", "none / auto-flow")]
    [InlineData("grid", "grid: 10px / auto-flow dense 5px", "10px / auto-flow dense 5px")]
    [InlineData("grid", "grid: auto-flow / 20px 30px", "none / 20px 30px")]
    [InlineData("grid", "grid: auto-flow dense 5px 6px / 20px", "auto-flow dense 5px 6px / 20px")]
    [InlineData("grid", "grid: auto-flow 5px / 20px; grid-template-areas: 'a'", "")]
    [InlineData("grid", "grid: auto-flow 5px / 20px; grid-auto-columns: 1px", "")]
    [InlineData("grid", "grid: auto-flow 5px / 20px; grid-template-rows: 1px", "")]
    [InlineData("grid", "grid-template-areas: 'a'", "")]
    [InlineData("grid-template", "grid-template: 'a' 10px / 1fr; grid-template-columns: subgrid", "")]
    [InlineData("grid-template", "grid-template: 'a' 10px / 1fr; grid-template-columns: repeat(2, 1fr)", "")]
    [InlineData("grid-template", "grid-template: 'a' 10px / 1fr; grid-template-rows: 1px 2px", "")]
    [InlineData("animation-range", "animation-range-start: entry; animation-range-end: 0%", "entry 0% 0%")]
    [InlineData("timeline-trigger", "timeline-trigger: / cover", "none / cover")]
    [InlineData("timeline-trigger-active-range", "timeline-trigger-active-range: cover auto", "cover auto")]
    [InlineData("timeline-trigger-active-range", "timeline-trigger-active-range: auto 100%", "auto 100%")]
    public void TextIsValid(string shorthand, string style, string expected)
    {
        Assert.Equal(expected, FindValue(style, shorthand));
        if (expected.Length > 0)
        {
            Assert.Equal(expected, FindValue($"{shorthand}: {expected}", shorthand));
        }
    }

    [Theory]
    [InlineData("border", "border: 1px solid red; border-left-width: 2px")]
    [InlineData("border-block", "border-top: 1px solid red")]
    [InlineData("font", "font-kerning: none")]
    [InlineData("font", "font-stretch: 80%")]
    [InlineData("font-variant", "font-variant: none; font-variant-caps: small-caps")]
    [InlineData("animation", "animation: a 1s; animation-timeline: scroll()")]
    [InlineData("rule", "column-rule: 1px solid red")]
    [InlineData("column-rule", "column-rule-width: 1px, 2px")]
    [InlineData("page-break-after", "break-after: recto")]
    [InlineData("all", "")]
    public void OtherValuesAreEmpty(string shorthand, string style)
    {
        Assert.Equal("", FindValue(style, shorthand));
    }

    [Fact]
    public void EveryShorthandHasValue()
    {
        for (var property = CssProperties.FirstShorthand; (int)property < CssProperties.Count; property++)
        {
            Assert.NotEqual("", FindValue("", CssProperties.GetName(property)));
        }
    }

    // Browsers do not report the computed values of these properties.
    [Theory]
    [InlineData("border-top-width", "border: 5px none", "0px")]
    [InlineData("border-inline-start-width", "border: 5px hidden", "0px")]
    [InlineData("border-left-width", "border: 5px solid", "5px")]
    [InlineData("line-height", "font: 20px/1.5 a", "30px")]
    [InlineData("line-height", "font: 20px/2 a", "40px")]
    [InlineData("line-height", "", "normal")]
    [InlineData("animation-duration", "", "0s")]
    [InlineData("animation-duration", "animation-timeline: scroll()", "auto")]
    [InlineData("caret-color", "color: red", "rgb(255, 0, 0)")]
    [InlineData("caret-color", "color: red; caret-color: blue", "rgb(0, 0, 255)")]
    [InlineData("font-family", "", "\"Times New Roman\"")]
    [InlineData("font-family", "font-family: a, serif", "a, serif")]
    [InlineData("-webkit-ruby-position", "ruby-position: under", "after")]
    [InlineData("-webkit-text-orientation", "", "vertical-right")]
    [InlineData("-webkit-text-combine", "text-combine-upright: all", "horizontal")]
    [InlineData("app-region", "app-region: drag", "drag")]
    [InlineData("-webkit-border-image", "border-image: linear-gradient(red, blue) 30", "linear-gradient(rgb(255, 0, 0), rgb(0, 0, 255)) 30 / 1 / 0 stretch")]
    public void SomeValuesAreNotComputedOnes(string property, string style, string expected)
    {
        Assert.Equal(expected, FindValue(style, property));
    }

    [Fact]
    public void DefaultFontIsOption()
    {
        Assert.Equal("16px Arial", FindValue("", "font", new DocumentStyleOptions { DefaultFontFamily = "Arial" }));
    }

    private static IEnumerable<string[]> ReadCases()
    {
        const int FieldCount = 3;
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "Shorthands.txt")))
        {
            var fields = line.Split('\t');
            if (fields.Length == FieldCount)
            {
                yield return fields;
            }
        }
    }

    // The value for an element that is not displayed, like in the file
    private static string FindValue(string style, string property, DocumentStyleOptions? options = null)
    {
        const string Markup = "<!DOCTYPE html><div style='display: none'><span id=a></span></div>";
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(Markup, TestContext.Current.CancellationToken).Document;
        var element = document.FindElementById("a")!;
        element.SetAttribute(HtmlAttribute.Style, style);
        using var styles = new DocumentStyles(document, options);
        return styles.GetValue(element, property);
    }
}
