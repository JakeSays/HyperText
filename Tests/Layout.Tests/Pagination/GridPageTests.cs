using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class GridPageTests
{
    private const string TwelveLines = "a<br>b<br>c<br>d<br>e<br>f<br>g<br>h<br>i<br>j<br>k<br>l";

    [Theory]
    // Items beside each other continue together.
    [InlineData("grid-template-columns: 1fr 1fr", $"<p id=a>{TwelveLines}</p><p id=b>1", "g:0+200 a:0+200 b:0+200 | g:0+40 a:0+40 b:0+40")]
    [InlineData("grid-template-columns: 1fr 1fr; align-items: start", $"<p id=a>{TwelveLines}</p><p id=b>1", "g:0+200 a:0+200 b:0+20 | g:0+40 a:0+40")]
    // The second row does not fit, and a single line of text does not break.
    [InlineData("", "<p id=a style='height: 190px'></p><p id=b>1", "g:0+200 a:0+190 | g:0+20 b:0+20")]
    [InlineData("", "<p id=a style='height: 150px'></p><p id=b style='height: 100px'></p>", "g:0+200 a:0+150 b:150+50 | g:0+50 b:0+50")]
    // The rest of a gap at the end of a page does not continue.
    [InlineData("row-gap: 50px", "<p id=a style='height: 180px'></p><p id=b>1", "g:0+200 a:0+180 | g:0+20 b:0+20")]
    // An item in two rows keeps its height, so the second row becomes higher instead.
    [InlineData("grid-template-columns: 1fr 1fr; row-gap: 50px", "<p id=a style='height: 180px'></p><p id=c style='grid-row: span 2'></p><p id=b style='height: 20px'></p>", "g:0+200 a:0+180 c:0+200 | g:0+50 c:0+50 b:0+20")]
    [InlineData("grid-template-rows: 300px 100px", "<p id=a></p><p id=b></p>", "g:0+200 a:0+200 | g:0+200 a:0+100 b:100+100")]
    public void RowsContinueOnTheNextPage(string style, string content, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(Create(style, content)));
    }

    [Theory]
    [InlineData("", "<p id=a>1</p><p id=b style='break-before: page'>2", "g:0+200 a:0+20 | g:0+20 b:0+20")]
    [InlineData("grid-template-columns: 1fr 1fr", "<p id=a>1</p><p id=b>2</p><p id=c>3</p><p id=d style='break-before: page'>4", "g:0+200 a:0+20 b:0+20 | g:0+20 c:0+20 d:0+20")]
    // The second and the third row stay together, although the second one would fit.
    [InlineData("", "<p id=a style='height: 170px'></p><p id=b>1</p><p id=c style='break-before: avoid'>2</p>", "g:0+200 a:0+170 | g:0+40 b:0+20 c:20+20")]
    public void BreaksFollowTheStyle(string style, string content, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(Create(style, content)));
    }

    [Fact]
    public void RowBecomesHigherIfAnItemMovesItsLines()
    {
        // The four lines stay together, so 50 pixels at the end of the page remain empty. The row
        // is higher by this.
        const string Item = "<p id=a><span style='display: block; height: 150px'></span><span style='display: block; break-inside: avoid'>1<br>2<br>3<br>4</span></p>";
        Assert.Equal("g:0+200 a:0+200 | g:0+100 a:0+80 b:80+20", PrintedPages.DescribeBoxes(Create("", Item + "<p id=b>x")));
    }

    [Fact]
    public void AbsoluteChildRelatesToItsLines()
    {
        const string Content = "<p style='height: 150px'></p><p style='height: 150px'></p><p id=a style='position: absolute; grid-row: 2 / 3; bottom: 0; height: 20px'></p>";
        Assert.Equal("g:0+200 | g:0+100 a:80+20", PrintedPages.DescribeBoxes(Create("position: relative", Content)));
    }

    [Fact]
    public void PercentageHeightAfterABreakEnds()
    {
        const string Content = "<div>a<div style='break-before: page'></div><div style='height: 100%'></div></div>";
        var settings = new PaperSettings(new PageDefaults(400, 200, 0, 0, 0, 0, false), maximumPageCount: 5);
        Assert.Equal(2, PrintedPages.Create(Create("", Content), settings).Pages.Length);
    }

    private static string Create(string style, string content)
    {
        return $"<style>p {{ margin: 0 }}</style><div id=g style='display: grid; {style}'>{content}</div>";
    }
}
