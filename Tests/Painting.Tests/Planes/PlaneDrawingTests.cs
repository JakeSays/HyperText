using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Planes;

// Boxes that are in front of the page or behind it
public sealed class PlaneDrawingTests
{
    // Everything at half of this distance looks twice as large.
    private const string Perspective = "perspective: 100px; width: 100px; height: 100px; ";
    private const string Middle = "position: absolute; left: 40px; top: 40px; width: 20px; height: 20px; background: lime; ";
    private const string Close = Middle + "transform: translateZ(50px)";
    private const string Space = "transform-style: preserve-3d; width: 100px; height: 100px; ";
    private const string Large = "position: absolute; left: 30px; top: 30px; width: 40px; height: 40px; ";
    private const string Hidden = Large + "backface-visibility: hidden; ";

    [Theory]
    [InlineData("---gggg---", "<div style='" + Close + "'></div>")]
    // Only the children of the box with the property are closer.
    [InlineData("----------", "<div><div style='" + Close + "'></div></div>")]
    // This one shares its space with its children.
    [InlineData("---gggg---", "<div style='" + Space + "'><div style='" + Close + "'></div></div>")]
    // An effect needs the finished picture of the box.
    [InlineData("----------", "<div style='" + Space + "opacity: 0.99'><div style='" + Close + "'></div></div>")]
    [InlineData("----------", "<div style='" + Space + "overflow: hidden'><div style='" + Close + "'></div></div>")]
    public void PerspectiveEnlargesCloseBoxes(string thirdRow, string content)
    {
        using var page = new DrawnPage($"<div style='{Perspective}'>{content}</div>");
        Assert.Equal("----------", page.DescribeRow(2, 10));
        Assert.Equal(thirdRow, page.DescribeRow(3, 10));
        Assert.Equal(thirdRow.Replace("----------", "----gg----"), page.DescribeRow(4, 10));
    }

    [Fact]
    public void PerspectiveCanStartAnywhere()
    {
        using var page = new DrawnPage(
            $"<div style='{Perspective}perspective-origin: 0 0'><div style='{Close}; left: 10px; top: 0'></div></div>");
        Assert.Equal("--gggg----", page.DescribeRow(0, 10));
        Assert.Equal("--gggg----", page.DescribeRow(3, 10));
        Assert.Equal("----------", page.DescribeRow(4, 10));
    }

    // The user can scroll to everything, even if only the perspective moves it out of its box.
    [Fact]
    public void PerspectiveEnlargesThePage()
    {
        using var page = new DrawnPage($"<div style='{Perspective}'><div style='{Close}; top: 80px'></div></div>");
        Assert.Equal(LayoutUnit.FromPixels(150), PageMeasurer.Measure(page.Page.Root).Height);
    }

    [Theory]
    [InlineData("---rrrr---", Space)]
    // If the boxes do not share a space, the last one is on top.
    [InlineData("---gggg---", "")]
    public void CloserBoxesCoverOthers(string expected, string style)
    {
        const string Closer = "<div style='" + Large + "background: red; z-index: -1; transform: translateZ(10px)'></div>";
        const string Farther = "<div style='" + Large + "background: lime; transform: translateZ(-10px)'></div>";
        using var page = new DrawnPage($"<div style='{style}'>{Closer}{Farther}</div>");
        Assert.Equal(expected, page.DescribeRow(4, 10));
    }

    // Of each box, only one half is in front of the other box.
    [Theory]
    [InlineData("----rg----", 55)]
    [InlineData("----gr----", -55)]
    public void BoxesCanCrossEachOther(string expected, int angle)
    {
        var first = $"<div style='{Large}background: red; transform: rotateY({angle}deg)'></div>";
        var second = $"<div style='{Large}background: lime; transform: rotateY({-angle}deg)'></div>";
        using var page = new DrawnPage($"<div style='{Space}'>{first}{second}</div>");
        Assert.Equal(expected, page.DescribeRow(4, 10));
    }

