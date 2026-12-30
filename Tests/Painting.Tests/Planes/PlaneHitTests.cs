using System.Numerics;
using HyperText.Painting.Pages;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Planes;

// What is under the mouse if boxes are in front of the page or behind it
public sealed class PlaneHitTests
{
    private const string Space = "transform-style: preserve-3d; width: 100px; height: 100px; ";
    private const string Large = "position: absolute; left: 30px; top: 30px; width: 40px; height: 40px; ";

    [Theory]
    [InlineData("box", 35, 35)]
    [InlineData("box", 65, 65)]
    [InlineData("outer", 25, 35)]
    public void PerspectiveEnlargesCloseBoxes(string expected, int left, int top)
    {
        const string Box = "position: absolute; left: 40px; top: 40px; width: 20px; height: 20px; transform: translateZ(50px)";
        Check(expected, left, top, $"<div id=outer style='perspective: 100px; width: 100px; height: 100px'><div id=box style='{Box}'></div></div>");
    }

    [Theory]
    [InlineData("first", Space)]
    [InlineData("second", "")]
    public void CloserBoxesCoverOthers(string expected, string style)
    {
        const string Closer = "<div id=first style='" + Large + "transform: translateZ(10px)'></div>";
        const string Farther = "<div id=second style='" + Large + "transform: translateZ(-10px)'></div>";
        Check(expected, 50, 50, $"<div style='{style}'>{Closer}{Farther}</div>");
    }

    [Theory]
    [InlineData("first", 45)]
    [InlineData("second", 55)]
    [InlineData("space", 20)]
    public void BoxesCanCrossEachOther(string expected, int left)
    {
        const string First = "<div id=first style='" + Large + "transform: rotateY(45deg)'></div>";
        const string Second = "<div id=second style='" + Large + "transform: rotateY(-45deg)'></div>";
        Check(expected, left, 50, $"<div id=space style='{Space}'>{First}{Second}</div>");
    }

    // The box itself is on a plane, too, and it covers what is behind it.
    [Theory]
    [InlineData("space", "translateZ(-1px)")]
    [InlineData("box", "translateZ(1px)")]
    [InlineData("box", "translateZ(0)")]
    public void BoxesCanBeBehindTheirParent(string expected, string transform)
    {
        Check(expected, 50, 50, $"<div id=space style='{Space}'><div id=box style='{Large}transform: {transform}'></div></div>");
    }

    [Theory]
    [InlineData("outer", "backface-visibility: hidden; transform: rotateY(180deg)")]
    [InlineData("box", "transform: rotateY(180deg)")]
    [InlineData("outer", "transform: scale3d(1, 1, 0)")]
    [InlineData("outer", "transform: rotateY(90deg)")]
    public void TheMouseGoesThroughInvisibleBoxes(string expected, string style)
    {
        Check(expected, 50, 50, $"<div id=outer style='width: 100px; height: 100px'><div id=box style='{Large}{style}'></div></div>");
    }

    private static void Check(string expected, int left, int top, string markup)
    {
        using var page = new DrawnPage(markup);
        Assert.Equal(expected, PageHitTester.Find(page.Page, new Vector2(left, top)).Element?.Id);
    }
}
