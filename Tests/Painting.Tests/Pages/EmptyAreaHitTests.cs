using System.Numerics;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Points beside the text of a block. The expected elements are those of "elementFromPoint" in
// Chrome.
public sealed class EmptyAreaHitTests
{
    [Theory]
    // The lines are below the end of the block, and belong to it with their whole width.
    [InlineData("<div id=a style='height: 10px'><p id=b>x</p>y</div>", 300, 25, "a")]
    [InlineData("<div id=a style='height: 10px'>x<br>y</div>", 5, 25, "a")]
    // A block in an inline element is a target itself.
    [InlineData("<i id=a><p id=b>x</p>y</i>", 300, 5, "b")]
    [InlineData("<i id=a><i id=b><p id=c>x</p></i>y</i>", 300, 5, "c")]
    [InlineData("<i id=a><i id=b><p id=c>x<b id=d style='display: block'>x</b></p></i>y</i>", 300, 25, "d")]
    [InlineData("<i id=a>x</i>", 5, 5, "a")]
    // The mouse goes through the layer that is behind the text.
    [InlineData("<div id=a style='position: relative; z-index: 0; width: 200px'>x<b id=b style='position: absolute; z-index: -1; inset: 0'></b></div>", 100, 5, "b")]
    public void ElementIsThatOfChrome(string content, float x, float y, string expected)
    {
        using var page = new DrawnPage($"<!DOCTYPE html><style>body, p {{ margin: 0 }} body {{ font: 16px/20px Arial }}</style>{content}");
        Assert.Equal(expected, PageHitTester.Find(page.Page, new Vector2(x, y)).Element?.GetAttribute("id"));
    }
}
