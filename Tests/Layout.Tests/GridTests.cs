using System;
using System.Linq;
using Xunit;

namespace HyperText.Layout.Tests;

public sealed class GridTests
{
    // The first lines show one part of the grid layout each, and the others are random.
    [Fact]
    public void GridsAreLikeInChrome()
    {
        ElementPlaces.CheckFile("Grids.txt");
    }

    // Percentages, automatic heights and nested grids need several passes, whose number must not
    // multiply with each level.
    [Fact]
    public void NestedGridsAreFast()
    {
        const int Depth = 40;
        const string Start = "<div style=\"display: grid; grid-template-columns: auto 1fr; grid-template-rows: 50% auto\">";
        const string SubgridStart = "<div style=\"display: grid; grid-template: subgrid / subgrid; grid-area: 1 / 1 / 3 / 3\">";
        var grids = string.Concat(Enumerable.Repeat(Start, Depth)) + "text";
        var subgrids = Start + string.Concat(Enumerable.Repeat(SubgridStart, Depth)) + "text";
        Assert.NotEmpty(ElementPlaces.Describe(grids));
        Assert.NotEmpty(ElementPlaces.Describe(subgrids));
    }

    // The style of a small document can define millions of rows and lines.
    [Theory]
    [InlineData("grid-template-rows: repeat(10000000, [a] 1px)", "grid-row: a 9000000")]
    [InlineData("grid-template-columns: repeat(10000000, 1px 2px)", "grid-column: 1 / -1")]
    [InlineData("grid-template-columns: repeat(auto-fill, 0.001px)", "grid-column: -1")]
    [InlineData("grid-auto-rows: 1px", "grid-row: 10000000")]
    [InlineData("grid-auto-flow: dense", "grid-area: span 10000000 / span 10000000")]
    public void HugeGridsAreFast(string gridStyle, string itemStyle)
    {
        var html = $"<div style=\"display: grid; {gridStyle}\"><div style=\"{itemStyle}\">a</div><div>b</div></div>";
        Assert.NotEmpty(ElementPlaces.Describe(html));
    }

    // The lines of a subgrid in the opposite direction keep the names from the grid around it.
    // Chrome loses some of them.
    [Fact]
    public void SubgridsInOppositeDirectionKeepNames()
    {
        const string Html = "<div style=\"display: grid; width: 180px; grid-template-columns: [a] 50px [b] 60px [c] 70px [d]\">"
            + "<div dir=rtl style=\"display: grid; grid-column: 1 / -1; grid-template-columns: subgrid\">"
            + "<div style=\"grid-column: c / b; height: 10px\"></div></div></div>";
        Assert.EndsWith("div [58 8 60 10]", ElementPlaces.Describe(Html), StringComparison.Ordinal);
    }
}
