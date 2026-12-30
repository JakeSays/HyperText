using System.Globalization;
using System.Linq;
using HyperText.Layout.Fragments;
using HyperText.Layout.Pagination;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Layout.Tests.Pagination;

public sealed class PageMarginTests
{
    private const int PaperWidth = 400;
    private const int PaperHeight = 200;
    private const int Margin = 40;

    [Theory]
    [InlineData("@top-left { content: '1' } @bottom-right { content: '2' }", "1:40,0+320x40 2:40,160+320x40")]
    [InlineData("@top-left-corner { content: '1' } @bottom-left-corner { content: '2' }", "1:0,0+40x40 2:0,160+40x40")]
    // The room is shared according to the length of the texts.
    [InlineData("@top-left { content: '1' } @top-right { content: '222' }", "1:40,0+80x40 222:120,0+240x40")]
    // The box in the middle stays in the middle.
    [InlineData("@top-left { content: '1' } @top-center { content: '22' }", "1:40,0+80x40 22:120,0+160x40")]
    [InlineData("@top-center { content: '1'; width: 100px }", "1:150,0+100x40")]
    [InlineData("@top-left { content: '1'; width: 100px } @top-right { content: '2' }", "1:40,0+100x40 2:140,0+220x40")]
    [InlineData("@left-middle { content: '1' }", "1:0,40+40x120")]
    [InlineData("@right-top { content: '1' } @right-bottom { content: '2' }", "1:360,40+40x60 2:360,100+40x60")]
    // Empty boxes get equal parts.
    [InlineData("@top-left { content: '' } @top-right { content: '' }", ":40,0+160x40 :200,0+160x40")]
    // The margin at the edge of the paper changes if the sizes do not fit.
    [InlineData("@top-left { content: '1'; height: 20px }", "1:40,20+320x20")]
    [InlineData("@top-left { content: '1'; height: 20px; margin: auto }", "1:40,10+320x20")]
    public void BoxesShareTheMargins(string rules, string expected)
    {
        Assert.Equal(expected, Describe(Create(rules, "x").Pages[0]));
    }

    [Theory]
    [InlineData("", "@top-left { content: counter(page) '/' counter(pages) }", "1/3 2/3 3/3")]
    [InlineData("html { counter-reset: page 5 }", "@top-left { content: counter(page) }", "6 7 8")]
    [InlineData("", "counter-increment: page 2; @top-left { content: counter(page) }", "2 4 6")]
    // A counter of a margin only has an effect there.
    [InlineData("", "@top-left { counter-increment: page 10; content: counter(page) }", "11 12 13")]
    [InlineData("html { counter-reset: n 4 }", "counter-reset: n 1; @top-left { content: counters(n, '.') }", "1 1 1")]
    // The document itself does not have an effect.
    [InlineData("p { counter-increment: n }", "@top-left { content: counter(n) }", "0 0 0")]
    [InlineData("", "@top-left { content: open-quote counter(page, upper-roman) close-quote }", "“I” “II” “III”")]
    public void CountersFollowThePages(string rules, string pageRules, string expected)
    {
        var sequence = Create(pageRules, $"<style>{rules}</style><p>a<p style='break-before: page'>b<p style='break-before: page'>c");
        Assert.Equal(expected, string.Join(" ", sequence.Pages.Select(static page => GetText(page.MarginBoxes[0].Fragment))));
    }

    [Fact]
    public void PagesHaveTheirOwnMargins()
    {
        const string Rules = "} @page :first { @top-left { content: 'first' } } @page :left { @top-left { content: 'left' } } @page x { @top-left { content: 'x' } ";
        var sequence = Create(Rules, "<p>a<p style='break-before: page'>b<p style='page: x'>c");
        Assert.Equal(["first", "left", "x"], sequence.Pages.Select(static page => GetText(page.MarginBoxes[0].Fragment)));
    }

    [Theory]
    [InlineData("none", "1:40,0+320x40")]
    [InlineData("clamp", "1:40,15+320x25")]
    [InlineData("add", "1:40,20+320x20")]
    public void BoxStaysAwayFromTheUnprintableEdge(string safety, string expected)
    {
        var margin = safety == "add"
            ? 5
            : 0;
        var settings = new PaperSettings(new PageDefaults(PaperWidth, PaperHeight, Margin, Margin, Margin, Margin, false), 15);
        var html = $"<style>@page {{ @top-left {{ content: '1'; page-margin-safety: {safety}; margin-top: {margin}px }} }}</style>x";
        Assert.Equal(expected, Describe(PrintedPages.Create(html, settings).Pages[0]));
    }

    private static PageSequence Create(string pageRules, string html)
    {
        var settings = new PaperSettings(new PageDefaults(PaperWidth, PaperHeight, Margin, Margin, Margin, Margin, false));
        return PrintedPages.Create($"<style>@page {{ {pageRules} }}</style>{html}", settings);
    }

    private static string Describe(PageFragment page)
    {
        return string.Join(" ", page.MarginBoxes.Select(static box => string.Create(
            CultureInfo.InvariantCulture,
            $"{GetText(box.Fragment)}:{box.Offset.Left},{box.Offset.Top}+{box.Fragment.Size.Width}x{box.Fragment.Size.Height}")));
    }

    private static string GetText(BoxFragment box)
    {
        return ((Boxes.LayoutBlock)box.Node!).HasInlineChildren
            ? ((Boxes.LayoutBlock)box.Node!).InlineContent.Text.TrimEnd()
            : "";
    }
}
