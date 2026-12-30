using System.Numerics;
using HyperText.Painting.Pages;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// Boxes whose corners are not simply round, or whose border has a form of its own
public sealed class CornerShapeTests
{
    private const string Box = "box-sizing: border-box; background: lime; ";
    private const string Small = Box + "width: 60px; height: 60px; ";
    private const string Bordered = Small + "border: 10px solid blue; ";

    [Theory]
    [InlineData("round", 24, "-gggg-", "gggggg")]
    [InlineData("bevel", 24, "--gg--", "-gggg-")]
    [InlineData("scoop", 18, "--gg--", "-gggg-")]
    [InlineData("notch", 18, "--gg--", "--gg--")]
    [InlineData("square", 24, "gggggg", "gggggg")]
    [InlineData("superellipse(0)", 24, "--gg--", "-gggg-")]
    [InlineData("superellipse(-infinity)", 18, "--gg--", "--gg--")]
    [InlineData("notch square", 18, "--gggg", "--gggg")]
    // The shape does not have an effect if the radius is zero.
    [InlineData("notch", 0, "gggggg", "gggggg")]
    public void CornersCanHaveOtherForms(string shape, int radius, string firstRow, string secondRow)
    {
        using var page = new DrawnPage($"<div style='{Small}border-radius: {radius}px; corner-shape: {shape}'></div>");
        Assert.Equal(firstRow, page.DescribeRow(0, 6));
        Assert.Equal(secondRow, page.DescribeRow(1, 6));
        Assert.Equal("gggggg", page.DescribeRow(2, 6));
    }

    // The border has the same width around the corner as at the sides.
    [Theory]
    [InlineData("border-color: blue")]
    [InlineData("border-color: blue blue rgb(0, 0, 254) blue")]
    [InlineData("border-style: solid solid solid outset; border-left-color: rgb(0, 0, 200)")]
    public void BordersFollowTheCorners(string style)
    {
        using var page = new DrawnPage(
            $"<div style='{Box}width: 80px; height: 80px; border: 10px solid blue; border-radius: 20px; corner-shape: notch; {style}'></div>");
        Assert.Equal("--bbbb--", page.DescribeRow(0, 8));
        Assert.Equal("--bggb--", page.DescribeRow(1, 8));
        Assert.Equal("bbbggbbb", page.DescribeRow(2, 8));
        Assert.Equal("bggggggb", page.DescribeRow(3, 8));
        Assert.Equal("bbbggbbb", page.DescribeRow(5, 8));
        Assert.Equal("--bggb--", page.DescribeRow(6, 8));
    }

    [Fact]
    public void EachSideHasItsColor()
    {
        using var page = new DrawnPage(
            $"<div style='{Box}width: 80px; height: 80px; border: 10px solid; border-color: red lime blue; border-radius: 20px; corner-shape: notch'></div>");
        Assert.Equal("--rrrr--", page.DescribeRow(0, 8));
        Assert.Equal("--bbbb--", page.DescribeRow(7, 8));
        Assert.Equal('g', page.DescribeRow(3, 8)[0]);
    }

    // Opposite corners that would overlap each other become smaller by the same factor.
    [Fact]
    public void OppositeCornersDoNotOverlap()
    {
        using var page = new DrawnPage($"<div style='{Small}border-radius: 60px 0; corner-shape: notch'></div>");
        Assert.Equal("---ggg", page.DescribeRow(0, 6));
        Assert.Equal("ggg---", page.DescribeRow(5, 6));
    }

    [Theory]
    // A single shape is the middle of the line.
    [InlineData("border-shape: inset(10px)", "------", "-bbbb-", "-bggb-")]
    // Two shapes are the edges of the border, and its width does not matter.
    [InlineData("border-shape: inset(0) inset(10px)", "bbbbbb", "bbbbbb", "bbggbb")]
    [InlineData("border-shape: inset(0) border-box inset(20px) border-box; border-width: 1px", "bbbbbb", "bbbbbb", "bbggbb")]
    // The first side with a line decides about the color.
    [InlineData("border-shape: inset(15px) border-box; border-style: none solid solid solid; border-left-color: red", "------", "-rrrr-", "-rggr-")]
    [InlineData("border-shape: inset(10px); outline: 10px solid red", "rrrrrr", "rbbbbr", "rbggbr")]
    [InlineData("border-shape: inset(10px); box-shadow: 0 0 0 10px red", "rrrrrr", "rbbbbr", "rbggbr")]
    [InlineData("border-shape: inset(10px); background: linear-gradient(red, red)", "------", "-bbbb-", "-brrb-")]
    [InlineData(
        "border-shape: inset(10px); background: linear-gradient(red, red) border-area; border-color: transparent",
        "------",
        "-rrrr-",
        "-r--r-")]
    public void BordersCanHaveAnyForm(string style, string firstRow, string secondRow, string thirdRow)
    {
        using var page = new DrawnPage($"<div style='{Bordered}{style}'></div>");
        Assert.Equal(firstRow, page.DescribeRow(0, 6));
        Assert.Equal(secondRow, page.DescribeRow(1, 6));
        Assert.Equal(thirdRow, page.DescribeRow(2, 6));
    }

    [Theory]
    [InlineData("-brrb-", "border-shape: inset(10px)")]
    [InlineData("rrrrrr", "border-width: 0; border-radius: 18px; corner-shape: notch")]
    public void TheFormCutsTheContent(string thirdRow, string style)
    {
        const string Content = "<div style='width: 80px; height: 80px; background: red'></div>";
        using var page = new DrawnPage($"<div style='{Bordered}{style}; overflow: hidden'><div style='margin: -10px; padding: 0'>{Content}</div></div>");
        Assert.Equal(thirdRow, page.DescribeRow(2, 6));
        Assert.Equal('-', page.DescribeRow(0, 6)[0]);
    }

    [Theory]
    [InlineData(null, 5, 5, "border-radius: 20px; corner-shape: bevel")]
    [InlineData("box", 5, 5, "border-radius: 20px; corner-shape: square")]
    [InlineData(null, 5, 30, "border-shape: inset(10px)")]
    [InlineData("box", 15, 30, "border-shape: inset(10px)")]
    public void TheMouseGoesThroughMissingParts(string? expected, int left, int top, string style)
    {
        using var page = new DrawnPage($"<div id=box style='{Bordered}{style}'></div>");
        var id = PageHitTester.Find(page.Page, new Vector2(left, top)).Element?.Id;
        Assert.Equal(expected ?? "", id);
    }
}
