using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// HTML in SVG images. It gets its layout after that of the page.
public sealed class ForeignObjectTests
{
    private const string Blocks = "<style>.r, .g, .b { width: 10px; height: 10px } .r { background: #f00 } .g { background: #0f0 } .b { background: #00f }</style>";

    [Fact]
    public void BoxIsBesideAnchor()
    {
        using var page = new DrawnPage(Blocks + """
            <svg width=100 height=100 style="display: block"><foreignObject width=100 height=100>
                <div class=r style="anchor-name: --a; margin-left: 20px"></div>
                <div class=b style="position: absolute; position-anchor: --a; left: anchor(right); top: anchor(top)"></div>
            </foreignObject></svg>
            """);

        Assert.Equal("--rb-", page.DescribeRow(0, 5));
    }

    // The children of the box use the style that belongs to the second position.
    [Fact]
    public void SecondPositionIsVisibleInChildren()
    {
        using var page = new DrawnPage(Blocks + """
            <style>
                @position-try --left { left: auto; right: anchor(left); top: anchor(top); width: 20px }
                #box { position: absolute; position-anchor: --a; left: anchor(right); top: anchor(top); width: 40px; height: 10px; position-try-fallbacks: --left }
            </style>
            <svg width=50 height=100 style="display: block"><foreignObject width=50 height=100>
                <div class=r style="anchor-name: --a; margin-left: 30px"></div>
                <div id=box><div class=b style="width: inherit"></div></div>
            </foreignObject></svg>
            """);

        Assert.Equal("-bbr-", page.DescribeRow(0, 5));
    }

    [Fact]
    public void ContainerIsInDrawing()
    {
        using var page = new DrawnPage(Blocks + """
            <style>@container (width < 60px) { .g { background: #00f } }</style>
            <svg width=100 height=100 style="display: block"><foreignObject width=100 height=100>
                <div style="container-type: inline-size; width: 50px"><div class=g></div></div>
                <div style="container-type: inline-size; width: 70px"><div class=g></div></div>
            </foreignObject></svg>
            """);

        Assert.Equal("b", page.DescribeRow(0, 1));
        Assert.Equal("g", page.DescribeRow(1, 1));
    }

    [Fact]
    public void AnimationFollowsScrolledBoxInDrawing()
    {
        using var page = new DrawnPage(Blocks + """
            <style>
                @keyframes move { from { background: #f00 } to { background: #00f } }
                #bar { position: sticky; top: 0; height: 10px; animation: move linear both; animation-timeline: scroll() }
            </style>
            <svg width=100 height=100 style="display: block"><foreignObject width=100 height=100>
                <div id=box style="height: 50px; overflow: auto"><div id=bar></div><div style="height: 100px"></div></div>
            </foreignObject></svg>
            """);
        page.ChangeAnimations(true);

        Assert.Equal("#ff0000", page.FindColor(5, 5));
        page.Scroll("box", 0, 60);
        Assert.Equal("#0000ff", page.FindColor(5, 5));
    }

    // The page around the drawing scrolls, and the timeline belongs to a box in the drawing.
    [Fact]
    public void AnimationFollowsWindow()
    {
        using var page = new DrawnPage(Blocks + """
            <style>
                @keyframes show { from { background: #f00 } to { background: #00f } }
                #bar { height: 10px; animation: show steps(1, end) both; animation-timeline: view() }
            </style>
            <div style="height: 100px"></div>
            <svg width=100 height=100 style="display: block"><foreignObject y=50 width=100 height=50><div id=bar></div></foreignObject></svg>
            <div style="height: 1000px"></div>
            """);
        page.ChangeAnimations(true);

        Assert.Equal("#ff0000", page.FindColor(5, 155));
        page.ScrollWindow(0, 200);
        Assert.True(page.DependsOnVisibleArea);
    }

    // The new layout of the page must not contain the old boxes of the drawing.
    [Fact]
    public void ChangedPageStaysTheSame()
    {
        using var page = new DrawnPage(Blocks + """
            <div id=first class=g></div>
            <svg width=100 height=50 style="display: block"><foreignObject width=100 height=50>
                <div class=r style="margin-left: 10px"></div>
            </foreignObject></svg>
            <div class=b></div>
            """);
        Assert.Equal("-r", page.DescribeRow(1, 2));
        Assert.Equal("b", page.DescribeRow(6, 1));

        page.GetElement("first").SetAttribute(HyperText.Dom.HtmlAttribute.Style, "height: 20px");
        page.Draw();
        Assert.Equal("-r", page.DescribeRow(2, 2));
        Assert.Equal("b", page.DescribeRow(7, 1));
        Assert.Single(page.Page.Tree.ForeignBoxes);
    }
}
