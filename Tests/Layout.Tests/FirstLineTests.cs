using System;
using HyperText.Layout.Text;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class FirstLineTests
{
    // The first documents show one rule for "::first-letter" or "::first-line" each, and the others
    // are random.
    [Fact]
    public void FirstLinesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("FirstLines.txt");
    }

    // Every character that belongs to the letter makes the text 10 pixels wider.
    [Theory]
    [InlineData("abc", 10)]
    [InlineData("\"abc", 20)]
    [InlineData("(\"a\")bc", 50)]
    [InlineData("a. b", 20)]
    [InlineData("a b", 10)]
    [InlineData("- a", 30)]
    [InlineData("  a", 10)]
    [InlineData("<b>a</b>bc", 10)]
    [InlineData("<b></b>abc", 10)]
    [InlineData("<i>(</i>abc", 10)]
    [InlineData("<div>abc</div>", 10)]
    [InlineData("<br>abc", 0)]
    [InlineData("<img>abc", 0)]
    [InlineData("()", 0)]
    [InlineData("", 0)]
    public void LetterIncludesPunctuation(string content, int expected)
    {
        const string StyleSheet = "#x { font: 10px Ahem; width: max-content } .large::first-letter { font-size: 20px }";
        var markup = $"<div id=x>{content}</div>";
        using var plainPage = new UpdatedPage(markup, StyleSheet);
        using var page = new UpdatedPage(markup.Replace("id=x", "id=x class=large", StringComparison.Ordinal), StyleSheet);
        var width = page.GetBox("x").LastResult!.Box.Size.Width - plainPage.GetBox("x").LastResult!.Box.Size.Width;
        Assert.Equal(expected, width.ToSingle());
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("ab", 1)]
    [InlineData("e\u0301a", 2)]
    [InlineData("\r\na", 2)]
    [InlineData("\U0001F468\u200D\U0001F469\u200D\U0001F467a", 8)]
    // Consonants with a connecting sign
    [InlineData("\u0915\u094D\u0937\u0915", 3)]
    [InlineData("\u0915\u094D\u0924\u094D\u0930\u093F\u0915", 6)]
    [InlineData("\u0915\u093C\u094D\u200D\u0937\u0915", 5)]
    // A consonant alone, a sign after a vowel, and a character that prevents the connection
    [InlineData("\u0915\u0937", 1)]
    [InlineData("\u0905\u094D\u0937", 2)]
    [InlineData("\u0915\u094D\u200C\u0937", 3)]
    // Tamil does not connect consonants.
    [InlineData("\u0B95\u0BCD\u0BB7", 2)]
    public void FindsLengthOfCharacter(string text, int expected)
    {
        Assert.Equal(expected, TextElements.FindLength(text.AsSpan()));
    }
}
