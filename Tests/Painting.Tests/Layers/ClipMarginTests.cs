using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// Boxes that cut off their content at some distance, with the property "overflow-clip-margin". The
// area inside of the padding starts at number 3 and has a width of 40 pixels, and its content is a
// wide blue box. Its border is not visible, and the padding has a width of 10 pixels.
public sealed class ClipMarginTests
{
    [Theory]
    [InlineData("overflow: clip", "--bbbbbb----")]
    [InlineData("overflow: clip; overflow-clip-margin: 10px", "-bbbbbbbb---")]
    [InlineData("overflow: clip; overflow-clip-margin: 20px", "bbbbbbbbbb--")]
    [InlineData("overflow: clip; overflow-clip-margin: content-box", "---bbbb-----")]
    [InlineData("overflow: clip; overflow-clip-margin: border-box", "-bbbbbbbb---")]
    [InlineData("overflow: clip; overflow-clip-margin: content-box 20px", "-bbbbbbbb---")]
    [InlineData("contain: paint; overflow-clip-margin: 10px", "-bbbbbbbb---")]
    [InlineData("overflow: hidden; overflow-clip-margin: 10px", "--bbbbbb----")]
    [InlineData("overflow-x: clip; overflow-clip-margin: 10px", "--bbbbbb----")]
    [InlineData("overflow-clip-margin: 10px", "bbbbbbbbbbbb")]
    public void ContentIsVisibleInMargin(string style, string expected)
    {
        const string Box = "margin-left: 10px; width: 40px; height: 10px; border: solid transparent; border-width: 0 10px; padding: 0 10px";
        const string Content = "<p style='margin: 0 -50px; height: 10px; background: blue'></p>";
        using var page = new DrawnPage($"<div style='{Box}; {style}'>{Content}</div>");

        Assert.Equal(expected, page.DescribeRow(0, 12));
    }

    // Usually, a picture ends at the inside of the padding, but a page can change this.
    [Theory]
    [InlineData("", "--bb------")]
    [InlineData("overflow-clip-margin: 10px", "-bbbb-----")]
    [InlineData("overflow-clip-margin: content-box 10px", "-bbbb-----")]
    [InlineData("overflow: visible", "bbbbbb----")]
    public void PictureIsLargerThanBox(string style, string expected)
    {
        const string Picture = "data:image/svg+xml,<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"60\" height=\"10\"><rect width=\"60\" height=\"10\" fill=\"blue\"/></svg>";
        using var page = new DrawnPage($"<img style='display: block; margin-left: 20px; width: 20px; height: 10px; object-fit: none; {style}' src='{Picture}'>");

        Assert.Equal(expected, page.DescribeRow(0, 10));
    }

    [Fact]
    public void ShapesAreVisibleInMargin()
    {
        const string Shapes = "<rect x='-50' width='200' height='10' fill='blue'/>";
        using var page = new DrawnPage($"<svg width='20' height='10' style='display: block; margin-left: 30px; overflow-clip-margin: 10px'>{Shapes}</svg>");

        Assert.Equal("--bbbb----", page.DescribeRow(0, 10));
    }
}
