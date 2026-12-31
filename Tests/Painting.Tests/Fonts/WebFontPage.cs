using System;
using System.Collections.Generic;
using System.Linq;
using HyperText.Fonts.Glyphs;
using HyperText.Fonts.Tests;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Inline;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style.Environment;
using Xunit;

namespace HyperText.Painting.Tests.Fonts;

// A page whose style sheets contain fonts. The test delivers the files.
internal sealed class WebFontPage : IDisposable
{
    private const string Reset = "<!DOCTYPE html><style>body { margin: 0; font: 20px/normal Arial } div, p { margin: 0 }</style>";
    private const int Width = 400;

    // The page is always higher than the window, so its size is that of the content.
    private const int Height = 1;

    private readonly PageRenderer _renderer;

    public WebFontPage(string markup, RenderingLimits? limits = null)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(Reset + markup, TestContext.Current.CancellationToken).Document;
        document.Uri = "https://example.com/";
        var environment = new StyleEnvironment(new MediaEnvironment(Width, Height), fonts: PageRenderer.CreateMeasurer());
        _renderer = new PageRenderer(document, environment, limits: limits);
    }

    public PageRenderer Renderer => _renderer;

    public void Dispose()
    {
        _renderer.Dispose();
    }

    public RenderedPage Render()
    {
        var size = new PhysicalSize(LayoutUnit.FromPixels(Width), LayoutUnit.FromPixels(Height));
        return _renderer.Render(size, size, TestContext.Current.CancellationToken);
    }

    // Displays the page and returns the last parts of the URIs of the fonts that it is missing.
    public string FindRequests()
    {
        const string Start = "https://example.com/";
        Render();
        return string.Join(' ', _renderer.Fonts.DequeueRequests().Select(static request => request.ResolvedUri.Replace(Start, "", StringComparison.Ordinal)));
    }

    public void Add(string name, byte[] file)
    {
        _renderer.Fonts.Add("https://example.com/" + name, file);
    }

    public void Add(string name)
    {
        Add(name, TestFonts.Load(name));
    }

    // Delivers all requests from the test data until the page is complete.
    public void AddAll()
    {
        const int RoundCount = 5;
        for (var i = 0; i < RoundCount; i++)
        {
            foreach (var name in FindRequests().Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                Add(name);
            }
        }
    }

    // The parts of the text with the same font, in the order of drawing.
    public List<GlyphBlock> FindBlocks()
    {
        return [.. Render().DisplayList.Steps.OfType<GlyphStep>().Select(static step => step.Glyphs)];
    }

    // The parts of the text in all lines, with their places
    public List<LineItem> FindTexts()
    {
        var texts = new List<LineItem>();
        AddTexts(Render().Root, texts);
        return texts;
    }

    // The names of the fonts
    public string FindFamilies()
    {
        return string.Join(' ', FindBlocks().Select(static block => block.Font.Face.Typeface.FamilyName));
    }

    // The width of the first letter, relative to the size of the text
    public float FindLetterWidth()
    {
        const float PartsPerPixel = 1 << 16;
        var block = FindBlocks()[0];
        return block.Font.GetAdvance(block.Glyphs[0]) / PartsPerPixel / block.Font.Size;
    }

    private static void AddTexts(BoxFragment box, List<LineItem> texts)
    {
        texts.AddRange(box.Lines.Where(static item => item.Kind is LineItemKind.Text));
        foreach (var child in box.Children)
        {
            AddTexts(child.Fragment, texts);
        }
    }
}
