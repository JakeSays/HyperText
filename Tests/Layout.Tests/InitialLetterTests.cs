using System.Linq;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class InitialLetterTests
{
    // The first documents show one rule for "initial-letter" each, and the others are random.
    [Fact]
    public void InitialLettersAreLikeInChrome()
    {
        ElementPlaces.CheckFile("InitialLetters.txt");
    }

    // The letter starts at the top of the first line and ends at the baseline of the last one
    // beside it. The capital letters of the test font have a height of 0.8, and the lines have a
    // height of 20 pixels.
    [Theory]
    [InlineData("1", 20)]
    [InlineData("2", 45)]
    [InlineData("3", 70)]
    [InlineData("3 2", 70)]
    [InlineData("3 raise", 70)]
    [InlineData("2.5", 57.5)]
    public void FontSizeFollowsFromLines(string value, float expected)
    {
        using var page = new UpdatedPage("<p id=x>xone two three</p>", $"p {{ font-size: 20px; line-height: 20px }} p::first-letter {{ initial-letter: {value} }}");
        var letter = page.GetBox("x").LastResult!.Box.Lines.First(static item => item.Kind is LineItemKind.Box).Box!;
        var text = letter.Lines.First(static item => item.Kind is LineItemKind.Text);
        Assert.Equal(expected, text.Style.Font.FontSize);
    }

    // Any number of lines is valid in a style sheet, but fonts have a largest size.
    [Fact]
    public void HugeLetterHasLimit()
    {
        using var page = new UpdatedPage("<p id=x>xone two three</p>", "p { font-size: 20px; line-height: 20px } p::first-letter { initial-letter: 1000000 }");
        Assert.True(page.GetBox("x").LastResult!.Box.Size.Height > LayoutUnit.Zero);
    }
}
