using System.Numerics;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Effects;

// Masks and lines of the shapes in SVG images
public sealed class ShapeEffectTests
{
    // The middle of the mask is empty, and its border has a width of 10 pixels.
    private const string Mask = "data:image/svg+xml,"
        + "%3Csvg xmlns='http://www.w3.org/2000/svg' width='30' height='30'%3E"
        + "%3Cpath d='M0 0H30V30H0zM10 10V20H20V10z' /%3E%3C/svg%3E";

    [Theory]
    [InlineData("-webkit-mask-box-image: url({0}) 10", "gg", "g-")]
    [InlineData("-webkit-mask-box-image: url({0}) 10 / 10px", "gg", "g-")]
    [InlineData("-webkit-mask-box-image: none", "gg", "gg")]
    public void MaskBorderCoversShape(string style, string firstRow, string secondRow)
    {
        var usedStyle = style.Replace("{0}", $"&quot;{Mask}&quot;");
        using var page = new DrawnPage($"""
            <svg width=100 height=100 style="display: block"><rect width=60 height=60 fill="#0f0" style="{usedStyle}" /></svg>
            """);

        Assert.Equal(firstRow, page.DescribeRow(0, 2));
        Assert.Equal(secondRow, page.DescribeRow(1, 2));
    }

    [Theory]
    [InlineData("<clipPath id=c transform='translate(20 0)'><rect width=20 height=10 /></clipPath>", "--bb--")]
    [InlineData("<clipPath id=c transform='translate(20 0)' clipPathUnits=objectBoundingBox><rect width=.5 height=1 /></clipPath>", "--bbb-")]
    // A movement at the end of a path does not change its area.
    [InlineData("<clipPath id=c><path d='M20 0h10v10h-10zM0 0' /><rect width=10 height=10 /></clipPath>", "b-b---")]
    public void ClipPathHasAreaOfItsShapes(string clipPath, string expected)
    {
        using var page = new DrawnPage($"""
            <svg width=0 height=0 style="position: absolute">{clipPath}</svg>
            <div style="width: 60px; height: 10px; background: blue; clip-path: url(#c)"></div>
            """);

        Assert.Equal(expected, page.DescribeRow(0, 6));
    }

    // The first line decides about the area for all lines of an inline element.
    [Fact]
    public void ClipPathOfInlineElementHasAreaOfFirstLine()
    {
        const string Style = "display: inline-block; width: 30px; height: 10px";
        using var page = new DrawnPage($"""
            <div id=x style="width: 40px"><span style="background: blue; clip-path: inset(0)"><i id=y style="{Style}"></i> <i style="{Style}"></i></span></div>
            """);

        Assert.Equal("bbb---", page.DescribeRow(0, 6));
        Assert.Equal("------", page.DescribeRow(1, 6));
        Assert.Equal(page.GetElement("y"), PageHitTester.Find(page.Page, new Vector2(2, 9)).Element);
        Assert.Equal(page.GetElement("x"), PageHitTester.Find(page.Page, new Vector2(2, 20)).Element);
    }

    // The corners of the margin are sharper than those of a line at the same distance from the
    // border.
    [Fact]
    public void MarginBoxHasSharperCorners()
    {
        using var page = new DrawnPage("""
            <div style="float: left; width: 20px; height: 20px; margin: 20px; border-radius: 4px; outline: 40px solid blue; clip-path: margin-box"></div>
            """);

        Assert.Equal("bb", page.DescribeRow(0, 2));
        Assert.Equal("#ffffff", page.FindColor(1, 1));
        Assert.Equal("#ffffff", page.FindColor(61, 30));
    }

    // The mask covers the content outside of its box as well.
    [Theory]
    [InlineData("no-clip", "bbbbb---")]
    [InlineData("border-box", "bb------")]
    public void MaskCoversContentOutsideOfBox(string clip, string expected)
    {
        using var page = new DrawnPage($"""
            <div style="position: relative; width: 20px; height: 10px; border-radius: 5px; mask-image: linear-gradient(black, black); mask-clip: {clip}">
              <div style="position: absolute; top: 0; left: 0; width: 50px; height: 10px; background: blue"></div>
            </div>
            """);

        Assert.Equal(expected, page.DescribeRow(0, 8));
    }

    // The file is ten times wider than high, but the line has the same width on all sides.
    [Fact]
    public void FixedLineIsNotDistorted()
    {
        const string File = "data:image/svg+xml,"
            + "%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 10 10' preserveAspectRatio='none'%3E"
            + "%3Crect width='10' height='10' fill='none' stroke='%230f0' stroke-width='20' vector-effect='non-scaling-stroke' /%3E%3C/svg%3E";
        using var page = new DrawnPage($"""
            <svg width=200 height=100 style="display: block"><image width=200 height=50 preserveAspectRatio=none href="{File}" /></svg>
            """);

        Assert.Equal("g------------------g", page.DescribeRow(2, 20));
        Assert.Equal("gggggggggggggggggggg", page.DescribeRow(0, 20));
        Assert.Equal("g------------------g", page.DescribeRow(1, 20));
    }
}
