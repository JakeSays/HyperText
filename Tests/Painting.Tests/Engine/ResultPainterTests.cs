using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout;
using HyperText.Parsing;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Engine;

// An application can draw a page with nothing but the result of the engine. The picture has to be
// the one of the renderer, so nothing is missing in the result, and the order is right.
public sealed class ResultPainterTests
{
    private const int Width = 400;
    private const int Height = 300;

    private static readonly FontCollection Fonts = new();

    [Theory]
    [InlineData("<h1>Title</h1><p>Some text with <b>bold</b>, <i>italic</i> and <a href=x>linked</a> words, which continue in the next line.")]
    [InlineData("<div style='background: silver; padding: 10px; border: 3px solid navy; margin: 5px'>Text<div style='background: yellow; height: 20px; margin-top: -10px'></div></div>")]
    // Boxes above and below each other
    [InlineData("<style>div { position: absolute; width: 60px; height: 60px }</style><div style='background: red; left: 10px; top: 10px; z-index: 1'>a</div>"
        + "<div style='background: lime; left: 30px; top: 30px'>b<div style='background: blue; left: 20px; z-index: -1'>c</div></div>"
        + "<div style='background: aqua; left: 50px; top: 20px; z-index: -1'>d</div><p>Text")]
    [InlineData("<div style='width: 80px; height: 50px; overflow: hidden; background: #eee'>Much more text than the box has room for, so that only a part of it is visible</div>")]
    // Transformations and opacity
    [InlineData("<div style='transform: translate(40px, 20px) scale(1.5); transform-origin: 0 0; width: 100px; background: gold'>Large<p style='opacity: 0.5'>half</div>")]
    [InlineData("<div style='opacity: 0.3; background: red; width: 100px'>a<div style='background: blue; margin-left: 50px'>b</div></div>")]
    // Tables with both kinds of borders
    [InlineData("<table style='border-spacing: 3px; border: 1px solid'><col style='background: pink'><tr style='background: #ff08'><td>a<td>b<tr><td colspan=2>c</table>")]
    [InlineData("<table style='border-collapse: collapse'><tr><td style='border: 2px solid red'>a<td style='border: 1px solid'>b<tr><th style='border: 1px solid blue'>c<td>d</table>")]
    [InlineData("<div style='columns: 3; column-rule: 2px solid green; column-gap: 20px'>Text in several columns, which has to break often enough to fill all of them<ul><li>one<li>two</ul></div>")]
    // Lines below, above and through the text, also with gaps
    [InlineData("<p style='text-decoration: underline red'>gypsum <s style='text-decoration-color: blue'>gone</s> <u style='text-decoration-thickness: 3px'>jumpy</u></p>")]
    [InlineData("<p style='text-decoration: overline underline; font-size: 30px'>quay</p><p style='text-decoration: underline double'>page</p>")]
    [InlineData("<p style='line-height: 2; text-emphasis: dot red'>marked text</p>")]
    [InlineData("<div style='writing-mode: vertical-rl; height: 120px'>vertical <u>text</u> <span style='text-orientation: upright'>up</span></div>")]
    [InlineData("<p dir=rtl>\u05E9\u05DC\u05D5\u05DD abc \u05E2\u05D5\u05DC\u05DD</p>")]
    [InlineData("<ruby>base<rt>small</ruby> <math><mfrac><mi>x</mi><mn>2</mn></mfrac><msqrt><mi>y</mi></msqrt></math>")]
    [InlineData("<ol><li>one<li>two</ol><ul><li>three<ul style='list-style: square'><li>four</ul></ul><details open><summary>five</summary>six</details>")]
    [InlineData("<style>p::first-line { color: red; background: yellow } p::first-letter { font-size: 40px; float: left }</style><p style='width: 150px'>The first letter is large, and so on</p>")]
    // Backgrounds of the page and dark colors
    [InlineData("<body style='background: beige; margin: 20px'><p>Text")]
    [InlineData("<style>:root { color-scheme: dark }</style><p>Text on a dark page <a href=x>link</a>")]
    [InlineData("<fieldset style='border: 2px solid'><legend>Title</legend>content</fieldset><hr style='border: 0; height: 2px; background: red'>")]
    [InlineData("<div style='display: grid; grid-template-columns: 50px 1fr; gap: 10px; background: #eee; row-rule: 1px solid; column-rule: 1px solid red'><p>a<p>b<p>c<p>d</div>")]
    [InlineData("<div style='display: flex; gap: 5px'><b style='flex: 1; background: tan'>a</b><b style='flex: 2; background: tan; order: -1'>b</b></div>")]
    // SVG images
    [InlineData("<svg width=200 height=100 viewBox='0 0 100 50'><rect x=5 y=5 width=40 height=30 fill=orange stroke=black stroke-width=2 /><path d='M50 10h20v20z' fill=green />"
        + "<text x=10 y=45 font-size=8>drawn</text><g transform='translate(70 5) scale(0.5)'><rect width=20 height=20 /></g></svg>")]
    [InlineData("<svg width=200 height=100><defs><marker id=m markerWidth=4 markerHeight=4 refX=2 refY=2><rect width=4 height=4 fill=red /></marker></defs>"
        + "<path d='M10 10H60V60' fill=none stroke=blue stroke-width=2 marker-start='url(#m)' marker-end='url(#m)' stroke-dasharray='8 4' /><use href=#t x=50 /><g id=t><rect y=70 width=9 height=9 /></g></svg>")]
    public async Task PictureIsTheSame(string markup)
    {
        using var renderer = new DocumentRenderer(Parse(markup), new DocumentRenderOptions { Width = Width, Height = Height });
        using var expected = CreateBitmap();
        renderer.Draw(new Rectangle(0, 0, Width, Height), expected.GetPixels(), expected.RowBytes);
        using var engine = new LayoutEngine(Parse(markup), Fonts);
        var page = await engine.Layout(new RectangleF(0, 0, Width, Height), TestContext.Current.CancellationToken);
        using var actual = CreateBitmap();
        using (var canvas = new SKCanvas(actual))
        {
            using var painter = new ResultPainter(canvas, engine, static _ => null);
            painter.Draw(page);
            Assert.Empty(painter.UnsupportedLooks);
        }

        Assert.Empty(FindDifferences(expected, actual));
    }

