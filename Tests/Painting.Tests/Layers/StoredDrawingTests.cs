using System.Collections.Generic;
using System.Linq;
using HyperText.Dom.Elements;
using HyperText.Painting.Display;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Layers;

// The painter keeps the drawing steps of boxes that do not change, but only if there are many boxes
// side by side.
public sealed class StoredDrawingTests
{
    private const int RowCount = 10;

    [Fact]
    public void UnchangedBlocksKeepTheirSteps()
    {
        using var page = new DrawnPage(CreateRows("<p id=t style='margin:0;color:red'>text</p>"));
        var previous = GetLists(page);

        page.GetElement("t").TextContent = "other";
        page.Draw();

        var current = GetLists(page);
        Assert.Equal(previous.Count, current.Count);
        Assert.Single(current.Except(previous));
        Assert.True(page.LooksLikeNewPage());
    }

    [Fact]
    public void MovedBlocksKeepTheirSteps()
    {
        using var page = new DrawnPage(CreateRows("<div id=t style='height:10px;background:red'></div>"));
        var previous = GetLists(page);

        page.GetElement("t").SetAttribute("style", "height:20px;background:blue");
        page.Draw();

        Assert.Single(GetLists(page).Except(previous));
        Assert.True(page.LooksLikeNewPage());
    }

    // The edges of the backgrounds are on whole pixels, which depend on the exact place.
    [Theory]
    [InlineData("10.3px")]
    [InlineData("10.5px")]
    [InlineData("10.8px")]
    public void FractionsNeedNewSteps(string height)
    {
        var rows = string.Concat(Enumerable.Repeat("<div style='height:10.5px;background:green'>row</div>", RowCount));
        using var page = new DrawnPage($"<div id=t style='height:10px'></div>{rows}");

        page.GetElement("t").SetAttribute("style", $"height:{height}");
        page.Draw();

        Assert.True(page.LooksLikeNewPage());
    }

    [Fact]
    public void ScrolledContentNeedsNewSteps()
    {
        const string Scroller = "<div><div id=t style='height:20px;overflow:hidden'><div style='height:20px;background:red'></div>"
            + "<div style='height:20px;background:blue'></div></div></div>";
        using var page = new DrawnPage(Scroller + CreateRows(""));
        var previousRow = page.DescribeRow(0, 1);

        page.Scroll("t", 0, 20);
        var currentRow = page.DescribeRow(0, 1);
        page.Scroll("t", 0, 0);

        Assert.Equal("r", previousRow);
        Assert.Equal("b", currentRow);
        Assert.Equal("r", page.DescribeRow(0, 1));
    }

    [Fact]
    public void FieldsNeedNewSteps()
    {
        using var page = new DrawnPage(CreateRows("<div><input type=checkbox id=t></div>"));

        ((InputElement)page.GetElement("t")).IsChecked = true;
        page.Draw();

        using var expected = new DrawnPage(CreateRows("<div><input type=checkbox id=t checked></div>"));
        Assert.Equal(GetColors(expected), GetColors(page));
    }

    [Fact]
    public void ShapesNeedNewSteps()
    {
        using var page = new DrawnPage(CreateRows("<div><svg width=20 height=20><rect id=t width=20 height=20 fill=red /></svg></div>"));

        page.GetElement("t").SetAttribute("fill", "blue");
        page.Draw();

        Assert.True(page.LooksLikeNewPage());
    }

    // A style of the parent can change the color of everything inside it.
    [Fact]
    public void InheritedStyleNeedsNewSteps()
    {
        using var page = new DrawnPage($"<div id=t>{CreateRows("")}</div>");

        page.GetElement("t").SetAttribute("style", "color:red");
        page.Draw();

        Assert.True(page.LooksLikeNewPage());
    }

    [Fact]
    public void LayersStayOutsideStoredSteps()
    {
        using var page = new DrawnPage(CreateRows("<div><div id=t style='position:relative;top:5px;background:red'>layer</div></div>"));

        page.GetElement("t").SetAttribute("style", "position:relative;top:30px;background:blue");
        page.Draw();

        Assert.True(page.LooksLikeNewPage());
    }

    [Fact]
    public void AllStepsAreThoseOfStoredLists()
    {
        using var page = new DrawnPage(CreateRows(""));
        var storedCount = page.Page.DisplayList.Entries.OfType<StoredStep>().Sum(static step => step.List.Steps.Length);

        Assert.NotEqual(0, storedCount);
        Assert.Equal(RowCount * 2, page.Page.DisplayList.Steps.OfType<GlyphStep>().Count());
        Assert.DoesNotContain(page.Page.DisplayList.Steps, static step => step is StoredStep);
    }

    // The same number of rows before and after the content
    private static string CreateRows(string content)
    {
        var rows = string.Concat(Enumerable.Repeat("<div style='background:lime'>row</div>", RowCount));
        return rows + content + rows;
    }

    private static List<DisplayList> GetLists(DrawnPage page)
    {
        return [.. page.Page.DisplayList.Entries.OfType<StoredStep>().Select(static step => step.List)];
    }

    private static List<string> GetColors(DrawnPage page)
    {
        const int Width = 30;
        const int Top = 100;
        const int Height = 20;
        return
        [
            .. Enumerable.Range(0, Width * Height).Select(index => page.FindColor(index % Width, Top + (index / Width))),
        ];
    }
}
