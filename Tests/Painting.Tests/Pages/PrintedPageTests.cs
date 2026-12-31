using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using HyperText.Layout.Pagination;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Painting.Skia;
using HyperText.Parsing;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Chrome draws the same pages.
public sealed class PrintedPageTests
{
    private const int PageSize = 100;

    // The names of all colors in the tests
    private static readonly Dictionary<uint, string> ColorNames = new()
    {
        [0xFFFFFFFF] = "white",
        [0xFF000000] = "black",
        [0xFFFF0000] = "red",
        [0xFF00FF00] = "lime",
        [0xFF0000FF] = "blue",
        [0xFFFFFF00] = "yellow",
        [0xFFFF00FF] = "pink",
    };

    [Theory]
    [InlineData("background: red", false, "white")]
    [InlineData("background: red", true, "red")]
    [InlineData("background: red; print-color-adjust: exact", false, "red")]
    [InlineData("background: linear-gradient(red, red)", false, "white")]
    [InlineData("box-shadow: inset 0 0 0 100px red", false, "red")]
    [InlineData("height: 0; border-top: 40px solid red", false, "red")]
    public void BackgroundsNeedAnOption(string style, bool printsBackgrounds, string expected)
    {
        var pages = Print($"<p style='height: 40px; {style}'></p>", printsBackgrounds);
        Assert.Equal(expected, GetColor(pages[0], 10, 10));
    }

    [Fact]
    public void LightTextBecomesDarkerWithoutItsBackground()
    {
        const string Html = "<p style='background: black; color: white; font: 60px sans-serif'>██</p>";
        Assert.Equal("white", GetColor(Print(Html, true)[0], 30, 35));
        Assert.NotEqual("white", GetColor(Print(Html, false)[0], 30, 35));
    }

    // The colors of a column of pixels on each page, from the top to the bottom
    [Theory]
    // A box that continues does not have an edge at the end of the page.
    [InlineData("<p style='height: 130px; border: 10px solid red'></p>", 50, "red white | white red white")]
    [InlineData("<p style='height: 130px; border: 10px solid red; box-decoration-break: clone'></p>", 50, "red white red | red white red white")]
    // A box in front of the others is also in front of them on the next page.
    [InlineData("<p style='position: relative; z-index: 1; height: 150px; background: red'></p><p style='height: 100px; margin-top: -70px; background: blue'></p>", 50, "red | red blue white")]
    [InlineData("<p style='position: absolute; width: 100px; height: 150px; background: red; z-index: -1'></p><p style='height: 120px; background: blue'></p>", 50, "blue | blue red white")]
    // The absolute box belongs to the layer with the opacity, so the blue box covers it.
    [InlineData("<div style='opacity: 0.99; height: 50px'><p style='position: absolute; z-index: 9; width: 100px; height: 150px; background: red'></p></div><p style='position: relative; z-index: 1; height: 120px; margin-top: -30px; background: blue'></p>", 50, "other blue | blue other white")]
    [InlineData("<div style='position: relative; z-index: 1; height: 50px'><p style='position: fixed; bottom: 0; width: 100px; height: 20px; background: lime'></p></div><p style='height: 150px; background: red'></p>", 50, "white red lime | red lime")]
    [InlineData("<p style='position: fixed; bottom: 0; width: 100px; height: 20px; background: lime'></p><p style='height: 150px; background: red'></p>", 50, "red lime | red white lime")]
    [InlineData("<div style='overflow: hidden; height: 120px'><p style='height: 180px; background: red'></p></div>", 50, "red | red white")]
    // A box can hang over the end of its page.
    [InlineData("<p style='height: 80px'></p><p style='position: relative; top: 30px; height: 20px; background: red'></p><p style='height: 10px; background: blue'></p>", 50, "white | blue red white")]
    public void PagesContinueBoxes(string html, int column, string expected)
    {
        Assert.Equal(expected, DescribeColumns(html, column));
    }

