using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout.Placements;
using HyperText.Parsing;
using Xunit;

namespace HyperText.Layout.Tests.Engine;

// A document with an engine. Each letter of the font is a square of 10 pixels, whose lowest 2
// pixels are below the baseline. The body does not have a margin.
internal sealed class EnginePage : IDisposable
{
    private static readonly FontCollection Fonts = CreateFonts();

    public Document Document { get; }

    public LayoutEngine Engine { get; }

    public EnginePage(string markup, LayoutEngineHost? host = null, LayoutOptions? options = null, LayoutLimits? limits = null)
    {
        Document = Parse($"<!DOCTYPE html><style>body {{ margin: 0; font: 10px Ahem }}</style>{markup}");
        Engine = new LayoutEngine(Document, Fonts, host, options, limits);
    }

    public static Document Parse(string markup)
    {
        var document = new HtmlParser(new HtmlParserOptions()).ParseDocument(markup, TestContext.Current.CancellationToken).Document;
        document.Uri = "https://example.com/page.html";
        return document;
    }

    public static LayoutEngine CreateEngine(Document document)
    {
        return new LayoutEngine(document, Fonts);
    }

    // The rectangle as text, for example "8,16 100x20"
    public static string Describe(RectangleF? rect)
    {
        return rect is { } value
            ? string.Create(CultureInfo.InvariantCulture, $"{Round(value.X)},{Round(value.Y)} {Round(value.Width)}x{Round(value.Height)}")
            : "none";

        static double Round(float number)
        {
            // Adding zero removes the sign of a negative one.
            const int Digits = 3;
            return Math.Round(number, Digits) + 0.0;
        }
    }

    // All items except for the start and the end of groups, for example "Box a, Text a"
    public static string DescribeOrder(PageLayout page)
    {
        return string.Join(
            ", ",
            page.DrawingOrder
                .Where(static item => item.Group is null)
                .Select(static item => $"{item.Kind} {item.Placement.Element?.Id}{item.Placement.Part}".TrimEnd()));
    }

    public void Dispose()
    {
        Engine.Dispose();
    }

    public Element GetElement(string id)
    {
        return Document.FindById(id) ?? throw new ArgumentException($"The page does not contain an element \"{id}\".", nameof(id));
    }

    public Task<PageLayout> Layout(float width = 400, float height = 300)
    {
        return Layout(new RectangleF(0, 0, width, height), TestContext.Current.CancellationToken);
    }

    public Task<PageLayout> Layout(RectangleF area, CancellationToken cancellationToken)
    {
        return Engine.Layout(area, cancellationToken);
    }

    public string DescribeBounds(PageLayout page, string id)
    {
        return Describe(page.FindBounds(GetElement(id)));
    }

    public BoxPlacement FindBox(PageLayout page, string id)
    {
        return page.FindBoxes(GetElement(id)).First();
    }

    private static FontCollection CreateFonts()
    {
        var fonts = new FontCollection(includeInstalled: false);
        fonts.AddFile(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "TestData", "Fonts", "ahem.ttf")));
        return fonts;
    }
}
