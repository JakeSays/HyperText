using System.Globalization;
using System.Linq;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class PageSizeTests
{
    private const string Content = "<div style='height: 10px'></div>";

    [Theory]
    [InlineData("", false, "400x300 at 20 20 360 260")]
    [InlineData("@page { margin: 50px }", false, "400x300 at 50 50 300 200")]
    [InlineData("@page { size: portrait }", false, "300x400 at 20 20 260 360")]
    [InlineData("@page { size: 200px 100px }", false, "400x300 at 20 20 360 260")]
    [InlineData("@page { size: 100px 200px }", false, "300x400 at 20 20 260 360")]
    [InlineData("@page { size: 200px 100px }", true, "200x100 at 20 20 160 60")]
    [InlineData("@page { size: a5 landscape; margin: 0 }", true, "794x559 at 0 0 794 560")]
    [InlineData("@page { width: 100px; margin: auto }", false, "400x300 at 150 0 100 300")]
    [InlineData("@page { width: 760px; height: 560px }", false, "400x300 at 10 10 380 280")]
    [InlineData("@page { border: 5px solid; padding: 10px }", false, "400x300 at 35 35 330 230")]
    public void PageHasTheSizeFromTheStyle(string rule, bool usesCssPageSize, string expected)
    {
        var settings = new PaperSettings(new PageDefaults(400, 300, 20, 20, 20, 20, false), usesCssPageSize: usesCssPageSize);
        var page = PrintedPages.Create($"<style>{rule}</style>{Content}", settings).Pages.Single();
        Assert.Equal(expected, Describe(page));
    }

    [Fact]
    public void MarginsOfTheHostWin()
    {
        var settings = new PaperSettings(new PageDefaults(400, 300, 20, 20, 20, 20, true));
        var page = PrintedPages.Create($"<style>@page {{ margin: 50px }}</style>{Content}", settings).Pages.Single();
        Assert.Equal("400x300 at 20 20 360 260", Describe(page));
    }

    [Theory]
    [InlineData("add", "400x300 at 30 30 340 240")]
    [InlineData("clamp", "400x300 at 20 20 360 260")]
    [InlineData("none", "400x300 at 20 20 360 260")]
    public void MarginsKeepTheContentAwayFromTheEdge(string value, string expected)
    {
        var settings = new PaperSettings(new PageDefaults(400, 300, 20, 20, 20, 20, false), 10);
        var page = PrintedPages.Create($"<style>@page {{ page-margin-safety: {value} }}</style>{Content}", settings).Pages.Single();
        Assert.Equal(expected, Describe(page));
    }

    [Fact]
    public void ScaleOfTheHostDoesNotChangeTheMargins()
    {
        var settings = new PaperSettings(new PageDefaults(400, 300, 20, 20, 20, 20, false), scale: 0.5f);
        var page = PrintedPages.Create("<div style='width: 700px; height: 10px'></div>", settings).Pages.Single();
        Assert.Equal(0.5f, page.Scale);
        Assert.Equal("400x300 at 20 20 360 260", Describe(page));
    }

    [Fact]
    public void ViewportUnitsRelateToTheFirstPage()
    {
        const string Html = "<style>@page :first { margin: 100px }</style><div id=a style='height: 50vh'></div><div id=b style='height: 100vh'></div>";
        var settings = new PaperSettings(new PageDefaults(400, 300, 0, 0, 0, 0, false));
        Assert.Equal("a:0+50 b:50+50 | b:0+50", PrintedPages.DescribeBoxes(Html, settings));
    }

    [Fact]
    public void NameSelectsTheRules()
    {
        const string Html = "<style>@page wide { margin: 50px }</style><div>a</div><div style='page: wide'>b</div><div>c</div>";
        var pages = PrintedPages.Create(Html).Pages;
        Assert.Equal([null, "wide", null], pages.Select(static page => page.Name));
        Assert.Equal(["400x200 at 0 0 400 200", "400x200 at 50 50 300 100", "400x200 at 0 0 400 200"], pages.Select(Describe));
    }

    [Fact]
    public void LimitEndsTheDocument()
    {
        var settings = new PaperSettings(new PageDefaults(400, 200, 0, 0, 0, 0, false), maximumPageCount: 3);
        var sequence = PrintedPages.Create("<div style='height: 5000px'></div>", settings);
        Assert.Equal(3, sequence.Pages.Length);
        Assert.True(sequence.IsIncomplete);
    }

    private static string Describe(PageFragment page)
    {
        var rect = page.ContentRect;
        return $"{Format(page.PaperSize.Width)}x{Format(page.PaperSize.Height)} at {Format(rect.Left)} {Format(rect.Top)} {Format(rect.Size.Width)} {Format(rect.Size.Height)}";
    }

    private static string Format(LayoutUnit length)
    {
        return length.ToNearestInteger().ToString(CultureInfo.InvariantCulture);
    }
}
