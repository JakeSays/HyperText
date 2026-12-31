using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Layout.Planes;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Tests;
using HyperText.Painting.Tests.Boxes;
using Xunit;

namespace HyperText.Painting.Tests.Scrolling;

// The places of everything after the user has scrolled a box or the window. The rows in these tests
// are 10 pixels high.
public sealed class ScrolledPageTests
{
    private const string StyleSheet = """
        <style>
        .scroller { overflow: auto; height: 50px; width: 60px }
        .space { height: 100px }
        .sticky { position: sticky; top: 10px; height: 10px; width: 20px; background: red }
        #anchor { margin-left: 10px; height: 10px; width: 20px; background: blue; anchor-name: --a }
        #box { position: absolute; position-anchor: --a; height: 10px; width: 10px; background: red }
        </style>
        """;

    // An anchor after 40 pixels in a box that can scroll, and another box beside the anchor that is
    // not in the first one
    private const string Anchor = "<div class=scroller id=s><div style='height: 40px'></div><div id=anchor></div><div class=space></div></div>";

    // The second file contains boxes whose content stops at certain areas, or starts with a certain
    // element.
    [Theory]
    [InlineData("ScrolledPages.txt")]
    [InlineData("SnappedPages.txt")]
    public void PlacesAreThoseOfChrome(string file)
    {
        ElementPlaces.CheckFile(file, configure: static tree =>
        {
            tree.MeasureOverflow = PageMeasurer.Measure;
            tree.MeasureContentArea = PageMeasurer.MeasureContentArea;
            tree.Transforms = BoxTransforms.Instance;
        });
    }

    [Fact]
    public void StickyBoxStaysVisible()
    {
        using var page = new DrawnPage(StyleSheet + "<div class=scroller id=s><div style='height: 30px'></div><div class=sticky></div><div class=space></div></div>");
        Assert.Equal("rr----", page.DescribeRow(3, 6));
        page.Scroll("s", 0, 20);
        Assert.Equal("rr----", page.DescribeRow(1, 6));
        page.Scroll("s", 0, 50);
        Assert.Equal("rr----", page.DescribeRow(1, 6));
        Assert.Equal("------", page.DescribeRow(0, 6));

        // The box returns to its first place.
        page.Scroll("s", 0, 0);
        Assert.Equal("------", page.DescribeRow(1, 6));
        Assert.Equal("rr----", page.DescribeRow(3, 6));
    }

    // Rows and sections with shared borders move, but the borders stay with the table, as in
    // Chrome.
    [Fact]
    public void SharedBordersStayBehind()
    {
        const string Markup = "<div class=scroller id=s><table style='border-collapse: collapse'><thead style='position: sticky; top: 0'><tr><th style='height: 10px; width: 20px; padding: 0; "
            + "border-top: 10px solid blue; background: red'></thead><tbody><tr><td style='height: 100px'></table></div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        Assert.Equal("bb----", page.DescribeRow(0, 6));
        Assert.Equal("rr----", page.DescribeRow(1, 6));
        page.Scroll("s", 0, 40);
        Assert.Equal("rr----", page.DescribeRow(0, 6));
        Assert.Equal("------", page.DescribeRow(2, 6));
    }

    [Theory]
    [InlineData("top: anchor(bottom); left: anchor(right)", 3)]
    [InlineData("position-area: bottom right", 3)]
    [InlineData("top: anchor(bottom); justify-self: anchor-center", 1)]
    public void BoxFollowsAnchor(string style, int column)
    {
        using var page = new DrawnPage(StyleSheet + Anchor + $"<div id=box style='{style}'></div>");
        Assert.Equal(column, page.DescribeRow(5, 6).IndexOf('r'));
        page.Scroll("s", 0, 30);
        Assert.Equal("-bb---", page.DescribeRow(1, 6));
        Assert.Equal(column, page.DescribeRow(2, 6).IndexOf('r'));
        Assert.Equal(-1, page.DescribeRow(5, 6).IndexOf('r'));
        page.Scroll("s", 0, 0);
        Assert.Equal(column, page.DescribeRow(5, 6).IndexOf('r'));
    }

