using System;
using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Pages;

// Styles that depend on the size of an element around them
public sealed class ContainerTests
{
    private const int Width = 400;
    private const int Height = 300;

    [Fact]
    public void ConditionDependsOnWidth()
    {
        const string Rules = "#outer { container-type: inline-size; } @container (width > 200px) { #a { width: 10px; } }";
        Assert.Equal("10px", FindWidth($"<style>{Rules}</style><div id=outer><p id=a></p></div>"));
        Assert.Equal("auto", FindWidth($"<style>{Rules}</style><div id=outer style=\"width: 200px\"><p id=a></p></div>"));
    }

    [Fact]
    public void ConditionDependsOnContentBox()
    {
        const string Rules = "#outer { container-type: size; width: 100px; height: 50px; border: 1px solid; padding: 5px; }";
        Assert.Equal("10px", FindWidth($"<style>{Rules} @container (width = 100px) and (height = 50px) {{ #a {{ width: 10px; }} }}</style><div id=outer><p id=a></p></div>"));
    }

    [Fact]
    public void NameSelectsContainer()
    {
        const string Markup = """
            <style>
                #outer { container: large / inline-size; width: 300px; }
                #inner { container: small / inline-size; width: 100px; }
                @container large (width > 200px) { #a { width: 10px; } }
                @container small (width > 200px) { #a { width: 20px; } }
                @container (width > 200px) { #a { width: 30px; } }
            </style>
            <div id=outer><div id=inner><p id=a></p></div></div>
            """;
        Assert.Equal("10px", FindWidth(Markup));
    }

    // Of all elements in a drawing, only the outermost one is a box.
    [Theory]
    [InlineData("<svg class=c><foreignObject width=100 height=100><p id=a></p></foreignObject></svg>", "10px")]
    [InlineData("<svg><foreignObject class=c width=100 height=100><p id=a></p></foreignObject></svg>", "auto")]
    [InlineData("<svg><foreignObject width=100 height=100><div class=c><p id=a></p></div></foreignObject></svg>", "10px")]
    public void ShapeIsNotAContainer(string markup, string expected)
    {
        const string Rules = ".c { container-type: size; width: 100px; height: 100px } @container (width = 100px) { #a { width: 10px } }";
        Assert.Equal(expected, FindWidth($"<style>{Rules}</style>{markup}"));
    }

    // Each container needs the size of the one around it, so three layouts are necessary for the
    // size of the last one.
    [Fact]
    public void NestedContainersNeedSeveralLayouts()
    {
        const string Markup = """
            <style>
                div { container-type: inline-size; }
                #one { width: 300px; }
                #two { width: 10px; }
                @container (width > 200px) { #two { width: 250px; } }
                @container (width = 250px) { #a { width: 10px; } }
            </style>
            <div id=one><div id=two><p id=a></p></div></div>
            """;
        Assert.Equal("10px", FindWidth(Markup));
        Assert.Equal("auto", FindWidth(Markup, new RenderingLimits(maximumLayoutPassCount: 2)));
    }

    [Fact]
    public void UnitsRelateToContainer()
    {
        const string Rules = "#outer { container-type: size; width: 200px; height: 80px; }";
        Assert.Equal("20px", FindWidth($"<style>{Rules} #a {{ width: 10cqw; }}</style><div id=outer><p id=a></p></div>"));
        Assert.Equal("8px", FindWidth($"<style>{Rules} #a {{ width: 10cqh; }}</style><div id=outer><p id=a></p></div>"));
        Assert.Equal("8px", FindWidth($"<style>{Rules} #a {{ width: 10cqmin; }}</style><div id=outer><p id=a></p></div>"));
    }

    [Fact]
    public void UnitsRelateToWindowWithoutContainer()
    {
        Assert.Equal("40px", FindWidth("<style>#a { width: 10cqw; }</style><p id=a></p>"));
    }

    [Fact]
    public void ConditionDependsOnVariable()
    {
        const string Rules = "@container style(--large: yes) { #a { width: 10px; } }";
        Assert.Equal("10px", FindWidth($"<style>{Rules}</style><div style=\"--large: yes\"><p id=a></p></div>"));
        Assert.Equal("auto", FindWidth($"<style>{Rules}</style><div style=\"--large: no\"><p id=a></p></div>"));
    }

    [Fact]
    public void ConditionCanBePartOfFunction()
    {
        const string Rules = "#outer { container-type: inline-size; } @function --size() { result: 5px; @container (width = 400px) { result: 10px; } }";
        Assert.Equal("10px", FindWidth($"<style>{Rules} #a {{ width: --size(); }}</style><div id=outer><p id=a></p></div>"));
    }

    // The size of an element that lacks containment depends on its content, so a condition cannot
    // use it.
    [Fact]
    public void InlineElementHasNoSize()
    {
        const string Rules = "#outer { container-type: inline-size; } @container (width >= 0px) { #a { width: 10px; } }";
        Assert.Equal("auto", FindWidth($"<style>{Rules}</style><span id=outer><b id=a></b></span>"));
    }

    [Fact]
    public void StylesFollowSizeOfWindow()
    {
        const string Markup = "<style>#outer { container-type: inline-size; } @container (width > 200px) { #a { width: 10px; } }</style><div id=outer><p id=a></p></div>";
        var document = Parse(Markup);
        using var renderer = CreateRenderer(document, null);
        Render(renderer, Width);
        Assert.Equal("10px", FindWidth(document));
        Render(renderer, 100);
        Assert.Equal("auto", FindWidth(document));
        Render(renderer, Width);
        Assert.Equal("10px", FindWidth(document));
    }

    [Fact]
    public void StylesFollowChangeOfContainer()
    {
        const string Markup = "<style>#outer { container-type: inline-size; } @container (width > 200px) { #a { width: 10px; } }</style><div id=outer><p id=a></p></div>";
        var document = Parse(Markup);
        using var renderer = CreateRenderer(document, null);
        Render(renderer, Width);
        document.FindElementById("outer")!.SetAttribute("style", "width: 100px");
        Render(renderer, Width);
        Assert.Equal("auto", FindWidth(document));
        document.FindElementById("outer")!.SetAttribute("style", "width: 201px");
        Render(renderer, Width);
        Assert.Equal("10px", FindWidth(document));
        document.FindElementById("outer")!.SetAttribute("style", "container-type: normal");
        Render(renderer, Width);
        Assert.Equal("auto", FindWidth(document));
    }

    private static string FindWidth(string markup, RenderingLimits? limits = null)
    {
        var document = Parse(markup);
        using var renderer = CreateRenderer(document, limits);
        Render(renderer, Width);
        return FindWidth(document);
    }

    private static string FindWidth(Document document)
    {
        var data = document.FindElementById("a")?.RenderingData as ElementStyle ?? throw new InvalidOperationException("The element does not have a style.");
        return data.Style.Box.Width.ToString();
    }

    private static Document Parse(string markup)
    {
        return new HtmlParser(new HtmlParserOptions())
            .ParseDocument($"<!DOCTYPE html><style>body {{ margin: 0; }}</style>{markup}", TestContext.Current.CancellationToken)
            .Document;
    }

    private static PageRenderer CreateRenderer(Document document, RenderingLimits? limits)
    {
        return new PageRenderer(document, new StyleEnvironment(new MediaEnvironment(Width, Height), fonts: PageRenderer.CreateMeasurer()), limits: limits);
    }

    private static void Render(PageRenderer renderer, int width)
    {
        var size = new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.FromPixels(Height));
        renderer.Render(size, size, TestContext.Current.CancellationToken);
    }
}
