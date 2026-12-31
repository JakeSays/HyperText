using System.Numerics;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// Boxes whose container is outside of the clips around the element that they belong to
public sealed class ClippedLayerTests
{
    private const string Group = """
        <div style="position: relative; height: 40px">
          <div style="overflow: hidden; width: 30px; height: 20px">
            <div style="{0}">
              <div style="height: 40px; background: red"></div>
              <div id=x style="position: absolute; top: 0; left: 50px; width: 20px; height: 30px; background: blue"></div>
            </div>
          </div>
        </div>
        """;

    // The clip only applies to the red box, but the effect applies to both.
    [Theory]
    [InlineData("opacity: 0.5", "#ff7e7e", "#7e7eff")]
    [InlineData("isolation: isolate", "#ff0000", "#0000ff")]
    [InlineData("mix-blend-mode: multiply", "#ff0000", "#0000ff")]
    [InlineData("opacity: 0.5'><div style='isolation: isolate", "#ff7e7e", "#7e7eff")]
    public void ClipDoesNotApplyToOuterBox(string style, string red, string blue)
    {
        using var page = new DrawnPage(Group.Replace("\"{0}\"", $"'{style}'"));

        Assert.Equal("rrr--bb---", page.DescribeRow(0, 10));
        Assert.Equal("-----bb---", page.DescribeRow(2, 10));
        Assert.Equal(red, page.FindColor(5, 5));
        Assert.Equal(blue, page.FindColor(55, 25));
        Assert.Equal(page.GetElement("x"), PageHitTester.Find(page.Page, new Vector2(55, 25)).Element);
        Assert.NotEqual(page.GetElement("x"), PageHitTester.Find(page.Page, new Vector2(45, 25)).Element);
    }

    // Transforms do not have an effect on an inline element, so it cannot be the stacking context
    // of the box either.
    [Fact]
    public void InlineElementDoesNotHideFixedBox()
    {
        using var page = new DrawnPage("""
            <span style="will-change: transform; color: white">text
              <div style="position: fixed; top: 0; left: 30px; width: 20px; height: 10px; background: blue"></div>
            </span>
            """);

        Assert.Equal("---bb---", page.DescribeRow(0, 8));
    }

    // The shadow of the filter belongs to the picture that the property "clip" cuts.
    [Fact]
    public void ClipCutsFilter()
    {
        using var page = new DrawnPage("""
            <div style="position: absolute; width: 20px; height: 20px; background: lime; filter: drop-shadow(20px 0 red); clip: rect(0, 20px, 10px, 0)"></div>
            """);

        Assert.Equal("gg----", page.DescribeRow(0, 6));
        Assert.Equal("------", page.DescribeRow(1, 6));
    }

    [Theory]
    [InlineData("")]
    [InlineData("z-index: 1")]
    public void ClipCutsFixedBox(string style)
    {
        using var page = new DrawnPage($"""
            <div style="position: absolute; width: 20px; height: 20px; clip: rect(0, 20px, 10px, 0); {style}">
              <div id=x style="position: fixed; top: 0; left: 10px; width: 30px; height: 30px; background: blue"></div>
            </div>
            """);

        Assert.Equal("-b----", page.DescribeRow(0, 6));
        Assert.Equal("------", page.DescribeRow(1, 6));
        Assert.Equal(page.GetElement("x"), PageHitTester.Find(page.Page, new Vector2(15, 5)).Element);
        Assert.NotEqual(page.GetElement("x"), PageHitTester.Find(page.Page, new Vector2(15, 15)).Element);
    }

    // The background of the body does not fill the page if an image replaces the root element.
    [Fact]
    public void ImageReplacesDocument()
    {
        const string File = "data:image/svg+xml,"
            + "%3Csvg xmlns='http://www.w3.org/2000/svg' width='40' height='10'%3E%3Crect width='40' height='10' fill='blue'/%3E%3C/svg%3E";
        using var page = new DrawnPage($"<style>html {{ content: url(\"{File}\") }} body {{ background: red }}</style>text");

        Assert.Equal("bbbb--", page.DescribeRow(0, 6));
        Assert.Equal("------", page.DescribeRow(3, 6));
    }
}