    // If the default anchor is somewhere else, the place of another one does not change while the
    // user scrolls.
    [Fact]
    public void BoxOnlyFollowsDefaultAnchor()
    {
        const string Other = "<div style='anchor-name: --b; height: 10px; width: 10px'></div>";
        using var page = new DrawnPage(StyleSheet + Anchor + Other + "<div id=box style='position-anchor: --b; left: anchor(right); top: anchor(--a bottom)'></div>");
        Assert.Equal("-r----", page.DescribeRow(5, 6));
        page.Scroll("s", 0, 30);
        Assert.Equal("-r----", page.DescribeRow(5, 6));
    }

    [Fact]
    public void BoxDisappearsTogetherWithAnchor()
    {
        using var page = new DrawnPage(StyleSheet + Anchor + "<div id=box style='top: anchor(bottom); left: anchor(left)'></div>");
        page.Scroll("s", 0, 60);
        Assert.Equal("------", page.DescribeRow(0, 6));
        page.Scroll("s", 0, 40);
        Assert.Equal("-r----", page.DescribeRow(1, 6));
    }

    // The first position is above the anchor, as long as there is enough room.
    [Fact]
    public void BoxChangesItsPosition()
    {
        using var page = new DrawnPage(StyleSheet + Anchor + "<div id=box style='position-area: top; justify-self: start; position-try-fallbacks: flip-block; height: 20px'></div>");
        Assert.Equal("r-----", page.DescribeRow(2, 6));
        page.Scroll("s", 0, 20);
        Assert.Equal("r-----", page.DescribeRow(0, 6));
        page.Scroll("s", 0, 30);
        Assert.Equal("------", page.DescribeRow(0, 6));
        Assert.Equal("r-----", page.DescribeRow(2, 6));
    }

    [Fact]
    public void FixedBoxStaysInWindow()
    {
        const string Markup = "<div style='height: 1000px'></div><div style='position: fixed; left: 10px; top: 20px; width: 10px; height: 10px; background: red'></div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        Assert.True(page.DependsOnVisibleArea);
        page.ScrollWindow(0, 500);
        Assert.Equal("-r----", page.DescribeRow(2, 6));

        // The window ends together with the page.
        page.ScrollWindow(0, 750);
        Assert.Equal("------", page.DescribeRow(2, 6));
    }

    [Fact]
    public void FixedBoxFollowsAnchorOnPage()
    {
        const string Markup = "<div style='height: 200px'></div><div id=anchor></div><div style='height: 1000px'></div><div id=box style='position: fixed; position-area: right center'></div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        Assert.Equal("-bbr--", page.DescribeRow(20, 6));
        page.ScrollWindow(0, 150);
        Assert.Equal("-bbr--", page.DescribeRow(5, 6));
    }

    // Both move with the page, so nothing changes between them. The other box only makes the page
    // depend on the window.
    [Fact]
    public void AbsoluteBoxStaysBesideAnchorOnPage()
    {
        const string Markup = "<div style='height: 200px'></div><div id=anchor></div><div style='height: 1000px'></div><div id=box style='position-area: right center'></div>"
            + "<div style='position: fixed'></div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        page.ScrollWindow(0, 150);
        Assert.Equal("-bbr--", page.DescribeRow(5, 6));
    }

    // The sticky element contains the box, but not its anchor. The page moves both of them.
    [Fact]
    public void BoxInInlineElementStaysBesideAnchorOnPage()
    {
        const string Markup = "<div style='height: 200px'></div><span style='position: absolute'></span><i style='display: inline-block; vertical-align: top; margin-left: 10px; "
            + "height: 10px; width: 20px; background: blue; anchor-name: --a'></i><span style='position: sticky; top: 0'>"
            + "<b id=box style='position-area: right center'></b></span><span id=t style='color: transparent'>a</span><div style='height: 1000px'></div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        Assert.Equal("-bbr--", page.DescribeRow(20, 6));
        page.ScrollWindow(0, 150);
        page.GetElement("t").TextContent = "b";
        page.Draw();
        Assert.Equal("-bbr--", page.DescribeRow(5, 6));
        page.ScrollWindow(0, 0);
        Assert.Equal("-bbr--", page.DescribeRow(20, 6));
    }

