using System.Linq;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Text;

// Lines at texts with the property "text-decoration-inset". A text consists of tabs with a width of
// 10 pixels, and a thick red line goes through it. The character "|" stands for a tab.
public sealed class DecorationInsetTests
{
    private const string Style =
        """
        <style>
        div { white-space: pre; tab-size: 10px }
        u { text-decoration: line-through 10px red }
        i { display: inline-block; width: 10px; height: 10px }
        </style>
        """;

    [Theory]
    [InlineData("0px", "rrrrrr--")]
    [InlineData("10px", "-rrrr---")]
    [InlineData("10px 20px", "-rrr----")]
    [InlineData("0px -10px", "rrrrrrr-")]
    [InlineData("50% 0px", "---rrr--")]
    [InlineData("calc(50% - 20px)", "-rrrr---")]
    [InlineData("40px", "--------")]
    public void InsetShortensLine(string inset, string expected)
    {
        Assert.Equal(expected, FindRows($"<u style='text-decoration-inset: {inset}'>||||||</u>"));
    }

    // The ends belong to the element, and not to each of its texts.
    [Theory]
    [InlineData("<u style='text-decoration-inset: 10px'>||<b>||</b>||</u>", "-rrrr---")]
    [InlineData("<u style='text-decoration-inset: 30px 0px'>||<b>||</b>||</u>", "---rrr--")]
    [InlineData("<u style='text-decoration-inset: 10px'>|||<i></i>|||</u>", "-r---r--")]
    public void TextsShareLine(string markup, string expected)
    {
        Assert.Equal(expected, FindRows(markup));
    }

    [Theory]
    [InlineData("10px", "-rrr---- rrr-----")]
    [InlineData("50px 0px", "-------- -rrr----")]
    [InlineData("0px 50%", "rrrr---- --------")]
    [InlineData("10px; box-decoration-break: clone", "-rr----- -rr-----")]
    [InlineData("25% 0px; box-decoration-break: clone", "-rrr---- -rrr----")]
    public void LineContinuesInNextLine(string inset, string expected)
    {
        Assert.Equal(expected, FindRows($"<u style='text-decoration-inset: {inset}'>||||\n||||</u>", 2));
    }

    [Fact]
    public void StartIsOnTheRightInHebrewText()
    {
        Assert.Equal("rrrrrr--", FindRows("<u style='text-decoration-inset: 0px'>||||||</u>", 1, "width: 60px; direction: rtl"));
        Assert.Equal("rrrr----", FindRows("<u style='text-decoration-inset: 20px 0px'>||||||</u>", 1, "width: 60px; direction: rtl"));
    }

    [Fact]
    public void LineOfOuterElementKeepsItsEnds()
    {
        Assert.Equal("-rrrr---", FindRows("<u style='text-decoration-inset: 10px'>||<u style='text-decoration: none; text-decoration-inset: 0px'>||||</u></u>"));
    }

    [Fact]
    public void TextInImageHasInset()
    {
        const string Decoration = "text-decoration: line-through 10px; text-decoration-inset: 10px";

        // Each digit has a width of nearly 10 pixels.
        const string Text = "<tspan style='fill: transparent; letter-spacing: 4.44px'>00<tspan>00</tspan>00</tspan>";
        const string Image = $"<svg width='100' height='10' style='display: block'><text y='9' style='fill: red; {Decoration}'>{Text}</text></svg>";

        Assert.Equal("-rrrr---", FindRows(Image));
    }

    private static string FindRows(string markup, int count = 1, string style = "")
    {
        const int ColumnCount = 8;
        using var page = new DrawnPage($"{Style}<div style='{style}'>{markup.Replace('|', '\t')}</div>");
        return string.Join(' ', Enumerable.Range(0, count).Select(row => page.DescribeRow(row, ColumnCount)));
    }
}