    [Theory]
    [InlineData("----------", "<div style='" + Hidden + "background: lime; transform: rotateY(180deg)'></div>")]
    [InlineData("---gggg---", "<div style='" + Hidden + "background: lime; transform: rotateY(360deg)'></div>")]
    [InlineData("---gggg---", "<div style='" + Hidden + "background: lime; transform: rotate(180deg)'></div>")]
    // Everything in the box is on its back, too.
    [InlineData("----------", "<div style='" + Hidden + "transform: rotateY(180deg)'><div style='height: 40px; background: red'></div></div>")]
    // A box with a function for three dimensions decides itself.
    [InlineData(
        "---rrrr---",
        "<div style='" + Hidden + "transform: rotateY(180deg)'><div style='height: 40px; background: red; transform: translateZ(1px)'></div></div>")]
    // A card with two sides, which the user sees from behind
    [InlineData(
        "---rrrr---",
        "<div style='" + Space + "transform: rotateY(180deg)'>"
            + "<div style='" + Hidden + "background: lime'></div>"
            + "<div style='" + Hidden + "background: red; transform: rotateY(180deg)'></div></div>")]
    public void BacksCanBeHidden(string expected, string content)
    {
        using var page = new DrawnPage($"<div style='width: 100px; height: 100px; position: relative'>{content}</div>");
        Assert.Equal(expected, page.DescribeRow(4, 10));
    }

    // Boxes with a thickness of zero are flat anyway, but the standard still hides them.
    [Theory]
    [InlineData("scale3d(1, 1, 0)")]
    [InlineData("scale(0, 1)")]
    public void SingularTransformationsHideTheBox(string transform)
    {
        using var page = new DrawnPage($"<div style='{Large}background: lime; transform: {transform}'>text</div>");
        Assert.Equal("----------", page.DescribeRow(4, 10));
    }

    // Skia itself cannot blur anything with perspective.
    [Theory]
    [InlineData("filter: blur(1px); background: lime", "---gggg---")]
    [InlineData("filter: drop-shadow(0 0 1px red); background: lime", "---gggg---")]
    [InlineData("box-shadow: inset 0 0 1px 30px lime", "---gggg---")]
    [InlineData("box-shadow: 40px 0 1px lime", "-------gg-")]
    public void BlurredContentCanBeTilted(string style, string expected)
    {
        using var page = new DrawnPage($"<div style='{Perspective}'><div style='{Large}{style}; transform: rotateX(20deg) rotateY(0.1deg)'></div></div>");
        Assert.Equal(expected, page.DescribeRow(4, expected.Length - 1) + "-");
    }

    [Theory]
    [InlineData("gggggggg--", "border-box")]
    [InlineData("gggggg----", "content-box")]
    [InlineData("gggggg----", "fill-box")]
    [InlineData("gggggggg--", "view-box")]
    public void TransformationsCanStartAtTheContent(string expected, string box)
    {
        using var page = new DrawnPage(
            $"<div style='padding-left: 20px; width: 20px; height: 20px; background: lime; transform: scaleX(2); transform-origin: 0 0; transform-box: {box}'></div>");
        Assert.Equal(expected, page.DescribeRow(0, 10));
    }

    // In a transformed box, an image cannot be attached to the window.
    [Theory]
    [InlineData("rrrrrrrrrr", "")]
    [InlineData("rrrrrggggg", "transform: translate(0)")]
    [InlineData("rrrrrggggg", "will-change: transform")]
    public void FixedImagesMoveWithTransformedBoxes(string expected, string style)
    {
        const string Image = "background: linear-gradient(90deg, red 50%, lime 50%) fixed; width: 100px; height: 20px";
        using var page = new DrawnPage($"<div style='{style}'><div style='{Image}'></div></div>");
        Assert.Equal(expected, page.DescribeRow(0, 10));
    }
}