    // The lines after the change stay the same, and one of them is longer than the box. The user
    // can still scroll to the padding after it.
    [Fact]
    public void UnchangedLinesKeepScrollRange()
    {
        const string Markup = "<div id=s style='overflow: auto; width: 60px; height: 50px; padding: 10px'><span id=t>aaaa aaaa aaaa aaaa aaaa aaaa</span> "
            + "aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaa aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa aaaa aaaa aaaa aaaa</div>";
        using var page = new DrawnPage(StyleSheet + Markup);
        var maximum = FindMaximum(page);
        page.GetElement("t").TextContent = "aaaa aaaa aaab aaaa aaaa aaaa";
        page.Draw();
        Assert.Equal(maximum, FindMaximum(page));

        static PhysicalOffset FindMaximum(DrawnPage page)
        {
            return ((LayoutBox)page.Page.Text.FindBox(page.GetElement("s"))!).LastResult!.Box.Scroll!.Maximum;
        }
    }

    // The second area is at another place because of its transform, and the content stops there.
    [Theory]
    [InlineData("transform: translateY(10px)", "bbbbbb")]
    [InlineData("transform: translateY(-20px)", "bbbbbb")]
    [InlineData("transform: scale(1, 2)", "bbbbbb")]
    public void AreaIsAtTransformedPlace(string style, string row)
    {
        const string StyleSheet = "<style>.a { scroll-snap-align: start; height: 50px }</style>";
        var markup = StyleSheet + "<div id=s style='overflow: hidden; height: 50px; width: 60px; scroll-snap-type: y mandatory'><div style='height: 50px'></div>"
            + $"<div class=a style='{style}; background: blue'></div><div style='height: 200px'></div></div>";
        using var page = new DrawnPage(markup);
        Assert.Equal(row, page.DescribeRow(0, 6));
        Assert.Equal(row, page.DescribeRow(4, 6));
    }

    // The property "overflow" does not apply to the rows of a table and to their groups, so the
    // content is visible beside them.
    [Theory]
    [InlineData("display: table-row; overflow: hidden", "bbbb--")]
    [InlineData("display: table-row-group; overflow: scroll", "bbbb--")]
    [InlineData("display: table-row; contain: paint", "bbbb--")]
    [InlineData("display: table-cell; overflow: hidden", "bb----")]
    public void RowsShowEverything(string style, string row)
    {
        var markup = $"<div style='{style}'><div style='width: 20px; height: 10px'><div style='width: 40px; height: 10px; background: blue'></div></div></div>";
        using var page = new DrawnPage(markup);
        Assert.Equal(row, page.DescribeRow(0, 6));
    }

    // As in Chrome, a table finds its width before a scroll bar appears in it. An updated page has
    // to do the same.
    [Fact]
    public void ScrollbarsStartAgainAfterChange()
    {
        const string Start = "<table id=table><tr><td><div style='overflow: auto; height: 20px; width: max-content'>aaaa<br>aaaa<br>aaaa<br>aaaa</div><td id=t>";
        using var page = new DrawnPage(Start + "a</table>", ScrollbarKind.Standard);
        page.GetElement("t").TextContent = "bbb";
        page.Draw();
        using var newPage = new DrawnPage(Start + "bbb</table>", ScrollbarKind.Standard);
        Assert.Equal(FindSize(newPage), FindSize(page));

        static PhysicalSize FindSize(DrawnPage page)
        {
            return ((LayoutBox)page.Page.Text.FindBox(page.GetElement("table"))!).LastResult!.Box.Size;
        }
    }

    // The upper half of the window is red, and the lower half is blue.
    [Fact]
    public void FixedBackgroundStaysInWindow()
    {
        const string Markup = "<div style='height: 1000px; width: 30px; background: linear-gradient(red 150px, blue 150px) fixed'></div>";
        using var page = new DrawnPage(Markup);
        Assert.True(page.DependsOnVisibleArea);
        page.ScrollWindow(0, 400);
        Assert.Equal("rrr---", page.DescribeRow(14, 6));
        Assert.Equal("bbb---", page.DescribeRow(15, 6));
    }

    [Theory]
    [InlineData("<div style='position: sticky; top: 0'>x</div>", true)]
    [InlineData("<div style='position: sticky'>x</div>", false)]
    [InlineData("<div class=scroller><div class=sticky></div></div>", false)]
    [InlineData("<div style='transform: scale(2)'><div style='position: fixed'>x</div></div>", false)]
    [InlineData("<div style='background: red fixed'>x</div>", false)]
    public void OnlySomePagesDependOnWindow(string markup, bool dependsOnWindow)
    {
        using var page = new DrawnPage(StyleSheet + markup);
        Assert.Equal(dependsOnWindow, page.DependsOnVisibleArea);
    }
}