    // The rectangle can be anywhere on a larger picture.
    [Fact]
    public async Task PageCanStartAnywhere()
    {
        const string Markup = "<div style='background: lime; width: 50px; transform: rotate(90deg)'>Text</div><svg width=40 height=40 viewBox='0 0 10 10'><rect width=5 height=5 /></svg>";
        const int Left = 30;
        const int Top = 50;
        using var renderer = new DocumentRenderer(Parse(Markup), new DocumentRenderOptions { Width = Width, Height = Height });
        using var expected = CreateBitmap();
        renderer.Draw(new Rectangle(-Left, -Top, Width, Height), expected.GetPixels(), expected.RowBytes);
        using var engine = new LayoutEngine(Parse(Markup), Fonts);
        var page = await engine.Layout(new RectangleF(Left, Top, Width, Height), TestContext.Current.CancellationToken);
        using var actual = CreateBitmap();
        using (var canvas = new SKCanvas(actual))
        {
            using var painter = new ResultPainter(canvas, engine, static _ => null);
            painter.Draw(page);
        }

        Assert.Empty(FindDifferences(expected, actual, Left, Top));
    }

    // With several pixels of the screen for each CSS pixel, the application enlarges its canvas.
    [Fact]
    public async Task PageFitsToDensity()
    {
        const string Markup = "<div style='background: lime; border: 1.5px solid; width: 51.3px'>Text</div><p style='text-decoration: underline'>page</p>";
        const int Ratio = 2;
        using var renderer = new DocumentRenderer(Parse(Markup), new DocumentRenderOptions { Width = Width / Ratio, Height = Height / Ratio, PixelRatio = Ratio });
        using var expected = CreateBitmap();
        renderer.Draw(new Rectangle(0, 0, Width, Height), expected.GetPixels(), expected.RowBytes);
        using var engine = new LayoutEngine(Parse(Markup), Fonts, options: new LayoutOptions { PixelRatio = Ratio });
        var page = await engine.Layout(new RectangleF(0, 0, Width / Ratio, Height / Ratio), TestContext.Current.CancellationToken);
        using var actual = CreateBitmap();
        using (var canvas = new SKCanvas(actual))
        {
            canvas.Scale(Ratio);
            using var painter = new ResultPainter(canvas, engine, static _ => null) { Hinting = SKFontHinting.None };
            painter.Draw(page);
            Assert.Empty(painter.UnsupportedLooks);
        }

        Assert.Empty(FindDifferences(expected, actual));
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html>" + markup, TestContext.Current.CancellationToken).Document;
    }

    private static SKBitmap CreateBitmap()
    {
        return new SKBitmap(new SKImageInfo(Width, Height, SKColorType.Bgra8888, SKAlphaType.Premul));
    }

    // The places of the first pixels with clearly different colors. Soft edges can differ a little.
    private static List<string> FindDifferences(SKBitmap expected, SKBitmap actual, int left = 0, int top = 0)
    {
        const int Tolerance = 50;
        const int MaximumCount = 10;
        var result = new List<string>();
        for (var y = top; y < Height; y++)
        {
            for (var x = left; x < Width && result.Count < MaximumCount; x++)
            {
                var first = expected.GetPixel(x, y);
                var second = actual.GetPixel(x, y);
                if (Math.Abs(first.Red - second.Red) > Tolerance || Math.Abs(first.Green - second.Green) > Tolerance || Math.Abs(first.Blue - second.Blue) > Tolerance)
                {
                    result.Add($"{x},{y}: {second} instead of {first}");
                }
            }
        }

        return result;
    }
}
