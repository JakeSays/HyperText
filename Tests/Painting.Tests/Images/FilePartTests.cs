using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// Addresses that select a part of an SVG file
public sealed class FilePartTests
{
    private const string Address = "https://example.com/parts.svg";

    // The quarters are red, green, blue and empty. The view box of the whole file has twice the size of a quarter.
    private const string Squares = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 20 20">
            <view id="green" viewBox="10 0 10 10" />
            <view id="wide" viewBox="0 0 20 10" preserveAspectRatio="none" />
            <view id="wrong" viewBox="0 0 -10 10" />
            <rect id="red" width="10" height="10" fill="#f00" />
            <rect x="10" width="10" height="10" fill="#0f0" />
            <rect y="10" width="10" height="10" fill="#00f" />
        </svg>
        """;

    private const string Icons = """
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10">
            <style>g { display: none } g:target { display: inline }</style>
            <g id="a"><rect width="10" height="10" fill="#f00" /></g>
            <g id="b"><rect width="10" height="10" fill="#0f0" /></g>
        </svg>
        """;

    // The image has 20 × 20 pixels, and each character stands for 10 of them. The first two are at the top, the others at the bottom.
    [Theory]
    [InlineData("", "rgb-")]
    [InlineData("#missing", "rgb-")]
    [InlineData("#red", "rgb-")]
    [InlineData("#green", "gggg")]
    [InlineData("#wide", "rgrg")]
    [InlineData("#wrong", "rgb-")]
    [InlineData("#svgView(viewBox(10,0,10,10))", "gggg")]
    [InlineData("#svgView(viewBox(10%200%2010%2010))", "gggg")]
    [InlineData("#svgView(viewBox(0,10,10,10)%3Bviewtarget(x))", "rgb-")]
    [InlineData("#svgView(viewBox(0,10,10,10)%3BviewTarget(x))&t=0", "bbbb")]
    [InlineData("#svgView(transform(scale(2)))", "rrrr")]
    [InlineData("#svgView(transform(translate(-10)))", "g---")]
    [InlineData("#svgView(viewBox(0,0,20,10);preserveAspectRatio(none))", "rgrg")]
    [InlineData("#svgView(viewBox(0,0,0,0))", "----")]
    [InlineData("#svgView(viewBox(0,0,10))", "rgb-")]
    [InlineData("#svgView(viewBox(10,0,10,10)", "rgb-")]
    public void AddressSelectsPart(string fragment, string expected)
    {
        using var page = CreatePage($"<img src='{Address}{fragment}' style='display: block; width: 20px; height: 20px'>", Squares);

        Assert.Equal(expected, page.DescribeRow(0, 2) + page.DescribeRow(1, 2));
    }

    // The same file can appear with several parts, and in any order.
    [Fact]
    public void TargetIsVisible()
    {
        const string Style = "<style>img, object { float: left; width: 10px; height: 10px }</style>";
        using var page = CreatePage(
            $"{Style}<img src='{Address}#a'><img src='{Address}#b'><img src='{Address}'><img src='{Address}#a'><object data='{Address}#b'></object>",
            Icons);

        Assert.Equal("rg-rg", page.DescribeRow(0, 5));
        Assert.Empty(page.Images.DequeueRequests());
    }

    [Theory]
    [InlineData("<div style='width: 20px; height: 10px; background: url({0}#a) 0 0 / 10px 10px'></div>", "rr")]
    [InlineData("<div style='width: 20px; height: 10px; background: #f00; mask: url({0}#b) 0 0 / 10px 10px no-repeat'></div>", "r-")]
    [InlineData("<svg width=20 height=10 style='display: block'><image href='{0}#b' width=10 height=10 /></svg>", "g-")]
    public void StylesAndShapesCanUseParts(string markup, string expected)
    {
        using var page = CreatePage(markup.Replace("{0}", Address), Icons);

        Assert.Equal(expected, page.DescribeRow(0, 2));
    }

    // The part decides about the ratio of the image.
    [Theory]
    [InlineData("", "rrgg", "bb--")]
    [InlineData("#wide", "rrgg", "----")]
    [InlineData("#green", "gggg", "gggg")]
    public void PartHasRatioOfItsOwn(string fragment, string firstRow, string lastRow)
    {
        using var page = CreatePage($"<img src='{Address}{fragment}' style='display: block; width: 40px'>", Squares);

        Assert.Equal(firstRow, page.DescribeRow(0, 4));
        Assert.Equal(lastRow, page.DescribeRow(3, 4));
    }

    private static DrawnPage CreatePage(string markup, string file)
    {
        var page = new DrawnPage(markup);
        page.AddFile(Address, file);
        return page;
    }
}
