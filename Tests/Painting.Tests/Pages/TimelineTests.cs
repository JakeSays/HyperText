using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HyperText.Css;
using HyperText.Css.Selectors;
using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pagination;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Pagination;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Animations that depend on the scroll position and on the places of elements
public sealed class TimelineTests
{
    private const int Width = 400;
    private const int Height = 300;
    private const string Fade = "<!DOCTYPE html><style>body { margin: 0 } @keyframes fade { from { opacity: 0 } to { opacity: 1 } }</style>";

    // The rules of all documents in the test data
    private const string SharedRules = """
        body { margin: 0 }
        @keyframes k1 { from { opacity: 0 } to { opacity: 1 } }
        @keyframes k2 { entry 0% { opacity: 0 } entry 100% { opacity: 0.6 } exit 0% { opacity: 0.8 } exit 100% { opacity: 0.2 } }
        @keyframes k3 { 30% { margin-left: 100px } 60% { margin-left: 10px; opacity: 0.5 } }
        @keyframes k4 { from { height: 40px } to { height: 300px } }
        @keyframes k5 { cover 20% { margin-left: 50px } contain 50% { margin-left: 90px } 80% { opacity: 0.1 } }
        """;

    // Each line contains a document, and for several scroll positions the opacity, the left margin
    // and the height of all elements in Chrome 159.
    [Fact]
    public void ValuesAreThoseOfChrome()
    {
        const int DisplayedCount = 5;
        var differences = new List<string>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "TestData", "Timelines.txt")))
        {
            var fields = line.Split('\t');
            var expected = fields[1].Split("; ");
            var actual = Describe(fields[0], expected);
            for (var i = 0; i < expected.Length; i++)
            {
                if (!AreEqual(actual[i], expected[i]))
                {
                    differences.Add($"{fields[0]}\n    Chrome {expected[i]}\n    actual {actual[i]}");
                }
            }
        }

        Assert.True(differences.Count == 0, string.Join('\n', differences.Take(DisplayedCount)));
    }

    [Fact]
    public void OnlySomePagesDependOnVisibleArea()
    {
        Assert.False(DependsOnVisibleArea("<p id=t style='animation: fade 1s'></p>"));
        Assert.True(DependsOnVisibleArea("<p id=t style='animation: fade linear; animation-timeline: view()'></p>"));
        Assert.True(DependsOnVisibleArea("<p id=t style='animation: fade 1s; animation-trigger: --t play'></p>"));
    }

    // On paper, everything that appears during scrolling has to be visible, and nothing may be gone
    // already.
    [Theory]
    [InlineData("animation: fade linear both; animation-timeline: view(); animation-range: entry", "1")]
    [InlineData("animation: fade linear both reverse; animation-timeline: view(); animation-range: exit", "1")]
    [InlineData("animation: fade linear both; animation-timeline: scroll()", "0")]
    [InlineData("animation: fade 1s linear both; timeline-trigger: --t view(); animation-trigger: --t play-forwards play-backwards", "1")]
    [InlineData("animation: fade 1s linear both; timeline-trigger: --t view(); animation-trigger: --t play-backwards play-forwards", "0")]
    public void PaperDisplaysElementsInTheMiddle(string style, string expected)
    {
        var markup = $"{Fade}<div style='height: 900px'></div><p id=t style='{style}'>text</p>";
        var document = Parse(markup);
        var settings = new PaperSettings(new PageDefaults(Width, Height, 0, 0, 0, 0, false));
        using var printer = new PageRenderer(document, new StyleEnvironment(DocumentPaginator.CreateMedia(settings), fonts: PageRenderer.CreateMeasurer()));
        printer.RenderPages(settings, false, out _, TestContext.Current.CancellationToken);
        Assert.Equal(expected, FindOpacity(printer, document));

        // The same is true for a window if the host has switched animations off.
        document = Parse(markup);
        using var renderer = CreateRenderer(document);
        Render(renderer);
        Assert.Equal(expected, FindOpacity(renderer, document));
    }

    // The window has 300 pixels. The place of an element in an image also depends on the transforms
    // around it.
    [Theory]
    [InlineData("<rect id=t y=400 width=50 height=100 {0}/>", 100, "0")]
    [InlineData("<rect id=t y=400 width=50 height=100 {0}/>", 300, "0.5")]
    [InlineData("<rect id=t y=200 width=50 height=50 stroke=red stroke-width=50 transform='translate(0 200)' {0}/>", 275, "0.5")]
    [InlineData("<g transform='scale(2)'><svg y=100><g id=t {0}><rect y=100 width=50 height=50 /></g></svg></g>", 300, "0.5")]
    [InlineData("<foreignObject id=t y=400 width=50 height=100 {0}></foreignObject>", 300, "0.5")]
    [InlineData("<foreignObject y=300 width=50 height=200 style='overflow: visible'><div style='height: 100px'></div><div id=t {0}></div></foreignObject>", 250, "0.5")]
    [InlineData("<g transform='scale(2)'><foreignObject y=150 width=50 height=99 style='overflow: visible'><div style='height: 50px'></div><div id=t {0}></div></foreignObject></g>", 250, "0.5")]
    [InlineData("<foreignObject y=300 width=50 height=200><div style='height: 150px'></div><div id=t {0}></div></foreignObject>", 100, "0.25")]
    [InlineData("<use href='#r' y=400 id=t {0}/><defs><rect id=r width=50 height=100 /></defs>", 300, "0.5")]
    public void ShapesHavePlacesOfTheirOwn(string shape, int position, string expected)
    {
        const string Style = "style='animation: fade linear both; animation-timeline: view()'";
        var image = shape.Replace("{0}", Style, StringComparison.Ordinal);
        var document = Parse($"{Fade}<svg width=100 height=2000 style='display: block'>{image}</svg>");
        using var renderer = CreateRenderer(document);
        renderer.ChangeClock(static () => 0);
        var offset = new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(position));
        renderer.VisibleArea = new PhysicalRect(offset, new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height)));
        Render(renderer);

        Assert.Equal(expected, FindOpacity(renderer, document));
    }

    // The height of the element depends on its position, and the position depends on the height.
    // The page needs several frames for that.
    [Fact]
    public void AnimationCanChangeLengthOfItsTimeline()
    {
        const string Markup = "<style>@keyframes grow { from { height: 0 } to { height: 600px } }</style><div id=t style='animation: grow linear; animation-timeline: view()'></div>";
        const int MaximumFrameCount = 50;
        var document = Parse(Fade + Markup);
        using var renderer = CreateRenderer(document);
        renderer.ChangeClock(static () => 0);
        var frameCount = 0;
        do
        {
            Render(renderer);
            frameCount++;
        }
        while (renderer.FindNextAnimationTime() is not null && frameCount < MaximumFrameCount);

        Assert.InRange(frameCount, 2, MaximumFrameCount - 1);

        // A part of 300 / (300 + height) is finished, so the height is 300 pixels.
        var height = renderer.Styles.GetStyle(document.FindElementById("t")!).Style.GetResolvedValue(CssPropertyId.Height).ToString();
        Assert.InRange(ReadNumber(height), 299, 301);
    }

    private static bool DependsOnVisibleArea(string markup)
    {
        using var renderer = CreateRenderer(Parse(Fade + markup));
        renderer.ChangeClock(static () => 0);
        Render(renderer);
        return renderer.DependsOnVisibleArea;
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
    }

    private static PageRenderer CreateRenderer(Document document)
    {
        return new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(Width, Height), null, PageRenderer.CreateMeasurer()));
    }

    private static void Render(PageRenderer renderer)
    {
        var size = new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
        renderer.Render(size, size, TestContext.Current.CancellationToken);
    }

    private static string FindOpacity(PageRenderer renderer, Document document)
    {
        return renderer.Styles.GetStyle(document.FindElementById("t")!).Style.GetResolvedValue(CssPropertyId.Opacity).ToString();
    }

    // The test data contains the scroll positions in texts such as "at 0 150". The clock moves on
    // after each of them.
    private static List<string> Describe(string markup, string[] expected)
    {
        const string PositionStart = "at ";
        const double PauseTime = 0.2;
        const int FrameCount = 12;
        var document = Parse($"<!DOCTYPE html><style>{SharedRules}</style>{markup}");
        using var renderer = CreateRenderer(document);
        var time = 0.0;
        renderer.ChangeClock(() => time);
        Render(renderer);
        var descriptions = new List<string>();
        foreach (var text in expected)
        {
            if (!text.StartsWith(PositionStart, StringComparison.Ordinal))
            {
                continue;
            }

            var numbers = text.Split(' ');
            var offset = new PhysicalOffset(LayoutUnit.FromPixels((float)ReadNumber(numbers[1])), LayoutUnit.FromPixels((float)ReadNumber(numbers[2])));
            renderer.VisibleArea = new PhysicalRect(offset, new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height)));
            Render(renderer);
            time += PauseTime;
            for (var i = 0; i < FrameCount; i++)
            {
                Render(renderer);
            }

            descriptions.Add(text);
            AddElements(renderer, document, descriptions);
        }

        return descriptions;
    }

    private static void AddElements(PageRenderer renderer, Document document, List<string> descriptions)
    {
        foreach (var node in document.Descendants)
        {
            if (node is not Element element || element.GetAttribute("id") is not { } id)
            {
                continue;
            }

            var style = renderer.Styles.GetStyle(element);
            descriptions.Add($"{id} {Describe(style.Style)}");
            if (style.FindPseudoElement(CssPseudoElement.Before) is { } part && part.GetResolvedValue(CssPropertyId.Content).ToString() is not ("none" or "normal"))
            {
                descriptions.Add($"{id}::before {Describe(part)}");
            }
        }
    }

    private static string Describe(ComputedStyle style)
    {
        return $"{FindNumber(style, CssPropertyId.Opacity)} {FindNumber(style, CssPropertyId.MarginLeft)} {FindNumber(style, CssPropertyId.Height)}";
    }

    // Chrome computes the height after the layout, so a word such as "auto" only stands for a
    // missing number here.
    private static string FindNumber(ComputedStyle style, CssPropertyId property)
    {
        var text = style.GetResolvedValue(property).ToString().Replace("px", "", StringComparison.Ordinal);
        return double.TryParse(text, CultureInfo.InvariantCulture, out var number)
            ? number.ToString(CultureInfo.InvariantCulture)
            : "-";
    }

    private static double ReadNumber(string text)
    {
        return double.Parse(text.Replace("px", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);
    }

    private static bool AreEqual(string actual, string expected)
    {
        const double Tolerance = 0.004;
        const double RelativeTolerance = 0.002;
        var actualParts = actual.Split(' ');
        var expectedParts = expected.Split(' ');
        for (var i = 0; i < expectedParts.Length; i++)
        {
            var actualPart = actualParts[i];
            if (actualPart == expectedParts[i] || actualPart == "-")
            {
                continue;
            }

            var isNumber = double.TryParse(actualPart, CultureInfo.InvariantCulture, out var actualNumber)
                & double.TryParse(expectedParts[i], CultureInfo.InvariantCulture, out var expectedNumber);
            if (!isNumber || Math.Abs(actualNumber - expectedNumber) > Tolerance + (Math.Abs(expectedNumber) * RelativeTolerance))
            {
                return false;
            }
        }

        return true;
    }
}
