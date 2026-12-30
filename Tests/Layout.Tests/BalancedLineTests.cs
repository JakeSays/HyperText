using System.Linq;
using HyperText.Layout.Inline;
using Xunit;

namespace HyperText.Layout.Tests;

// The property "text-wrap" with the values "balance" and "pretty"
public sealed class BalancedLineTests
{
    // The first documents show one rule each, and the others are random.
    [Fact]
    public void BalancedLinesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("BalancedLines.txt", includesTexts: true);
    }

    // The width of each line in a block of 100 pixels, or ten letters
    [Theory]
    [InlineData("wrap", "aaaa bbb cc ddd eee ff", new[] { 80, 100, 20 })]
    [InlineData("balance", "aaaa bbb cc ddd eee ff", new[] { 80, 60, 60 })]
    [InlineData("pretty", "aaaa bbb cc ddd eee ff", new[] { 80, 60, 60 })]
    [InlineData("stable", "aaaa bbb cc ddd eee ff", new[] { 80, 100, 20 })]
    // The last line has several words, so there is not anything to improve
    [InlineData("pretty", "aaaa bbb cc ddd e f g", new[] { 80, 80, 30 })]
    // A single line stays as it is
    [InlineData("balance", "aaaa bbb", new[] { 80 })]
    // Seven lines are too many
    [InlineData("balance", "aaaaaaaa bbbbbbbb cccccccc dddddddd eeeeeeee fffff ggg h", new[] { 80, 80, 80, 80, 80, 90, 10 })]
    public void LinesHaveWidths(string wrap, string text, int[] expected)
    {
        using var page = new UpdatedPage($"<div id=x style=\"width: 100px; text-wrap: {wrap}\">{text}</div>");
        var widths = page.GetBox("x").LastResult!.Box.Lines
            .Where(static item => item.Kind is LineItemKind.Text)
            .Select(static item => item.Rect.Size.Width.ToInteger());
        Assert.Equal(expected, widths);
    }

    // A change at the end of a balanced text also has an influence on the lines before.
    [Theory]
    [InlineData("balance")]
    [InlineData("pretty")]
    public void ChangedTextIsLikeNewPage(string wrap)
    {
        const string Content = "one two three four five six seven <b>eight nine</b> ten";
        string[] newTexts = ["", "x", " a", " new words at the end", " and<br>even more words after a line break"];
        foreach (var newText in newTexts)
        {
            using var page = new UpdatedPage($"<div id=x style=\"width: 150px; text-wrap: {wrap}\">{Content}<span id=y></span></div>");
            page.GetElement("y").TextContent = newText;
            page.Update();
            page.Check();
            page.ChangeWidth(300);
            page.Check();
        }
    }
}
