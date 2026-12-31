using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// Which colors "mix-blend-mode" mixes. An element only sees what is behind it in the same stacking
// context.
public sealed class BlendingTests
{
    // On its own, the inner box is green. Mixed with the red one behind it, it would be yellow.
    private const string Boxes = """
        <style>
            #back { background: #f00; height: 20px }
            #outer { margin-top: -20px; height: 20px }
            #inner { background: #0f0; height: 20px; mix-blend-mode: difference }
        </style>
        <div id=back></div><div id=outer style="{0}"><div id=inner></div></div>
        """;

    [Theory]
    [InlineData("", "#ffff00")]
    [InlineData("position: relative", "#ffff00")]
    [InlineData("position: relative; z-index: 0", "#00ff00")]
    [InlineData("isolation: isolate", "#00ff00")]
    [InlineData("opacity: 0.99999", "#00ff00")]
    [InlineData("transform: translateX(0)", "#00ff00")]
    [InlineData("clip-path: inset(0)", "#00ff00")]
    [InlineData("overflow: hidden", "#ffff00")]
    [InlineData("mix-blend-mode: difference", "#ffff00")]
    public void StackingContextIsolates(string style, string expected)
    {
        using var page = new DrawnPage(Boxes.Replace("{0}", style));

        Assert.Equal(expected, page.FindColor(5, 5));
    }

    // The paper behind the page is white, but the page itself is transparent.
    [Fact]
    public void PaperDoesNotCount()
    {
        using var page = new DrawnPage("<div style='background: #0f0; height: 20px; mix-blend-mode: difference'></div>");

        Assert.Equal("#00ff00", page.FindColor(5, 5));
        Assert.Equal("#ffffff", page.FindColor(5, 50));
    }

    [Theory]
    [InlineData("")]
    [InlineData("isolation: isolate")]
    [InlineData("position: relative; z-index: 1")]
    public void BoxMixesWithBackgroundOfPage(string rootStyle)
    {
        const string Box = "<div style='background: #0f0; height: 20px; mix-blend-mode: difference'></div>";
        using var page = new DrawnPage($"<style>html {{ background: #f00; {rootStyle} }}</style>{Box}");
        Assert.Equal("#ffff00", page.FindColor(5, 5));
    }

    [Theory]
    [InlineData("<g>", "#ffff00")]
    [InlineData("<g style='isolation: isolate'>", "#00ff00")]
    [InlineData("<g opacity=0.99999>", "#00ff00")]
    public void GroupOfShapesIsolates(string group, string expected)
    {
        using var page = new DrawnPage($"""
            <svg width=20 height=20 style="display: block"><rect width=20 height=20 fill="#f00" />
            {group}<rect width=20 height=20 fill="#0f0" style="mix-blend-mode: difference" /></g></svg>
            """);

        Assert.Equal(expected, page.FindColor(5, 5));
    }

    [Fact]
    public void ImageFileIsolates()
    {
        const string File = "data:image/svg+xml,"
            + "%3Csvg xmlns='http://www.w3.org/2000/svg' width='20' height='20'%3E"
            + "%3Crect width='20' height='20' fill='%230f0' style='mix-blend-mode: difference' /%3E%3C/svg%3E";
        using var page = new DrawnPage($"<div style='background: #f00; height: 20px'><img src=\"{File}\"></div>");

        Assert.Equal("#00ff00", page.FindColor(5, 5));
    }

    // The background of the root element belongs to the whole page, and still changes together with
    // the element.
    [Fact]
    public void EffectOfRootAppliesToBackgroundOfPage()
    {
        using var page = new DrawnPage("<style>html { background: #000; filter: invert(1); height: 20px }</style>");

        Assert.Equal("#ffffff", page.FindColor(5, 5));
        Assert.Equal("#ffffff", page.FindColor(5, 200));
    }
}
