using System;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

public sealed class FirstLineDrawingTests
{
    // The background is behind the letters of the first line, and not in the space that the height
    // of the line adds above and below them.
    [Fact]
    public void BackgroundIsOnlyBehindLetters()
    {
        const string Style = "p { margin: 0; line-height: 50px } p::first-line { background: blue; color: blue } b { display: inline-block; width: 60px }";
        using var page = new DrawnPage($"<style>{Style}</style><p><b></b><br><b></b></p>");
        Assert.Equal("--------", page.DescribeRow(0, 8));
        Assert.Equal("bbbbbb--", page.DescribeRow(2, 8));
        Assert.Equal("--------", page.DescribeRow(4, 8));
        Assert.Equal("--------", page.DescribeRow(7, 8));
    }

    // An element in the first line has its own background above that of the line.
    [Fact]
    public void ElementCoversBackgroundOfLine()
    {
        const string Style = "p { margin: 0 } p::first-line { background: blue } b { display: inline-block; width: 20px; height: 30px }";
        using var page = new DrawnPage($"<style>{Style}</style><p style='font-size: 30px; line-height: 30px'><b></b><b style='background: red'></b><b></b></p>");
        Assert.Equal("bbrrbb--", page.DescribeRow(1, 8));
    }

    // Only the padding defines the size, because "width" and "height" do not have an effect on a
    // letter.
    [Fact]
    public void FloatingLetterHasItsOwnBox()
    {
        const string Style = "p { margin: 0; color: white } "
            + "p::first-letter { float: left; width: 90px; height: 90px; padding: 15px 20px; font-size: 0; line-height: 0; background: red }";
        using var page = new DrawnPage($"<style>{Style}</style><p>text</p>");
        Assert.Equal("rrrr--", page.DescribeRow(0, 6));
        Assert.Equal("rrrr--", page.DescribeRow(2, 6));
        Assert.Equal("------", page.DescribeRow(3, 6));
    }

    // The background of a trimmed element is smaller, but the lines at its text stay where they
    // are.
    [Fact]
    public void TrimmedBoxKeepsUnderline()
    {
        const string Style = "p { margin: 0; font: 40px/60px sans-serif; color: transparent } span { text-decoration: underline 10px blue }";
        using var usual = new DrawnPage($"<style>{Style}</style><p><span>HHHH</span></p>");
        using var trimmed = new DrawnPage($"<style>{Style} span {{ text-box: trim-both cap alphabetic }}</style><p><span>HHHH</span></p>");
        const int RowCount = 7;
        var hasUnderline = false;
        for (var i = 0; i < RowCount; i++)
        {
            var row = usual.DescribeRow(i, 8);
            hasUnderline |= row.Contains('b', StringComparison.Ordinal);
            Assert.Equal(row, trimmed.DescribeRow(i, 8));
        }

        Assert.True(hasUnderline);
    }
}