    [Theory]
    // The rule between two rows disappears if the page ends there, and the one between two columns
    // continues.
    [InlineData("display: grid; grid-template-columns: 40px 40px; gap: 20px; column-rule: 10px solid red", "<p style='height: 150px'></p>", 50, "red | red white")]
    [InlineData("display: grid; gap: 20px; row-rule: 10px solid red", "<p style='height: 30px'></p><p style='height: 60px'></p><p style='height: 30px'></p>", 50, "white red white | white red white")]
    [InlineData("display: grid; gap: 20px; row-rule: 10px solid red", "<p style='height: 30px'></p><p style='height: 30px'></p><p style='height: 30px'></p>", 50, "white red white | white")]
    [InlineData("display: flex; gap: 20px; column-rule: 10px solid red", "<p style='width: 40px; height: 150px'></p><p style='width: 40px'></p>", 50, "red | red white")]
    [InlineData("display: flex; flex-flow: row wrap; gap: 20px; row-rule: 10px solid red", "<p style='width: 100px; height: 30px'></p><p style='width: 100px; height: 30px'></p><p style='width: 100px; height: 30px'></p>", 50, "white red white | white")]
    public void GapsHaveRulesOnEachPage(string style, string content, int column, string expected)
    {
        Assert.Equal(expected, DescribeColumns($"<div style='{style}'>{content}</div>", column));
    }

    [Theory]
    [InlineData("table", "<thead><tr><td style='height: 10px; background: blue'><tbody><tr><td style='height: 60px; background: red'><tr><td style='height: 60px; background: lime'>", "blue red lime | blue lime white")]
    // If the table lacks a header, the rows just continue.
    [InlineData("table", "<tr><td style='height: 60px; background: red'><tr><td style='height: 60px; background: lime'>", "red lime | lime white")]
    [InlineData("table style='border-collapse: collapse'", "<tr><td style='height: 130px; border: 10px solid red'>", "red white | white red white")]
    public void TablesContinue(string tag, string content, string expected)
    {
        Assert.Equal(expected, DescribeColumns($"<{tag} cellspacing=0 cellpadding=0 width=100>{content}</table>", 50));
    }

    [Fact]
    public void BackgroundOfTheDocumentFillsThePages()
    {
        const string Html = "<style>@page { margin: 20px; background: yellow; border: 10px solid blue; @top-center { content: ''; background: pink } } body { background: lime }</style>";
        const string Pink = "<style>@page { @top-center { background: rgb(255 0 255) } }</style>";
        Assert.Equal("pink blue lime blue yellow", DescribeColumns(Html + Pink, 50));
    }

    [Fact]
    public void PdfFileContainsAllPages()
    {
        using var stream = new System.IO.MemoryStream();
        PdfWriter.Write(stream, Print("<p style='height: 250px'></p>", true), cancellationToken: TestContext.Current.CancellationToken);
        var text = System.Text.Encoding.Latin1.GetString(stream.ToArray());
        Assert.StartsWith("%PDF", text);
        Assert.Contains("/Count 3", text);
    }

    [Theory]
    // The boxes in the margins are behind the page or in front of it, depending on their index.
    [InlineData("@page { margin: 20px; background: yellow; @top-center { content: ''; margin-bottom: -20px; height: 40px; background: blue } }", "blue lime yellow")]
    [InlineData("@page { margin: 20px; background: yellow; @top-center { content: ''; margin-bottom: -20px; height: 40px; background: blue; z-index: -1 } }", "blue lime yellow")]
    [InlineData("@page { margin: 20px; background: yellow; background-clip: content-box; border-radius: 10px }", "yellow lime yellow")]
    [InlineData("@page { margin: 20px; outline: 10px solid blue }", "white blue lime blue white")]
    // Only the content of a hidden page is visible.
    [InlineData("@page { margin: 20px; border: 10px solid blue; background: yellow; visibility: hidden }", "white")]
    public void PageHasPartsAroundItsContent(string rule, string expected)
    {
        Assert.Equal(expected, DescribeColumns($"<style>{rule} body {{ background: lime }}</style>", 50));
    }

    [Theory]
    [InlineData("upright", 100, 50, "red", "white")]
    [InlineData("rotate-left", 50, 100, "white", "red")]
    [InlineData("rotate-right", 50, 100, "red", "white")]
    public void PageCanTurn(string orientation, int width, int height, string firstColor, string lastColor)
    {
        // The red box is at the top left of the page before the turn.
        var settings = new PaperSettings(new PageDefaults(100, 50, 0, 0, 0, 0, false));
        var html = $"<style>@page {{ page-orientation: {orientation} }}</style><p style='width: 50px; height: 50px; background: red'></p>";
        var page = Assert.Single(Print(html, true, settings));
        Assert.Equal(width, page.Size.Width.ToSingle());
        Assert.Equal(height, page.Size.Height.ToSingle());
        Assert.Equal(firstColor, GetColor(page, 5, 5));
        Assert.Equal(lastColor, GetColor(page, width - 5, height - 5));
    }

