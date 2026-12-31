using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class PositionedPageTests
{
    [Theory]
    // The position relates to the whole container, and not to its part on the page.
    [InlineData("<div style='position: relative; height: 500px'><p id=a style='position: absolute; margin: 0; bottom: 0; height: 40px'></div>", " |  | a:60+40")]
    [InlineData("<div style='position: relative; height: 500px'><p id=a style='position: absolute; margin: 0; top: 50%; height: 40px'></div>", " | a:50+40 | ")]
    [InlineData("<div style='height: 300px'></div><p id=a style='position: absolute; margin: 0; height: 40px'></p>", " | a:100+40")]
    // The place in the document is on the second page, but the box is on the first one.
    [InlineData("<div style='height: 300px'></div><p id=a style='position: absolute; margin: 0; top: 10px; height: 40px'></p>", "a:10+40 | ")]
    public void AbsoluteBoxIsOnThePageOfItsPosition(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }

    [Theory]
    [InlineData("<div id=a style='position: absolute; top: 150px; height: 300px'></div>", "a:150+50 | a:0+200 | a:0+50")]
    // A line does not break.
    [InlineData("<div id=a style='position: absolute; top: 150px'>a<br>b<br>c<br>d</div>", "a:150+50 | a:0+40")]
    [InlineData("<div id=a style='position: absolute; top: 450px; height: 20px'></div>", " |  | a:50+20")]
    // What the container cuts off does not need more pages.
    [InlineData("<div style='position: relative; overflow: hidden; height: 100px'><p id=a style='position: absolute; margin: 0; height: 900px'></div>", "a:0+900")]
    // The movement of the container moves the end of the box to the next page, but the box does not
    // break there.
    [InlineData("<div style='position: relative; top: 30px'><p id=a style='position: absolute; margin: 0; height: 180px'></div>", "a:30+180 | ")]
    [InlineData("<div style='position: relative; top: 30px'><p id=a style='position: absolute; margin: 0; height: 170px'></div>", "a:30+170")]
    [InlineData("<span style='position: relative; top: 30px'><b id=a style='position: absolute; height: 180px'></b></span>", "a:30+180 | ")]
    public void AbsoluteBoxCanNeedMorePages(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }

    [Theory]
    [InlineData("<div style='height: 500px'><p id=a style='position: fixed; margin: 0; bottom: 10px; height: 20px'></div>", "a:170+20 | a:170+20 | a:170+20")]
    // A transform makes its element the container of fixed boxes.
    [InlineData("<div style='height: 500px; transform: scale(1)'><p id=a style='position: fixed; margin: 0; bottom: 10px; height: 20px'></div>", " |  | a:70+20")]
    // The other box needs another page, which also displays the fixed one.
    [InlineData("<p id=a style='position: fixed; margin: 0; top: 0; height: 20px'></p><p style='position: absolute; margin: 0; top: 250px'>b</p>", "a:0+20 | a:0+20")]
    [InlineData("<div style='position: absolute; top: 50px; height: 200px'><p id=a style='position: fixed; margin: 0; top: 0; height: 20px'></div>", "a:0+20 | a:0+20")]
    public void FixedBoxIsOnEveryPage(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }

    [Fact]
    public void AbsoluteBoxCanRelateToAnInlineElementOnSeveralPages()
    {
        const string Lines = "a<br>b<br>c<br>d<br>e<br>f<br>g<br>h<br>i<br>j<br>k<br>l";
        const string Html = $"<span style='position: relative'>{Lines}<b id=a style='position: absolute; bottom: 0; height: 40px'></b></span>";
        Assert.Equal(" | a:0+40", PrintedPages.DescribeBoxes(Html));
    }

    [Fact]
    public void AbsoluteBoxesInsideOfEachOtherBreak()
    {
        const string Html = "<div id=a style='position: absolute; top: 100px; height: 200px'><p id=b style='position: absolute; margin: 0; bottom: 0; height: 120px'></div>";
        Assert.Equal("a:100+100 b:180+20 | a:0+100 b:0+100", PrintedPages.DescribeBoxes(Html));
    }

    [Fact]
    public void DistantBoxDoesNotExceedThePageLimit()
    {
        const int Limit = 5;
        var settings = new PaperSettings(new PageDefaults(400, 200, 0, 0, 0, 0, false), maximumPageCount: Limit);
        var sequence = PrintedPages.Create("<div style='position: absolute; top: 9999999px'>a</div>", settings);
        Assert.Equal(Limit, sequence.Pages.Length);
        Assert.True(sequence.IsIncomplete);
    }
}
