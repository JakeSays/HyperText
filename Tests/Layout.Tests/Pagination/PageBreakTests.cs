using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class PageBreakTests
{
    [Theory]
    [InlineData("a", "0:a")]
    [InlineData("<div style='height: 180px'></div>a", "180:a")]
    [InlineData("<div style='height: 190px'></div>a", " | 0:a")]
    [InlineData("<div style='height: 500px'></div>a", " |  | 100:a")]
    public void ContentContinuesOnTheNextPage(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Fact]
    public void ParagraphBreaksBetweenLines()
    {
        const string Html = "<div style='height: 140px'></div><p style='margin: 0'>a<br>b<br>c<br>d<br>e</p>f";
        Assert.Equal("140:a 160:b 180:c | 0:d 20:e 40:f", PrintedPages.DescribeText(Html));
    }

    [Fact]
    public void BoxHasAPartOnEveryPage()
    {
        const string Html = "<div id=a style='height: 500px'></div><div id=b style='height: 50px'></div>";
        Assert.Equal("a:0+200 | a:0+200 | a:0+100 b:100+50", PrintedPages.DescribeBoxes(Html));
    }

    [Theory]
    [InlineData("height: 160px", "", "160:a 180:b | 0:c 20:d")]
    [InlineData("height: 180px", "", " | 0:a 20:b 40:c 60:d")]
    [InlineData("height: 140px", "", "140:a 160:b | 0:c 20:d")]
    [InlineData("height: 140px", "widows: 1", "140:a 160:b 180:c | 0:d")]
    [InlineData("height: 160px", "orphans: 3", " | 0:a 20:b 40:c 60:d")]
    [InlineData("height: 180px", "orphans: 1", "180:a | 0:b 20:c 40:d")]
    [InlineData("height: 160px", "break-inside: avoid", " | 0:a 20:b 40:c 60:d")]
    public void ParagraphKeepsLinesTogether(string spaceStyle, string style, string expected)
    {
        var html = $"<div style='{spaceStyle}'></div><p style='margin: 0; {style}'>a<br>b<br>c<br>d</p>";
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Theory]
    [InlineData("<div>a</div><div style='break-before: page'>b</div><div>c</div>", "0:a | 0:b 20:c")]
    [InlineData("<div style='break-after: page'>a</div><div>b</div>", "0:a | 0:b")]
    [InlineData("<div style='page-break-after: always'>a</div><div>b</div>", "0:a | 0:b")]
    [InlineData("<div><p style='margin: 0; break-before: page'>a</p></div><div>b</div>", "0:a 20:b")]
    [InlineData("<div>a</div><div><p style='margin: 0; break-before: page'>b</p></div>", "0:a | 0:b")]
    [InlineData("<div>a</div><div style='break-before: left'>b</div>", "0:a | 0:b")]
    [InlineData("<div>a</div><div style='break-before: column'>b</div>", "0:a 20:b")]
    public void StyleDemandsBreak(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Theory]
    [InlineData("<div style='height: 160px'></div><div style='break-after: avoid'>a</div><div>b<br>c</div>", " | 0:a 20:b 40:c")]
    [InlineData("<div style='height: 160px'></div><div>a</div><div style='break-before: avoid'>b<br>c</div>", " | 0:a 20:b 40:c")]
    [InlineData("<div style='height: 160px'></div><div>a</div><div>b<br>c</div>", "160:a | 0:b 20:c")]
    [InlineData("<div style='height: 190px'></div><div style='break-before: avoid'>a</div>", " | 0:a")]
    public void StyleAvoidsBreak(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Theory]
    [InlineData("<div style='height: 190px'></div><div style='margin-top: 30px'>a</div>", " | 0:a")]
    [InlineData("<div>a</div><div style='margin-top: 30px; break-before: page'>b</div>", "0:a | 30:b")]
    [InlineData("<div style='height: 150px; margin-bottom: 100px'></div><div>a</div>", " | 0:a")]
    [InlineData("<div>a</div><div style='break-before: page'></div><div style='margin-top: -40px'>b</div>", "0:a | -40:b")]
    public void MarginDisappearsAtABreak(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Theory]
    [InlineData("<div style='height: 100px'></div><div id=a style='display: inline-block; height: 150px'></div>", " | a:0+150")]
    [InlineData("<div id=a style='display: inline-block; height: 450px'></div><div id=b style='height: 20px'></div>", "a:0+450 |  | b:54+20")]
    public void ContentThatCannotBreakHangsOverTheEnd(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }

    [Theory]
    [InlineData("<div style='float: left; width: 40px'>a b c d e f g h i j k l</div>x", "0:a 20:b 40:c 60:d 80:e 100:f 120:g 140:h 160:i 180:j 0:x | 0:k 20:l")]
    [InlineData("<div style='height: 150px'></div><div style='float: left; margin: 20px 0'>a</div>x", "150:x | 20:a")]
    [InlineData("<div style='height: 150px'></div><div style='margin: 20px 0'><div style='float: left; margin: 0 0 20px'>a</div></div>", "170:a | ")]
    [InlineData("<div style='margin: 20px 0'><div style='float: left; height: 100px; margin-bottom: 90px'>a</div></div>x", "20:x | 0:a")]
    public void FloatingBoxBreaksOnItsOwn(string html, string expected)
    {
        Assert.Equal(expected, PrintedPages.DescribeText(html));
    }

    [Theory]
    [InlineData("slice", "a:0+200 | a:0+120")]
    [InlineData("clone", "a:0+200 | a:0+160")]
    public void EdgesRepeatOnlyIfTheStyleDemandsIt(string value, string expected)
    {
        var html = $"<div id=a style='box-decoration-break: {value}; border: 20px solid; height: 280px; orphans: 1'></div>";
        Assert.Equal(expected, PrintedPages.DescribeBoxes(html));
    }
}
