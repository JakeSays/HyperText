using System.Linq;
using HyperText.Css;
using HyperText.Painting.Tests.Boxes;
using HyperText.Style;
using Xunit;

namespace HyperText.Painting.Tests.Scrolling;

// Conditions such as "@container scroll-state(stuck: top)". Most pages are those of the Web
// Platform Tests.
public sealed class ScrollStateTests
{
    private static readonly string[] Edges = ["top", "right", "bottom", "left"];
    private static readonly string[] LogicalEdges = ["block-start", "block-end", "inline-start", "inline-end"];
    private static readonly string[] Axes = ["x", "y", "block", "inline"];

    // Creates a page with an element "t" whose widths show which conditions are true. The style
    // sheet of the page has to define the container around it.
    private static DrawnPage CreatePage(string markup, string feature, string[] values)
    {
        var rules = string.Concat(values.Select((value, i) => $"@container scroll-state({feature}: {value}) {{ #t {{ --v{i}: 1px }} }}"));
        var defaults = string.Concat(values.Select((_, i) => $"--v{i}: 0px; "));
        var widths = string.Join(' ', values.Select((_, i) => $"var(--v{i})"));
        return new DrawnPage($"<style>#t {{ {defaults} grid-template-columns: {widths} }} {rules}</style>{markup}");
    }

    // Lists the values for which the condition is true.
    private static string FindMatches(DrawnPage page, string[] values)
    {
        var style = ((ElementStyle)page.GetElement("t").RenderingData!).Style;
        var widths = style.GetValue(CssPropertyId.GridTemplateColumns).ToString()!.Split(' ');
        Assert.Equal(values.Length, widths.Length);
        return string.Join(' ', values.Where((_, i) => widths[i] == "1px"));
    }

    [Fact]
    public void StuckBoxIsAtEdge()
    {
        const string Markup = "<div id=s style='overflow: auto; height: 100px; width: 100px'><div style='height: 50px'></div>"
            + "<div style='container-type: scroll-state; position: sticky; top: 0; bottom: 0; height: 20px'><div id=t></div></div><div style='height: 400px'></div></div>";
        using var page = CreatePage(Markup, "stuck", ["none", .. Edges]);
        Assert.Equal("none", FindMatches(page, ["none", .. Edges]));
        page.Scroll("s", 0, 50);
        Assert.Equal("none", FindMatches(page, ["none", .. Edges]));
        page.Scroll("s", 0, 51);
        Assert.Equal("top", FindMatches(page, ["none", .. Edges]));
    }

    // The box is below the window, so it stays at the lower edge.
    [Theory]
    [InlineData("", "block-end")]
    [InlineData("writing-mode: vertical-lr", "inline-end")]
    [InlineData("writing-mode: vertical-rl", "inline-end")]
    [InlineData("writing-mode: vertical-lr; direction: rtl", "inline-start")]
    [InlineData("writing-mode: vertical-rl; direction: rtl", "inline-start")]
    [InlineData("direction: rtl", "block-end")]
    public void StuckEdgeDependsOnDirection(string style, string edge)
    {
        var markup = $"<div style='height: 1000px'></div><div style='container-type: scroll-state; position: sticky; bottom: 0; height: 100px; width: 100px; {style}'><div id=t></div></div>";
        using var page = CreatePage(markup, "stuck", LogicalEdges);
        Assert.Equal(edge, FindMatches(page, LogicalEdges));
    }

    // An inline element can be sticky, too.
    [Fact]
    public void InlineElementCanBeStuck()
    {
        const string Markup = "<div id=s style='overflow: auto; height: 50px; width: 100px'><p style='margin: 0; padding-top: 10px; height: 200px'><span style='container-type: scroll-state; "
            + "position: sticky; top: 0'>a <b id=t>b</b></span></p></div>";
        using var page = CreatePage(Markup, "stuck", Edges);
        Assert.Equal("", FindMatches(page, Edges));
        page.Scroll("s", 0, 20);
        Assert.Equal("top", FindMatches(page, Edges));
    }

