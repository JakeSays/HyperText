using HyperText.Layout.Geometry;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class TextBoxTrimTests
{
    // The first documents show one rule for "text-box-trim" each, and the others are random.
    [Fact]
    public void TextBoxesAreLikeInChrome()
    {
        ElementPlaces.CheckFile("TextBoxTrims.txt");
    }

    // The lines have a height of 40 pixels, and the letters one of 16 pixels above the baseline and
    // 4 below.
    [Theory]
    [InlineData("none", 80)]
    [InlineData("trim-start", 70)]
    [InlineData("trim-end", 70)]
    [InlineData("trim-both", 60)]
    [InlineData("trim-both cap alphabetic", 56)]
    [InlineData("trim-end text alphabetic", 66)]
    public void TrimmedSpaceDoesNotCount(string value, int expected)
    {
        using var page = new UpdatedPage("<p id=x>one<br>two</p>", $"p {{ font-size: 20px; line-height: 40px; text-box: {value} }}");
        Assert.Equal(LayoutUnit.FromPixels(expected), page.GetBox("x").LastResult!.Box.Size.Height);
    }
}
