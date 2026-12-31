using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HyperText.Dom;
using HyperText.Dom.Elements;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using Xunit;

namespace HyperText.Layout.Tests;

// The positions in the document that are closest to a point. Each letter is a square of 10 pixels,
// and the page starts at 8 pixels. The results are those of Chrome.
public sealed class PositionTests
{
    [Theory]
    [InlineData("abc", 15, 12, "abc 1")]
    [InlineData("abc", 200, 12, "abc 3")]
    [InlineData("abc", 200, 100, "abc 3")]
    // The direction of the text around a box decides about its sides.
    [InlineData("<b style=\"display: inline-block; direction: rtl\">ab</b>", 200, 12, "<b> 1")]
    [InlineData("<b style=\"display: inline-block; direction: rtl\">ab</b>", 2, 12, "<b> 0")]
    [InlineData("<div dir=\"rtl\"><b style=\"display: inline-block; direction: ltr\">ab</b></div>", 200, 12, "<b> 1")]
    // The parts of a formula are beside each other, so the closest one counts.
    [InlineData("<math display=\"block\" style=\"width: 60px\"><mn>1</mn><mn>2</mn></math>", 2, 12, "1 0")]
    [InlineData("<math display=\"block\" style=\"width: 60px\"><mn>1</mn><mn>2</mn></math>", 200, 12, "2 1")]
    // The point can be beside the only element of a flexbox, but not beside one of several.
    [InlineData("<div style=\"display: flex\"><b></b>c</div>", 200, 12, "<b> 0")]
    [InlineData("<div style=\"display: flex\"><b></b><i></i>c</div>", 200, 12, "c 1")]
    public void FindsClosestPosition(string markup, int left, int top, string expected)
    {
        using var page = new UpdatedPage(markup);
        Assert.Equal(expected, FindPosition(page, left, top));
    }

    // Above the first line and below the last one, Windows also considers how far to the side the
    // point is.
    [Theory]
    [InlineData(2, false, "ab 1")]
    [InlineData(2, true, "ab 0")]
    [InlineData(100, false, "ab 1")]
    [InlineData(100, true, "ab 2")]
    [InlineData(12, false, "ab 1")]
    [InlineData(12, true, "ab 1")]
    public void SystemDecidesAboutPointsOutsideOfLines(int top, bool usesLineEdges, string expected)
    {
        using var page = new UpdatedPage("ab");
        Assert.Equal(expected, FindPosition(page, 19, top, usesLineEdges));
    }

    // Each line contains a page, a point, and the position in Chrome.
    [Fact]
    public void PositionsAreThoseOfChrome()
    {
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "PointPositions.txt")))
        {
            var fields = line.Split('\t');
            using var page = new UpdatedPage(fields[0]);
            var position = FindPosition(
                page,
                int.Parse(fields[1], CultureInfo.InvariantCulture),
                int.Parse(fields[2], CultureInfo.InvariantCulture));
            if (position != fields[3])
            {
                differences.Add($"{line}\n    actual {position}");
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences));
    }

    private static string FindPosition(UpdatedPage page, int left, int top, bool usesLineEdges = true)
    {
        const char LineBreak = '|';
        page.Tree.UsesLineEdges = usesLineEdges;
        var point = new PhysicalOffset(LayoutUnit.FromPixels(left), LayoutUnit.FromPixels(top));
        var position = PositionFinder.Find(page.Fragment, point)!.Value;
        if (position.Node is TableElement table)
        {
            // The caret can only be before or after a table, so both mean the same.
            position = position.Offset == 0
                ? DomPosition.GetBefore(table)
                : DomPosition.GetAfter(table);
        }

        var container = position.Node is Element element
            ? $"<{element.Name.LocalName}>"
            : position.Node.TextContent!.Replace('\n', LineBreak);
        return $"{container} {position.Offset}";
    }
}
