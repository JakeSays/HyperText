using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class FieldsetPageTests
{
    [Theory]
    // The title is only on the first page, and the border is open at the break.
    [InlineData("", "<legend id=t>x</legend><div id=a style='height: 300px'></div>", "f:0+200 t:0+20 a:20+180 | f:0+130 a:0+120")]
    // The title stays with the start of the content.
    [InlineData("margin-top: 150px", "<legend id=t>x</legend><div id=a style='height: 100px; break-inside: avoid'></div>", " | f:0+130 t:0+20 a:20+100")]
    [InlineData("height: 300px", "<div id=a style='height: 20px'></div>", "f:0+200 a:10+20 | f:0+120")]
    [InlineData("display: flex", "<div id=a style='height: 250px'></div><div id=b></div>", "f:0+200 a:10+190 b:10+190 | f:0+70 a:0+60 b:0+60")]
    public void ContentContinuesOnTheNextPage(string style, string content, string expected)
    {
        var html = $"<div style='height: 1px; margin-bottom: -1px'></div><fieldset id=f style='margin: 0; padding: 0; border: 10px solid; {style}'>{content}</fieldset>";
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }
}
