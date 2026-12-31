using System.Linq;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Floats;

// Lines beside floating boxes with the property "shape-outside". Each line has a height of 10
// pixels and consists of a blue square.
public sealed class FloatShapeTests
{
    private const int RowCount = 7;
    private const string Square = "<i></i><br>";

    // The float is a square of 60 pixels, so all lines beside it would start at number 6 if it did
    // not have a shape.
    [Theory]
    [InlineData("none", "6666660")]
    [InlineData("polygon(0 0, 60px 0, 0 60px)", "6543210")]
    [InlineData("polygon(0 0, 60px 60px, 0 60px)", "1234560")]
    [InlineData("circle(30px at 0 30px)", "2333320")]
    [InlineData("ellipse(40px 30px at 0 30px)", "3444430")]
    [InlineData("inset(10px 20px 10px 0)", "0444400")]
    [InlineData("path(\"M 0 20 H 40 V 40 H 0 Z\")", "0044000")]
    [InlineData("shape(from 0 0, hline to 50%, vline to 50%, hline to 0, close)", "3330000")]
    [InlineData("linear-gradient(to right, black 50%, transparent 50%)", "3333330")]
    [InlineData("linear-gradient(to bottom, black 20px, transparent 20px)", "6600000")]
    public void LinesFollowShape(string shape, string expected)
    {
        Assert.Equal(expected, FindSquares($"float: left; shape-outside: {shape}"));
    }

    [Theory]
    [InlineData("polygon(60px 0, 60px 60px, 0 60px)", "8765439")]
    [InlineData("inset(10px 0 10px 40px)", "9777799")]
    public void LinesEndAtShapeOnTheRight(string shape, string expected)
    {
        Assert.Equal(expected, FindSquares($"float: right; shape-outside: {shape}", "text-align: right"));
    }

    [Theory]
    [InlineData("shape-outside: inset(20px); shape-margin: 10px", "0555500")]
    [InlineData("shape-outside: polygon(0 20px, 30px 20px, 30px 40px, 0 40px); shape-margin: 10px", "0444400")]
    [InlineData("shape-outside: path(\"M 0 20 H 30 V 40 H 0 Z\"); shape-margin: 10px", "0444400")]
    [InlineData("shape-outside: linear-gradient(to right, black 50%, transparent 50%); shape-margin: 10px", "4444440")]
    public void MarginEnlargesShape(string style, string expected)
    {
        Assert.Equal(expected, FindSquares($"float: left; {style}"));
    }

    // The shape relates to the margins of the box if nothing else is specified.
    [Theory]
    [InlineData("inset(0)", "6666660")]
    [InlineData("inset(0) margin-box", "6666660")]
    [InlineData("inset(0) border-box", "0555500")]
    [InlineData("inset(0) content-box", "0044000")]
    [InlineData("border-box", "0555500")]
    public void BoxDefinesPlaceOfShape(string shape, string expected)
    {
        const string Box = "box-sizing: border-box; width: 40px; height: 40px; margin: 10px; padding: 10px";
        Assert.Equal(expected, FindSquares($"float: left; {Box}; shape-outside: {shape}"));
    }

    [Fact]
    public void ThresholdSelectsPixels()
    {
        const string Image = "shape-outside: linear-gradient(to right, rgb(0 0 0 / 80%) 30px, rgb(0 0 0 / 40%) 30px)";
        Assert.Equal("6666660", FindSquares($"float: left; {Image}"));
        Assert.Equal("3333330", FindSquares($"float: left; {Image}; shape-image-threshold: 0.5"));
        Assert.Equal("0000000", FindSquares($"float: left; {Image}; shape-image-threshold: 0.9"));
    }

    // A line that is too wide moves down in small steps until the shape leaves enough room.
    [Fact]
    public void WideLineMovesDown()
    {
        const string Markup = "<b style='float: left; width: 60px; height: 60px; shape-outside: polygon(0 0, 60px 0, 0 60px)'></b><i style='width: 70px'></i>";
        using var page = new DrawnPage(CreateStyle("") + $"<div>{Markup}</div>");

        Assert.Equal("----------", page.DescribeRow(2, 10));
        Assert.Equal("---bbbbbbb", page.DescribeRow(3, 10));
    }

    // Other boxes stay outside of the whole box with its margins.
    [Fact]
    public void OtherFloatIgnoresShape()
    {
        const string First = "<b style='float: left; width: 60px; height: 60px; shape-outside: circle(10px)'></b>";
        using var page = new DrawnPage(CreateStyle("") + $"<div>{First}<i style='float: left'></i></div>");

        Assert.Equal("------b---", page.DescribeRow(0, 10));
    }

    // Lines run down, and the first one is on the right.
    [Fact]
    public void ShapeInVerticalText()
    {
        const string Box = "float: left; width: 60px; height: 60px; shape-outside: polygon(0 0, 60px 0, 60px 60px)";
        var squares = string.Concat(Enumerable.Repeat(Square, 3));
        using var page = new DrawnPage(CreateStyle("writing-mode: vertical-rl; height: 100px") + $"<div><b style='{Box}'></b>{squares}</div>");

        Assert.Equal("-------b--", page.DescribeRow(4, 10));
        Assert.Equal("--------b-", page.DescribeRow(5, 10));
        Assert.Equal("---------b", page.DescribeRow(6, 10));
    }

    private static string CreateStyle(string style)
    {
        return $"<style>div {{ width: 100px; {style} }} i {{ display: inline-block; width: 10px; height: 10px; vertical-align: top; background: blue; }}</style>";
    }

    // The number of the first blue square in each row
    private static string FindSquares(string box, string style = "")
    {
        const int ColumnCount = 10;
        var squares = string.Concat(Enumerable.Repeat(Square, RowCount));
        using var page = new DrawnPage(CreateStyle(style) + $"<div><b style='width: 60px; height: 60px; {box}'></b>{squares}</div>");
        return string.Concat(Enumerable.Range(0, RowCount).Select(row => page.DescribeRow(row, ColumnCount).IndexOf('b')));
    }
}
