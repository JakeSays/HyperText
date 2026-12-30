using System.Collections.Generic;
using System.Threading;
using HyperText.Dom;
using HyperText.Dom.Focus;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Selectors;
using Xunit;

namespace HyperText.Painting.Tests.Outlines;

// The boxes have fixed sizes, so that the fonts of the computer do not matter.
public sealed class OutlineTests
{
    private const string Ring = "<style>body { margin: 0; font-size: 0; line-height: 0 } i { display: inline-block; width: 20px; height: 10px } a { outline: auto }</style>";

    // The ring consists of a white line and a dark one, each with a width of two pixels.
    [Fact]
    public void RingHasTwoLines()
    {
        var steps = FindOutlines("<style>body { margin: 20px }</style><div style='outline: auto; width: 100px; height: 30px'></div>");
        Assert.Equal(new PaintRect(19, 19, 121, 51), steps[0].Shape.Rect);
        Assert.Equal(PaintColor.White, steps[0].Color);
        Assert.Equal(new PaintRect(20, 20, 120, 50), steps[1].Shape.Rect);
        Assert.Equal(2, steps[1].Width);
        Assert.Equal(new CornerRadii(3), steps[1].Shape.Radii);
    }

    // The ring covers a part of the border.
    [Fact]
    public void RingIsOnBorder()
    {
        var steps = FindOutlines("<style>body { margin: 20px }</style><div style='outline: auto; border: 2px solid; width: 96px; height: 26px'></div>");
        Assert.Equal(new PaintRect(21, 21, 119, 49), steps[1].Shape.Rect);
    }

    // The ring around a link includes everything in it, even if this is higher than the line.
    [Fact]
    public void RingIncludesContent()
    {
        var steps = FindOutlines(Ring + "<a href='#x'><i></i></a>");
        Assert.Equal(new PaintRect(0, 0, 20, 10), steps[^1].Shape.Rect);
    }

    // Only a link also surrounds boxes that are somewhere else.
    [Fact]
    public void RingIncludesAbsoluteBoxes()
    {
        // The line of the text does not have a height, so it is at the bottom of the first box.
        const string Content = "<i></i><b style='position: absolute; left: 20px; top: -10px; width: 30px; height: 10px'></b>";
        var steps = FindOutlines(Ring + $"<a href='#x' style='position: relative'>{Content}</a>");
        Assert.Equal(new PaintRect(0, 0, 50, 10), steps[^1].Shape.Rect);
        var otherSteps = FindOutlines(Ring + $"<u style='position: relative; outline: auto'>{Content}</u>");
        Assert.Equal(new PaintRect(0, 0, 20, 10), otherSteps[^1].Shape.Rect);
    }

    // The link only needs boxes of its own while it displays the ring.
    [Fact]
    public void FocusDisplaysRing()
    {
        const string Markup = "<style>body { margin: 0 } i { display: inline-block; width: 20px; height: 10px }</style><p style='margin: 0; font-size: 0; line-height: 0'><a href='#x'><i></i></a> <a href='#y'><i></i></a></p>";
        var document = Parse(Markup);
        using var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
        Assert.Empty(FindOutlines(renderer));
        var links = document.QuerySelectorAll("a");
        links[1].Focus(new FocusOptions { IsFocusVisible = true });
        var rect = FindOutlines(renderer)[^1].Shape.Rect;
        Assert.Equal(22, rect.Width);
        Assert.True(rect.Left >= 19);
        links[1].Blur();
        Assert.Empty(FindOutlines(renderer));
        links[0].Focus(new FocusOptions { IsFocusVisible = false });
        Assert.Empty(FindOutlines(renderer));
    }

    // The window does not have the focus anymore.
    [Fact]
    public void RingDisappearsWithFocus()
    {
        var document = Parse(Ring + "<div tabindex='0' style='height: 10px'></div>");
        using var renderer = new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
        document.QuerySelector("div")!.Focus(new FocusOptions { IsFocusVisible = true });
        Assert.Equal(2, FindOutlines(renderer).Count);
        document.HasFocus = false;
        Assert.Empty(FindOutlines(renderer));
        document.HasFocus = true;
        Assert.Equal(2, FindOutlines(renderer).Count);
    }

    // Each of these rules leads to a visible line of one pixel at least.
    [Theory]
    [InlineData("outline-offset: 0.4px", 1)]
    [InlineData("outline-offset: -0.4px", -1)]
    [InlineData("outline-offset: 2.7px", 2)]
    [InlineData("outline-offset: -2.7px", -2)]
    public void DistanceIsWholePixel(string style, float expected)
    {
        var document = Parse($"<p style='{style}'>");
        using var styles = new StyleEngine(document, new StyleEnvironment(new MediaEnvironment()));
        Assert.Equal(expected, styles.GetStyle(document.QuerySelector("p")!).Style.Border.OutlineOffset);
    }

    private static List<OutlineStep> FindOutlines(string markup)
    {
        using var renderer = new PageRenderer(Parse(markup), new StyleEnvironment(new MediaEnvironment(), fonts: PageRenderer.CreateMeasurer()));
        return FindOutlines(renderer);
    }

    private static List<OutlineStep> FindOutlines(PageRenderer renderer)
    {
        var size = new PhysicalSize(LayoutUnit.FromPixels(800), LayoutUnit.FromPixels(600));
        return [.. renderer.Render(size, size).DisplayList.Steps.OfType<OutlineStep>()];
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions()).ParseDocument("<!DOCTYPE html>" + markup, CancellationToken.None).Document;
    }
}
