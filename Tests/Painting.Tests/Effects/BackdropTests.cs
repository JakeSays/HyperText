using System.Linq;
using HyperText.Painting.Display;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Effects;

// Boxes that change what is behind them, boxes with a reflection, and the order in which the parts
// of letters are drawn
public sealed class BackdropTests
{
    private const string Behind = "<div style='position: absolute; left: 0; top: 0; width: 60px; height: 60px; background: red'></div>";
    private const string Glass = "position: absolute; box-sizing: border-box; left: 10px; top: 10px; width: 40px; height: 40px; ";

    // The filter exchanges red and blue.
    private const string Swap = "<svg width=0 height=0 style='position: absolute'><filter id=swap x=0 y=0 width=1 height=1 color-interpolation-filters=sRGB>"
        + "<feColorMatrix values='0 0 1 0 0  0 1 0 0 0  1 0 0 0 0  0 0 0 1 0'/></filter></svg>";

    [Theory]
    [InlineData("", "rbbbbr", "rbbbbr")]
    [InlineData("border-radius: 20px", "rrbbrr", "rbbbbr")]
    [InlineData("border-radius: 11px; corner-shape: notch", "rrbbrr", "rbbbbr")]
    // The colors of the box are on top.
    [InlineData("border: 10px solid lime", "rggggr", "rgbbgr")]
    // A mask also hides the changed colors.
    [InlineData("mask: linear-gradient(black, black) 0 0 / 20px 10px no-repeat", "rbbrrr", "rrrrrr")]
    [InlineData("clip-path: inset(0 20px 0 0)", "rbbrrr", "rbbrrr")]
    public void AFilterChangesWhatIsBehindABox(string style, string secondRow, string thirdRow)
    {
        using var page = new DrawnPage($"{Swap}{Behind}<div style='{Glass}backdrop-filter: url(#swap); {style}'></div>");
        Assert.Equal("rrrrrr", page.DescribeRow(0, 6));
        Assert.Equal(secondRow, page.DescribeRow(1, 6));
        Assert.Equal(thirdRow, page.DescribeRow(2, 6));
    }

    // Everything outside of such an element does not count for the filter.
    [Theory]
    [InlineData("position: absolute", "rbbbbr")]
    [InlineData("position: absolute; isolation: isolate", "rbbbbr")]
    [InlineData("position: absolute; opacity: .999", "rrrrrr")]
    [InlineData("position: absolute; filter: invert(0)", "rrrrrr")]
    [InlineData("position: absolute; mix-blend-mode: lighten", "rrrrrr")]
    [InlineData("position: absolute; will-change: opacity", "rrrrrr")]
    [InlineData("position: absolute; width: 60px; height: 60px; clip-path: inset(0)", "rrrrrr")]
    [InlineData("position: absolute; width: 60px; height: 60px; backdrop-filter: invert(0)", "rrrrrr")]
    public void SomeElementsLimitABackdrop(string style, string row)
    {
        using var page = new DrawnPage($"{Swap}{Behind}<div style='left: 0; top: 0; {style}'><div style='{Glass}backdrop-filter: url(#swap)'></div></div>");
        Assert.Equal(row, page.DescribeRow(2, 6));
    }

    // Colors from outside of the box do not get into it, and the blur does not become transparent
    // at its edges.
    [Theory]
    [InlineData("5px")]
    [InlineData("50px")]
    [InlineData("500px")]
    public void ABlurOnlyUsesColorsInsideOfTheBox(string deviation)
    {
        using var page = new DrawnPage(
            $"<div style='position: absolute; left: 10px; top: 10px; width: 40px; height: 40px; background: blue; outline: 10px solid red'></div>"
                + $"<div style='{Glass}backdrop-filter: blur({deviation})'></div>");
        Assert.Equal("rrrrrr", page.DescribeRow(0, 6));
        Assert.Equal("rbbbbr", page.DescribeRow(1, 6));
        Assert.Equal("rbbbbr", page.DescribeRow(3, 6));
    }

    [Theory]
    [InlineData("below", "r-----", "b-----", "b-----", "r-----")]
    [InlineData("below 10px", "r-----", "b-----", "------", "b-----")]
    [InlineData("below 50%", "r-----", "b-----", "------", "b-----")]
    [InlineData("right", "rr----", "bb----", "------", "------")]
    [InlineData("right 10px", "r-r---", "b-b---", "------", "------")]
    // The mask lets only the lower half of the box through, which is the upper one of the
    // reflection.
    [InlineData("below 0 linear-gradient(transparent 50%, black 50%)", "r-----", "b-----", "b-----", "------")]
    public void BoxesHaveReflections(string value, string firstRow, string secondRow, string thirdRow, string fourthRow)
    {
        using var page = new DrawnPage(
            $"<div style='width: 10px; height: 20px; background: linear-gradient(red 50%, blue 50%); -webkit-box-reflect: {value}'></div>");
        Assert.Equal(firstRow, page.DescribeRow(0, 6));
        Assert.Equal(secondRow, page.DescribeRow(1, 6));
        Assert.Equal(thirdRow, page.DescribeRow(2, 6));
        Assert.Equal(fourthRow, page.DescribeRow(3, 6));
    }

    [Theory]
    [InlineData("normal", false)]
    [InlineData("fill", false)]
    [InlineData("markers", false)]
    [InlineData("stroke", true)]
    [InlineData("markers stroke", true)]
    public void LettersHaveAnOrderOfPainting(string order, bool isStrokeBelow)
    {
        using var page = new DrawnPage($"<p style='-webkit-text-stroke: 2px red; paint-order: {order}'>Text</p>");
        var steps = page.Page.DisplayList.Steps.OfType<GlyphStep>().ToArray();
        Assert.Equal(2, steps.Length);
        Assert.Equal(isStrokeBelow, steps[0].Stroke is not null);
        Assert.Equal(!isStrokeBelow, steps[1].Stroke is not null);
    }
}
