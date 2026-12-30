using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class TablePageTests
{
    [Fact]
    public void RowBreaksIfTheTableIsTooHigh()
    {
        const string Html = "<table id=t style='height: 350px; border-spacing: 0'><tr id=r><td id=c></table>";
        Assert.Equal("t:0+200 r:0+200 c:0+200 | t:0+150 r:0+150 c:0+150", PrintedPages.DescribeBoxes(Html));
    }

    [Theory]
    [InlineData("<table id=t style='border-spacing: 2px; float: left'><tr id=r><td id=c style='padding: 1px 0 190px; height: 200px'>e</table>")]
    [InlineData("<table id=t style='border-spacing: 2px'><tr id=r><td id=c style='padding: 1px 0 190px; height: 200px'>e</table>")]
    public void PaddingAfterTheContentOfACellStaysWithIt(string html)
    {
        var settings = new PaperSettings(new PageDefaults(400, 200, 0, 0, 0, 0, false), maximumPageCount: 5);
        const string Expected = "t:0+200 | t:0+211 r:0+211 c:0+211 | t:11+190 r:11+190 c:11+190 | t:0+0 r:0+0";
        Assert.Equal(Expected, PrintedPages.DescribeBoxes(html, settings));
    }
}