    [Theory]
    [InlineData("", 0, 0, "right bottom")]
    [InlineData("", 100, 100, "top right bottom left")]
    [InlineData("", 1000, 1000, "top left")]
    [InlineData("direction: rtl", 0, 0, "bottom left")]
    [InlineData("overflow-x: clip; overflow-y: clip", 0, 0, "")]
    [InlineData("overflow: hidden", 0, 0, "right bottom")]
    public void ScrollableEdgesDependOnPosition(string style, int left, int top, string edges)
    {
        var markup = $"<div id=s style='container-type: scroll-state; overflow: auto; height: 100px; width: 100px; {style}'><div id=t style='height: 500px; width: 500px'></div></div>";
        using var page = CreatePage(markup, "scrollable", Edges);
        if (left + top > 0)
        {
            page.Scroll("s", left, top);
        }

        Assert.Equal(edges, FindMatches(page, Edges));
    }

    // The root element stands for the window. The body does not scroll if its style applies to the
    // window.
    [Theory]
    [InlineData("html { container-type: scroll-state }", "bottom", "top bottom", "top")]
    [InlineData("body { container-type: scroll-state; overflow: scroll }", "", "", "")]
    public void RootElementStandsForWindow(string rule, string atStart, string inMiddle, string atEnd)
    {
        using var page = CreatePage($"<style>{rule}</style><div id=t style='height: 1000px'></div>", "scrollable", Edges);
        Assert.Equal(atStart, FindMatches(page, Edges));
        page.ScrollWindow(0, 100);
        Assert.Equal(inMiddle, FindMatches(page, Edges));
        page.ScrollWindow(0, 700);
        Assert.Equal(atEnd, FindMatches(page, Edges));
    }

    [Fact]
    public void ScrolledDirectionIsLastOne()
    {
        const string Markup = "<div id=s style='container-type: scroll-state; overflow: auto; height: 100px; width: 100px'><div id=t style='height: 500px; width: 500px'></div></div>";
        using var page = CreatePage(Markup, "scrolled", ["none", .. Edges]);
        page.Scroll("s", 100, 100);
        Assert.Equal("none", FindMatches(page, ["none", .. Edges]));
        page.ScrollByUser("s", 0, 100);
        Assert.Equal("bottom", FindMatches(page, ["none", .. Edges]));
        page.ScrollByUser("s", 20, 0);
        Assert.Equal("right bottom", FindMatches(page, ["none", .. Edges]));
        page.ScrollByUser("s", 0, -10);
        Assert.Equal("top right", FindMatches(page, ["none", .. Edges]));
    }

    [Theory]
    [InlineData("y", "start", "", "y block")]
    [InlineData("y", "start", "writing-mode: vertical-lr", "y inline")]
    [InlineData("x", "start", "", "x inline")]
    [InlineData("both", "start", "", "x y block inline")]
    [InlineData("both", "none start", "", "x inline")]
    [InlineData("y", "none", "", "")]
    public void AreaOfSnappedContentIsContainer(string type, string align, string style, string axes)
    {
        var markup = $"<div style='scroll-snap-type: {type} mandatory; overflow: auto; height: 100px; width: 100px'><div style='height: 50px'></div>"
            + $"<div style='container-type: scroll-state; scroll-snap-align: {align}; height: 80px; width: 80px; margin-left: 50px; {style}'><p id=t></p></div>"
            + "<div style='height: 500px; width: 500px'></div></div>";
        using var page = CreatePage(markup, "snapped", Axes);
        Assert.Equal(axes, FindMatches(page, Axes));
    }

    // The style makes the box at the edge so small that it is not there anymore. As in Chrome, each
    // picture of the page only follows one change.
    [Fact]
    public void StyleOnlyChangesOncePerPicture()
    {
        const string Markup = "<style>#c { container-type: scroll-state; position: sticky; bottom: 0 } #i { height: 50px } @container scroll-state(stuck: bottom) { #i { height: 10px } }</style>"
            + "<div style='overflow: auto; height: 100px; width: 100px'><div style='height: 80px'></div><div id=c><div id=i></div><div id=t></div></div></div>";
        using var page = CreatePage(Markup, "stuck", Edges);
        Assert.Equal("bottom", FindMatches(page, Edges));
        page.Draw();
        Assert.Equal("", FindMatches(page, Edges));
        page.Draw();
        Assert.Equal("bottom", FindMatches(page, Edges));
    }
}
