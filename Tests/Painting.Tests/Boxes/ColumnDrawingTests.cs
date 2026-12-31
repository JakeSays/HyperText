using Xunit;

namespace HyperText.Painting.Tests.Boxes;

// Elements with parts in several columns. The columns are 50 pixels wide and 50 pixels high, and
// directly beside each other.
public sealed class ColumnDrawingTests
{
    private const string Columns = "columns: 3; column-gap: 0; column-fill: auto; width: 150px; height: 50px; ";

    // Each rule is in the middle of a gap between two columns with content.
    [Fact]
    public void RulesAreBetweenColumns()
    {
        const string Style = "columns: 3; column-gap: 10px; column-fill: auto; width: 170px; height: 50px; column-rule: 10px solid red";
        using var page = new DrawnPage($"<div style='{Style}'><div style='height: 90px; background: blue'></div></div>");
        Assert.Equal("bbbbbrbbbbb------", page.DescribeRow(0, 17));
        Assert.Equal("bbbbbr-----------", page.DescribeRow(4, 17));
    }

    // Content of one part must not be visible above or below this part.
    [Fact]
    public void EveryPartCutsOffItsContent()
    {
        const string Content = "<div style='height: 60px'></div><div style='margin-top: -30px; height: 20px; background: red'></div>"
            + "<div style='height: 100px; background: blue'></div>";
        using var page = new DrawnPage($"<div style='padding-top: 50px'><div style='{Columns}'><div style='overflow: clip; height: 70px'>{Content}</div></div></div>");
        Assert.Equal("---------------", page.DescribeRow(3, 15));
        Assert.Equal("-----bbbbb-----", page.DescribeRow(5, 15));
        Assert.Equal("-----bbbbb-----", page.DescribeRow(6, 15));
        Assert.Equal("---------------", page.DescribeRow(7, 15));
    }

    // An absolute box can need more columns than its container. A clip or a transform of the
    // container also counts there.
    [Theory]
    [InlineData("overflow: clip", "bbbbbbbbbb-----")]
    [InlineData("overflow-y: clip", "bbbbbbbbbb-----")]
    [InlineData("transform: translateY(0)", "bbbbbbbbbbbbbbb")]
    [InlineData("", "bbbbbbbbbbbbbbb")]
    public void EndedContainerAffectsAbsoluteBox(string style, string expected)
    {
        const string Box = "<div style='position: absolute; width: 50px; height: 150px; background: blue'></div>";
        using var page = new DrawnPage($"<div style='{Columns}'><div style='position: relative; height: 100px; {style}'>{Box}</div></div>");
        Assert.Equal(expected, page.DescribeRow(2, 15));
    }

    // The background continues where that of the last part ended. The caption above the table does
    // not count.
    [Fact]
    public void BackgroundOfTableContinues()
    {
        const string Background = "background: repeating-linear-gradient(red, red 20px, blue 20px, blue 40px)";
        const string Table = $"<table style='width: 100%; border-spacing: 0; {Background}'><caption style='height: 20px'></caption><td style='padding: 0; height: 80px'></table>";
        using var page = new DrawnPage($"<div style='{Columns}'>{Table}</div>");
        Assert.Equal("-----bbbbb-----", page.DescribeRow(0, 15));
        Assert.Equal("-----rrrrr-----", page.DescribeRow(1, 15));
        Assert.Equal("rrrrrrrrrr-----", page.DescribeRow(2, 15));
        Assert.Equal("bbbbbbbbbb-----", page.DescribeRow(4, 15));
    }

    // The parts of tables with cells cannot cut off anything, but a caption can.
    [Theory]
    [InlineData("overflow: hidden")]
    [InlineData("contain: paint")]
    public void CaptionCutsOffItsContent(string style)
    {
        const string Content = "<div style='height: 60px; background: red'></div>";
        using var page = new DrawnPage($"<table style='width: 50px; border-spacing: 0'><caption style='height: 20px; max-height: 20px; {style}'>{Content}</caption></table>");
        Assert.Equal("rrrrr--", page.DescribeRow(1, 7));
        Assert.Equal("-------", page.DescribeRow(2, 7));
    }

    // The boxes belong to the element, so they are above all of its lines, and not only above the
    // first one.
    [Fact]
    public void InnerBoxesAreAboveAllLines()
    {
        const string Box = "<div style='position: absolute; left: 20px; top: 20px; width: 20px; height: 20px; background: blue'></div>";
        using var page = new DrawnPage($"<span style='opacity: 0.9'>{Box}<div style='width: 60px; height: 60px; background: red'></div>text</span>");
        Assert.Equal("rrbbrr", page.DescribeRow(2, 6));
    }
}