    // Half of a turn must not make the page wider by a rounding error, because everything would
    // shrink then.
    [Fact]
    public void TurnedBoxKeepsItsWidth()
    {
        Assert.Equal(2, Print("<p style='height: 200px; transform: rotate(180deg)'></p>", true).Length);
    }

    // A clip would only hide the text of the other pages, and somebody could still copy it from a
    // PDF file.
    [Fact]
    public void PagesOnlyContainTheirOwnText()
    {
        // The box hangs over the end of the first page, so the second one contains a part of the
        // first.
        const string Html = "<p style='font: 20px/50px sans-serif; position: relative'>aaa<br>bbb<br>cccc<br>dddd"
            + "<b style='position: absolute; top: 60px; left: 90px; width: 5px; height: 60px; background: red'></b></p>";
        var pages = Print(Html, true);
        Assert.Equal([3, 3], CountGlyphs(pages[0]));
        Assert.Equal([4, 4], CountGlyphs(pages[1]));
        Assert.Equal("red", GetColor(pages[1], 92, 10));
    }

    // SkiaSharp puts complete fonts into the file, and most of them have more than 300 kilobytes.
    [Fact]
    public void PdfFileOnlyContainsUsedGlyphs()
    {
        const int MaximumSize = 40_000;
        using var stream = new System.IO.MemoryStream();
        PdfWriter.Write(stream, Print("<p style='font: 20px Arial'>Hello <b>bold</b> <i>world</i></p>", true), cancellationToken: TestContext.Current.CancellationToken);
        var text = System.Text.Encoding.Latin1.GetString(stream.ToArray());
        Assert.InRange(stream.Length, 1, MaximumSize);
        Assert.Contains("/FontFile2", text);
    }

    private static int[] CountGlyphs(PrintedPage page)
    {
        return [.. page.DisplayList.Steps.OfType<GlyphStep>().Select(static step => step.Glyphs.Glyphs.Length)];
    }

    private static ImmutableArray<PrintedPage> Print(string html, bool printsBackgrounds)
    {
        return Print(html, printsBackgrounds, new PaperSettings(new PageDefaults(PageSize, PageSize, 0, 0, 0, 0, false)));
    }

    private static ImmutableArray<PrintedPage> Print(string html, bool printsBackgrounds, PaperSettings settings)
    {
        const string StyleSheet = "<style>body, p { margin: 0 }</style>";
        var cancellationToken = TestContext.Current.CancellationToken;
        var document = new HtmlParser(new HtmlParserOptions())
            .ParseDocument("<!DOCTYPE html>" + StyleSheet + html, cancellationToken)
            .Document;
        var environment = new StyleEnvironment(DocumentPaginator.CreateMedia(settings), fonts: PageRenderer.CreateMeasurer());
        using var renderer = new PageRenderer(document, environment);
        return renderer.RenderPages(settings, printsBackgrounds, out _, cancellationToken);
    }

    // Each run of pixels with the same color counts once.
    private static string DescribeColumns(string html, int column)
    {
        return string.Join(" | ", Print(html, true).Select(page => DescribeColumn(page, column)));
    }

    private static string DescribeColumn(PrintedPage page, int column)
    {
        using var bitmap = Draw(page);
        var colors = new List<string>();
        for (var y = 0; y < PageSize; y++)
        {
            var color = FindName(bitmap.GetPixel(column, y));
            if (colors.Count == 0 || colors[^1] != color)
            {
                colors.Add(color);
            }
        }

        return string.Join(' ', colors);
    }

    private static string GetColor(PrintedPage page, int x, int y)
    {
        using var bitmap = Draw(page);
        return FindName(bitmap.GetPixel(x, y));
    }

    private static string FindName(SKColor color)
    {
        return ColorNames.GetValueOrDefault((uint)color, "other");
    }

    private static SKBitmap Draw(PrintedPage page)
    {
        var bitmap = new SKBitmap(PageSize, PageSize, SKColorType.Bgra8888, SKAlphaType.Premul);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        SkiaPainter.Draw(canvas, page.DisplayList);
        return bitmap;
    }
}
