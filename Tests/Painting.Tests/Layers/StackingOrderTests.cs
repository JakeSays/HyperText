using HyperText.Layout.Scrolling;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// The order in which boxes cover each other
public sealed class StackingOrderTests
{
    // The body is above the border of the root element, although its index is negative.
    [Fact]
    public void RootElementContainsLayersBelow()
    {
        const string Style = "html { width: 0; border: 10px solid red } body { border: 10px solid lime; margin: -10px; position: relative; z-index: -1 }";
        using var page = new DrawnPage($"<style>{Style}</style>");
        Assert.Equal("gg-", page.DescribeRow(1, 3));
    }

    [Fact]
    public void AbsoluteBoxIgnoresOrder()
    {
        const string Markup = "<style>i { position: absolute; width: 20px; height: 10px }</style>"
            + "<div style='display: flex'><i style='order: 10; background: red'></i><i style='order: 5; background: lime'></i></div>";
        using var page = new DrawnPage(Markup);
        Assert.Equal("gg", page.DescribeRow(0, 2));
    }

    [Theory]
    [InlineData("opacity", "gg")]
    [InlineData("filter", "gg")]
    [InlineData("transform", "rr")]
    public void InlineElementCanBecomeGroup(string willChange, string expected)
    {
        var markup = "<style>i { position: absolute; left: 0; top: 0; width: 20px; height: 10px }</style>"
            + $"<i style='background: lime; z-index: 1'></i><span style='will-change: {willChange}'><i style='background: red; z-index: 3'></i></span>";
        using var page = new DrawnPage(markup);
        Assert.Equal(expected, page.DescribeRow(0, 2));
    }

    // The blue box is a group of its own in the first absolute box, and the second one covers both.
    [Theory]
    [InlineData("filter: blur(0.1px)")]
    [InlineData("opacity: 0.99")]
    [InlineData("position: relative")]
    public void LaterBoxCoversGroupInEarlierBox(string style)
    {
        const string Style = "<style>i { position: absolute; left: 0; top: 0; width: 20px; height: 20px } b { display: block; height: 20px; background: blue }</style>";
        using var page = new DrawnPage($"{Style}<i style='overflow: hidden'><b style='{style}'></b></i><i style='background: lime'></i>");
        Assert.Equal("gg-", page.DescribeRow(1, 3));
    }

    // The element with the index is not in any line, because its only child is absolute.
    [Theory]
    [InlineData("position: relative; z-index: 2", "gg")]
    [InlineData("position: relative; z-index: 0", "rr")]
    [InlineData("opacity: 0", "rr")]
    public void EmptyInlineElementIsGroup(string style, string expected)
    {
        var markup = "<style>i { position: absolute; left: 0; top: 0; width: 20px; height: 10px }</style>"
            + $"<div><span style='{style}'><i style='background: lime'></i></span></div><i style='background: red; z-index: 1'></i>";
        using var page = new DrawnPage(markup);
        Assert.Equal(expected, page.DescribeRow(0, 2));
    }

    // The background of the first line covers the red block after it, and another moved element is
    // above all lines.
    [Theory]
    [InlineData("position: relative", "gr-")]
    [InlineData("position: relative; z-index: 1", "gr-")]
    [InlineData("filter: opacity(1)", "gr-")]
    public void LinesOfElementCoverTheirBlocks(string style, string expected)
    {
        const string Block = "<b style='display: block; width: 20px; height: 20px; background: red'></b>";
        const string FirstLine = "<i style='display: inline-block; width: 10px'></i>";
        using var page = new DrawnPage($"<span style='{style}; padding-bottom: 20px; background: lime'>{FirstLine}{Block}</span>");
        Assert.Equal(expected, page.DescribeRow(1, 3));
    }

    [Fact]
    public void ChildIsAboveAllLinesOfElement()
    {
        const string Child = "<i style='position: relative; padding: 0 10px 20px 0; background: blue'></i>";
        using var page = new DrawnPage($"<span style='position: relative; padding-bottom: 20px; background: lime'>{Child}<br>&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;</span>");
        Assert.Equal("bg", page.DescribeRow(1, 2));
    }

    // The colors of two lines only mix with the page, and not with each other.
    [Fact]
    public void LinesOfElementBecomeTransparentTogether()
    {
        const string Line = "&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;";
        using var page = new DrawnPage($"<span style='opacity: 0.5; padding: 10px 0; background: black'>{Line}<br>{Line}</span>");
        Assert.Equal(page.FindColor(5, 26), page.FindColor(5, 15));
    }

    [Fact]
    public void HiddenTableHidesSharedBorders()
    {
        const string Markup = "<table style='border: 10px solid red; border-collapse: collapse; visibility: hidden'><td style='width: 20px; height: 20px'></table>";
        using var page = new DrawnPage(Markup);
        Assert.Equal("---", page.DescribeRow(0, 3));
    }

    // The table shares its borders, so half of each border is outside of the cell.
    [Fact]
    public void InnerShadowStartsAtSharedBorder()
    {
        const string Style = "border: 20px solid blue; box-shadow: inset 60px 0 lime; background: red; width: 40px; height: 40px; padding: 0";
        using var page = new DrawnPage($"<table style='border-collapse: collapse'><td style='{Style}'></table>");
        Assert.Equal("bbggggbb", page.DescribeRow(4, 8));
    }

    // The lines at the corner of a box with a variable size are above everything in it.
    [Fact]
    public void ResizerIsAboveOtherLayers()
    {
        const string Child = "<p style='margin: 0; width: 100%; height: 100%; background: lime; will-change: transform'></p>";
        using var page = new DrawnPage($"<div style='width: 40px; height: 40px; overflow: auto; resize: both'>{Child}</div>", ScrollbarKind.Standard);
        var hasLine = false;
        for (var i = 26; i < 40; i++)
        {
            hasLine |= page.FindColor(i, 36) != page.FindColor(10, 10);
        }

        Assert.True(hasLine);
    }

    // The background of the body fills the page, so the shadow must end at the edge of the box.
    [Fact]
    public void ShadowEndsAtTransparentBody()
    {
        using var page = new DrawnPage("<style>body { margin: 20px; height: 20px; width: 20px; background: lime; box-shadow: 0 0 0 10px red }</style>");
        Assert.Equal("grggr", page.DescribeRow(2, 5));
        Assert.Equal(page.FindColor(30, 30), page.FindColor(20, 20));
    }
}
