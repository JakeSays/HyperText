using System.Linq;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// Boxes on a path with the property "offset-path". The box is a blue square of 10 pixels, whose
// center is on the path.
public sealed class MotionPathTests
{
    private const int RowCount = 6;

    [Theory]
    [InlineData("offset-path: path(\"M 55 25 H 95\")", "5,2")]
    [InlineData("offset-path: path(\"M 55 25 H 95\"); offset-distance: 40px", "9,2")]
    [InlineData("offset-path: path(\"M 55 25 H 95\"); offset-distance: 50%", "7,2")]
    [InlineData("offset-path: path(\"M 55 25 H 95\"); offset-distance: 500%", "9,2")]
    [InlineData("offset-path: path(\"M 55 25 H 75 V 45 H 55 Z\"); offset-distance: 125%", "7,2")]
    [InlineData("offset-path: path(\"M 50 20 H 90\"); offset-anchor: left top", "5,2")]
    [InlineData("offset-path: ray(90deg); offset-position: 35px 35px; offset-distance: 40px", "7,3")]
    [InlineData("offset-path: ray(180deg); offset-position: 35px 15px; offset-distance: 40px; offset-rotate: 0deg", "3,5")]
    [InlineData("offset-path: ray(90deg sides at 35px 35px); offset-distance: 100%", "9,3")]
    [InlineData("offset-path: polygon(15px 15px, 55px 15px, 55px 55px); offset-distance: 40px", "5,1")]
    [InlineData("offset-path: none; offset-distance: 40px", "0,0")]
    public void BoxMovesAlongPath(string style, string expected)
    {
        Assert.Equal(expected, FindSquare($"<i style='{style}'></i>"));
    }

    // A path into the lower direction turns a wide box, so that it becomes high.
    [Theory]
    [InlineData("auto", "--b------- --b------- --b-------")]
    [InlineData("0deg", "---------- -bbb------ ----------")]
    [InlineData("auto 90deg", "---------- -bbb------ ----------")]
    [InlineData("90deg", "--b------- --b------- --b-------")]
    public void PathTurnsBox(string rotation, string expected)
    {
        const string Path = "offset-path: path(\"M 25 25 V 95\")";
        using var page = CreatePage($"<i style='width: 30px; {Path}; offset-rotate: {rotation}'></i>");

        Assert.Equal(expected, string.Join(' ', Enumerable.Range(1, 3).Select(row => page.DescribeRow(row, 10))));
    }

    // The other transformations of the box come afterward.
    [Fact]
    public void TransformationStartsOnPath()
    {
        Assert.Equal("7,2", FindSquare("<i style='offset-path: path(\"M 55 25 V 95\"); offset-rotate: 0deg; transform: translateX(20px)'></i>"));
    }

    // The path starts after the corner at the top left, whatever form the corners have. The
    // distance ends in the middle of the next corner.
    [Fact]
    public void PathFollowsCornerShape()
    {
        const string Square = "<i style='offset-path: border-box; offset-distance: 61px'></i>";
        Assert.Equal("8,1", FindSquare($"<div style='border-radius: 30px; corner-shape: bevel'>{Square}</div>"));
    }

    [Fact]
    public void ShapeOfImageIsPath()
    {
        const string Image = "<svg width='0' height='0'><path id='line' d='M 55 25 H 95'/></svg>";
        Assert.Equal("9,2", FindSquare($"{Image}<i style='offset-path: url(#line); offset-distance: 100%'></i>"));
    }

    [Fact]
    public void ShapeInImageMoves()
    {
        const string Style = "offset-path: path(\"M 50 20 H 90\"); offset-distance: 20px";
        const string Shape = $"<rect width='10' height='10' fill='blue' style='{Style}'/>";

        Assert.Equal("7,2", FindSquare($"<svg width='100' height='60' style='display: block'>{Shape}</svg>"));
    }

    private static DrawnPage CreatePage(string markup)
    {
        const string Style =
            """
            <style>
            div { position: relative; width: 100px; height: 60px }
            i { position: absolute; left: 0; top: 0; width: 10px; height: 10px; background: blue }
            </style>
            """;
        return new DrawnPage($"{Style}<div>{markup}</div>");
    }

    // The numbers of the first column and row with something blue
    private static string FindSquare(string markup)
    {
        using var page = CreatePage(markup);
        for (var row = 0; row < RowCount; row++)
        {
            var column = page.DescribeRow(row, 10).IndexOf('b');
            if (column >= 0)
            {
                return $"{column},{row}";
            }
        }

        return "";
    }
}
