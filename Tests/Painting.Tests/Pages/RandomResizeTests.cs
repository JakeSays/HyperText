using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Changes the width of large random pages step by step, sometimes together with the scroll position
// and the content. In the end, the complete layout has to be equal to that of a new page.
public sealed class RandomResizeTests
{
    private const string StyleSheet = "<!DOCTYPE html><style>body { font: 14px/1.4 Arial; margin: 0 10px }"
        + " @media (max-width: 420px) { .narrow { padding: 12px } } .wide { width: 60vw }</style>";

    // With another measurer, all boxes would be new.
    private static readonly FontMeasurer Measurer = PageRenderer.CreateMeasurer();

    // Content whose layout depends on more than the width of the element itself
    private static readonly string[] Parts =
    [
        "<p>A paragraph with so many words that the number of its lines depends on the width of the window.</p>",
        "<h2>Title</h2>",
        "<ol><li>one<li>two with some more words that need another line<ul><li>inner</ul><li value=9>nine</ol>",
        "<pre style=\"overflow: auto\">a long line that does not fit into the window and gets a scroll bar below it, if the window is not wide\nend</pre>",
        "<table border=1><tr><td>a<td rowspan=2>some words in a cell with two rows<tr><td>longer text</table>",
        "<div style=\"float: left; width: 30%; height: 45px\">float</div>",
        "<div style=\"float: right; width: 90px\">a float with several lines</div><p>Text beside a floating box.</p>",
        "<div style=\"clear: both\"></div>",
        "<div style=\"display: flex\"><p>one</p><p>two words and a few more</p><div style=\"flex: 1\">three</div></div>",
        "<div style=\"display: grid; grid-template-columns: auto 1fr\"><div>a</div><p>b<br>c</p><div style=\"grid-column: span 2\">d</div></div>",
        "<div style=\"position: relative; top: 3px\">moved<b style=\"position: absolute; right: 0\">absolute</b></div>",
        "<div style=\"columns: 2\">Some words that need several lines in two columns <h3 style=\"column-span: all\">title</h3> and after it.</div>",
        "<div class=narrow>The padding depends on the width of the window.</div>",
        "<div class=wide>The width depends on that of the window, and so does the number of lines.</div>",
        "<div style=\"margin: 20px 5%\"><p>margins</p><p></p></div>",
        "<blockquote><p>A quotation</p><blockquote><p>in a quotation with enough words for a second line</p></blockquote></blockquote>",
        "<div style=\"transform: rotate(3deg)\">turned text with some words</div>",
        "<details open><summary>title</summary>content with a few words</details>",
        "<svg width=40 height=20><rect width=40 height=20 /></svg> beside a picture",
        "<div dir=rtl>\u05D0\u05D1\u05D2 text \u05D3\u05D4 and more words in both directions</div>",
        "<div style=\"overflow: hidden; height: 30px\">cut off text with so many words that they need more than two lines in the window</div>",
        "<hr>",
    ];

    [Fact]
    public void CompletePagesAreLikeNewOnes()
    {
        const int PageCount = 12;
        var incompleteCount = 0;
        for (var seed = 0; seed < PageCount; seed++)
        {
            incompleteCount += CheckPage(new Random(seed), seed);
        }

        // If a step changes which "@media" rules are valid, all boxes are new.
        Assert.True(incompleteCount >= PageCount, $"Only {incompleteCount} layouts have left out something.");
    }

    // The result is the number of steps that have left out distant boxes.
    private static int CheckPage(Random random, int seed)
    {
        const int PartCount = 400;
        const int StepCount = 6;
        var markup = StyleSheet + string.Concat(Enumerable.Range(0, PartCount).Select(_ => Parts[random.Next(Parts.Length)]));
        var document = Parse(markup);
        using var renderer = CreateRenderer(document, 500);
        var width = 500;
        var page = Render(renderer, width, null);
        var incompleteCount = 0;
        for (var i = 0; i < StepCount; i++)
        {
            if (random.Next(2) == 0)
            {
                var top = LayoutUnit.FromPixels(float.Round(page.Size.Height.ToSingle() * random.NextSingle()));
                renderer.VisibleArea = new PhysicalRect(new PhysicalOffset(LayoutUnit.Zero, top), CreateSize(width));
            }

            if (random.Next(3) == 0)
            {
                Change(document, random);
            }

            width = random.Next(300, 700);
            renderer.ChangeEnvironment(CreateEnvironment(width), new(), FontRendering.Default);
            page = Render(renderer, width, page);
            incompleteCount += page.IsComplete
                ? 0
                : 1;
        }

        page = Render(renderer, width, null);
        Assert.True(page.IsComplete);
        using var newRenderer = CreateRenderer(Parse("<!DOCTYPE html>" + document.DocumentElement!.OuterHtml), width);
        var newPage = Render(newRenderer, width, null);
        var difference = PageDescriber.FindDifference(newPage.Root, page.Root);
        Assert.True(difference is null, $"Page {seed} is different from a new one with a width of {width} pixels.\n{difference}");
        Assert.Equal(newPage.Size, page.Size);
        return incompleteCount;
    }

    private static void Change(Document document, Random random)
    {
        var elements = new List<Element>();
        foreach (var child in document.Body!.ChildNodes)
        {
            // The parser never puts a text directly into these elements.
            if (child is Element { Tag: not (HtmlTag.Hr or HtmlTag.Table) } block)
            {
                elements.Add(block);
            }
        }

        var element = elements[random.Next(elements.Count)];
        if (random.Next(2) == 0)
        {
            element.Remove();
        }
        else
        {
            element.AppendChild(document.CreateText(" and a few new words"));
        }

        // The parser never creates neighboring texts.
        document.Body.Normalize();
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
    }

    private static PageRenderer CreateRenderer(Document document, int width)
    {
        return new PageRenderer(document, CreateEnvironment(width));
    }

    private static StyleEnvironment CreateEnvironment(int width)
    {
        return new StyleEnvironment(new MediaEnvironment(width, 300), fonts: Measurer);
    }

    private static PhysicalSize CreateSize(int width)
    {
        return new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.FromPixels(300));
    }

    private static RenderedPage Render(PageRenderer renderer, int width, RenderedPage? lastPage)
    {
        var window = new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.Zero);
        return renderer.Render(window, CreateSize(width), TestContext.Current.CancellationToken, lastPage);
    }
}
