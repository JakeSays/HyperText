using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// Backgrounds that are only visible in the place of the border, or in the text
public sealed class BackgroundClipTests
{
    private const string BorderArea = "background: lime; background-clip: border-area; ";
    private const string Text = "background: lime; background-clip: text; color: transparent; ";

    // The line below the letters covers the second row of squares.
    private const string ThickLine = "text-decoration: underline 10px; text-underline-offset: 6px; ";

    [Theory]
    [InlineData("border: 10px solid transparent; width: 30px; height: 30px", "ggggg-", "g---g-", "g---g-")]
    [InlineData("border: 10px groove transparent; border-width: 10px 0 10px 20px; width: 30px; height: 30px", "ggggg-", "gg----", "gg----")]
    [InlineData("border: 30px double transparent; width: 20px; height: 20px", "gggggggg-", "g------g-", "g-gggg-g-")]
    [InlineData("border: 10px solid blue; border-left-color: transparent; width: 30px; height: 30px", "bbbbb-", "g---b-", "g---b-")]
    [InlineData("width: 30px; height: 30px", "---", "---", "---")]
    [InlineData("border: 10px solid transparent; width: 30px; height: 30px; background-image: linear-gradient(red, red); background-clip: border-area", "rrrrr-", "r---r-", "r---r-")]
    public void BordersShowTheBackground(string style, string firstRow, string secondRow, string thirdRow)
    {
        using var page = new DrawnPage($"<div style='{BorderArea}{style}'></div>");
        Assert.Equal(firstRow, page.DescribeRow(0, firstRow.Length));
        Assert.Equal(secondRow, page.DescribeRow(1, secondRow.Length));
        Assert.Equal(thirdRow, page.DescribeRow(2, thirdRow.Length));
    }

    [Theory]
    [InlineData(Text, "ggg--")]
    [InlineData("background: lime; background-clip: border-area text; color: transparent; border-right: 10px solid transparent; ", "ggg-g")]
    public void TextIncludesItsLines(string style, string expected)
    {
        using var page = new DrawnPage($"<div style='{style}{ThickLine}width: 40px; height: 20px'>MMMM</div>");
        Assert.Equal(expected, page.DescribeRow(1, expected.Length));
    }

    // The background of a row is visible in the text of its cells.
    [Fact]
    public void RowsUseTheTextOfTheirCells()
    {
        const string Cell = $"<td style='{ThickLine}padding: 0; width: 50px; height: 20px; vertical-align: top'>MMMM";
        using var page = new DrawnPage($"<table style='border-spacing: 0'><tr style='{Text}'>{Cell}{Cell}</table>");
        Assert.Equal("ggg--ggg--", page.DescribeRow(1, 10));
    }

    // The background of the document covers the whole page.
    [Theory]
    [InlineData("html { background: lime; background-clip: text }")]
    [InlineData("html { background: lime; background-clip: border-area; border: 10px solid transparent }")]
    [InlineData("body { background: lime; background-clip: border-area }")]
    public void DocumentsIgnoreTheProperty(string style)
    {
        using var page = new DrawnPage($"<style>{style}</style>");
        Assert.Equal("ggg", page.DescribeRow(0, 3));
        Assert.Equal("ggg", page.DescribeRow(5, 3));
    }
}
