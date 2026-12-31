using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class FlexPageTests
{
    private const string TwelveLines = "a<br>b<br>c<br>d<br>e<br>f<br>g<br>h<br>i<br>j<br>k<br>l";

    [Theory]
    // The other item is as high as the row on both pages.
    [InlineData("display: flex", $"<p id=a>{TwelveLines}</p><p id=b>1", "f:0+200 a:0+200 b:0+200 | f:0+40 a:0+40 b:0+40")]
    [InlineData("display: flex; align-items: start", $"<p id=a>{TwelveLines}</p><p id=b>1", "f:0+200 a:0+200 b:0+20 | f:0+40 a:0+40")]
    [InlineData("display: flex; flex-direction: column", $"<p id=a>{TwelveLines}</p><p id=b>1", "f:0+200 a:0+200 | f:0+60 a:0+40 b:40+20")]
    // A line of a flexbox moves to the next page as a whole.
    [InlineData("display: flex; flex-wrap: wrap", "<p id=a style='width: 100%; height: 150px'></p><p id=b>1<br>2<br>3<br>4", "f:0+200 a:0+150 b:150+50 | f:0+40 b:0+40")]
    [InlineData("display: flex; flex-wrap: wrap", "<p id=a style='width: 100%; height: 190px'></p><p id=b>1<br>2", "f:0+200 a:0+190 | f:0+40 b:0+40")]
    // The rest of a gap at the end of a page does not continue.
    [InlineData("display: flex; flex-wrap: wrap; gap: 50px", "<p id=a style='width: 100%; height: 180px'></p><p id=b>1", "f:0+200 a:0+180 | f:0+20 b:0+20")]
    [InlineData("display: flex; flex-direction: column; gap: 50px", "<p id=a style='height: 180px'></p><p id=b>1", "f:0+200 a:0+180 | f:0+20 b:0+20")]
    public void ItemsContinueOnTheNextPage(string style, string content, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(Create(style, content)));
    }

    [Theory]
    // Each column continues on its own.
    [InlineData("height: 300px", "<p id=a style='height: 250px'></p><p id=b style='height: 250px'></p>", "f:0+200 a:0+200 b:0+200 | f:0+100 a:0+50 b:0+50")]
    [InlineData("height: 300px", "<p id=a style='height: 150px'></p><p id=b style='height: 100px; break-inside: avoid'></p><p id=c style='height: 220px'></p>", "f:0+200 a:0+150 c:0+200 | f:0+100 b:0+100 c:0+20")]
    public void ColumnsBreakOnTheirOwn(string style, string content, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(Create($"display: flex; flex-flow: column wrap; {style}", content)));
    }

    [Theory]
    [InlineData("display: flex; flex-wrap: wrap", "<p id=a style='width: 100%'>1</p><p id=b style='break-before: page'>2", "f:10+190 a:10+20 | f:0+20 b:0+20")]
    [InlineData("display: flex; flex-direction: column", "<p id=a style='break-after: page'>1</p><p id=b>2", "f:10+190 a:10+20 | f:0+20 b:0+20")]
    // The items of a row stay beside each other, so the break is before all of them.
    [InlineData("display: flex", "<p id=a>1</p><p id=b style='break-before: page'>2", " | f:0+20 a:0+20 b:0+20")]
    // The second and the third line stay together, although the second one would fit.
    [InlineData("display: flex; flex-wrap: wrap", "<p id=a style='width: 100%; height: 150px'></p><p id=b style='width: 100%; break-after: avoid'>1</p><p id=c>2<br>3", "f:10+190 a:10+150 | f:0+60 b:0+20 c:20+40")]
    public void BreaksFollowTheStyle(string style, string content, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes("<div style='height: 10px'></div>" + Create(style, content)));
    }

    [Fact]
    public void RowBecomesHigherIfAnItemMovesItsLines()
    {
        // The three lines of the first item stay together, so the page has room for 30 more pixels,
        // and the row grows by this.
        const string Item = "<p id=a><span style='display: block; height: 150px'></span><span style='display: block; break-inside: avoid'>1<br>2<br>3<br>4</span></p>";
        Assert.Equal("f:0+200 a:0+200 b:0+200 | f:0+80 a:0+80 b:0+80", PrintedPages.DescribeBoxes(Create("display: flex", Item + "<p id=b>")));
    }

    [Fact]
    public void AbsoluteChildAtTheEndIsOnTheLastPage()
    {
        const string Content = "<p style='height: 300px'></p><p id=a style='position: absolute; align-self: flex-end; height: 20px'>";
        Assert.Equal("f:0+200 | f:0+100 a:80+20", PrintedPages.DescribeBoxes(Create("display: flex", Content)));
    }

    [Fact]
    public void PercentageHeightAfterABreakEnds()
    {
        const string Html = "<div id=f style='display: flex'><span id=i>a<div style='break-before: left'></div><div id=p style='height: 100%'></div></span></div>";
        var settings = new PaperSettings(new PageDefaults(400, 200, 0, 0, 0, 0, false), maximumPageCount: 5);
        Assert.Equal(2, PrintedPages.Create(Html, settings).Pages.Length);
    }

    private static string Create(string style, string content)
    {
        return $"<style>p {{ margin: 0 }}</style><div id=f style='{style}'>{content}</div>";
    }
}
