using System.Numerics;
using HyperText.Dom;
using HyperText.Painting.Pages;
using Xunit;

namespace HyperText.Painting.Tests.Boxes;

public sealed class AnchoredBoxTests
{
    private const string StyleSheet = """
        <style>
        #anchor { position: absolute; left: 20px; top: 0; width: 20px; height: 10px; background: blue; anchor-name: --a }
        #box { position: absolute; position-anchor: --a; position-area: right; width: 20px; height: 10px; background: red }
        </style>
        """;

    [Fact]
    public void BoxIsBesideItsAnchor()
    {
        using var page = new DrawnPage(StyleSheet + "<div id=anchor></div><div id=box></div>");
        Assert.Equal("--bbrr--", page.DescribeRow(0, 8));
    }

    [Fact]
    public void TransformMovesTheAnchor()
    {
        using var page = new DrawnPage(StyleSheet + "<div style='transform: translate(10px, 10px) scale(2, 1); transform-origin: 0 0'><div id=anchor></div></div><div id=box></div>");
        Assert.Equal("-----bbbbrr-", page.DescribeRow(1, 12));
    }

    [Fact]
    public void RotatedAnchorsHaveLargerAreas()
    {
        using var page = new DrawnPage(StyleSheet + "<div id=anchor style='top: 10px; transform: rotate(90deg)'></div><div id=box></div>");

        // The anchor is 10 pixels wide and 20 pixels high now, so its middle is in the same place
        // as before.
        Assert.Equal(3, page.DescribeRow(1, 8).IndexOf('r'));
    }

    [Theory]
    [InlineData("position-area: top; position-visibility: no-overflow")]
    [InlineData("position-anchor: --missing; position-visibility: anchor-valid")]
    public void HiddenBoxesAreNotDrawn(string style)
    {
        const string Content = "<div id=inner style='position: relative; height: 10px; background: lime'></div>";
        using var page = new DrawnPage(StyleSheet + $"<div id=anchor></div><div id=box style='{style}'>{Content}</div>");
        Assert.Equal("--bb----", page.DescribeRow(0, 8));
        Assert.Equal("--------", page.DescribeRow(1, 8));
    }

    [Fact]
    public void HiddenBoxesDoNotReceiveClicks()
    {
        using var page = new DrawnPage(StyleSheet + "<div id=anchor></div><div id=box style='position-area: right; left: 0; height: 1000px; position-visibility: no-overflow'>x</div>");
        var hit = PageHitTester.Find(page.Page, new Vector2(45, 5));
        Assert.NotEqual("box", (hit.Node.Source as Element)?.Id);
    }

    [Fact]
    public void AnchorOutsideOfItsScrollerHidesTheBox()
    {
        const string Markup = "<div style='overflow: hidden; height: 10px'><div style='height: 30px'></div><p style='margin: 0; height: 10px; anchor-name: --p'></p></div>";
        using var page = new DrawnPage(StyleSheet + Markup + "<div id=box style='position-anchor: --p; position-area: center'></div>");
        Assert.Equal("--------", page.DescribeRow(3, 8));
        using var visiblePage = new DrawnPage(StyleSheet + Markup + "<div id=box style='position-anchor: --p; position-area: center; justify-self: start; position-visibility: always'></div>");
        Assert.Equal("rr------", visiblePage.DescribeRow(3, 8));
    }
}
