using System.Collections.Generic;
using System.Threading;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Fuzzer;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Painting;
using HyperText.Painting.Layers;
using HyperText.Painting.Pages;
using HyperText.Painting.Svg;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;

namespace HyperText.Benchmarks;

// Measures the stages between a message and its first picture, and after a change of the window.
internal sealed class PageBenchmark
{
    private const int RoundCount = 3;
    private const int Width = 800;
    private const int OtherWidth = 500;
    private const int Height = 600;

    private readonly HtmlParser _parser = new(new HtmlParserOptions());

    // The glyphs of a font are usually known already, as in a program that displays many messages.
    private readonly SkiaFontProvider _fonts = new();

    public long ElementCount { get; private set; }

    // Elements with the same rules and the same parent share their style.
    public long StyleCount { get; private set; }

    // The message in a window, with places in it of the files that are missing
    public static PageRenderer CreateRenderer(Document document)
    {
        var environment = new StyleEnvironment(new MediaEnvironment(Width, Height), fonts: PageRenderer.CreateMeasurer());
        var renderer = new PageRenderer(document, environment);
        renderer.Images.IsBlocking = true;
        return renderer;
    }

    public static PhysicalSize CreateSize(int width)
    {
        return new PhysicalSize(LayoutUnit.FromPixels(width), LayoutUnit.FromPixels(Height));
    }

    public static RenderedPage Render(PageRenderer renderer, int width = Width)
    {
        var size = CreateSize(width);
        return renderer.Render(size, size, CancellationToken.None);
    }

    public StageClock Measure(Seed message)
    {
        var markup = HtmlDecoder.Decode(message.Bytes, message.Charset).Text;
        var clock = new StageClock();
        for (var round = 0; round < RoundCount; round++)
        {
            MeasureStages(markup, clock);
            MeasurePage(markup, clock);
        }

        return clock;
    }

    private void MeasureStages(string markup, StageClock clock)
    {
        clock.Start();
        var document = _parser.ParseDocument(markup, CancellationToken.None).Document;
        clock.End("parse");
        using var renderer = CreateRenderer(document);
        renderer.Styles.Update(CancellationToken.None);
        clock.End("styles");
        var tree = new LayoutTree(renderer.Styles, _fonts, renderer.Images, CancellationToken.None);
        clock.End("boxes");
        var root = tree.Layout(CreateSize(Width), CancellationToken.None);
        clock.End("layout");
        var shapes = SvgPaintScene.Create(tree, root, RenderingLimits.Default);
        DocumentPainter.Paint(tree, root, shapes, PageMeasurer.Measure(root));
        clock.End("display list");
    }

    private void MeasurePage(string markup, StageClock clock)
    {
        clock.Start();
        var document = _parser.ParseDocument(markup, CancellationToken.None).Document;
        using var renderer = CreateRenderer(document);
        Render(renderer);
        clock.End("all together");
        Render(renderer, OtherWidth);
        clock.End("other width");
        document.Body?.SetAttribute(HtmlAttribute.Style, "color: red");
        renderer.Styles.Update(CancellationToken.None);
        clock.End("change of styles");
        CountStyles(renderer);
    }

    private void CountStyles(PageRenderer renderer)
    {
        var styles = new HashSet<ComputedStyle>(ReferenceEqualityComparer.Instance);
        foreach (var node in renderer.Styles.Document.Descendants)
        {
            if (node is Element element)
            {
                ElementCount++;
                styles.Add(renderer.Styles.GetStyle(element).Style);
            }
        }

        StyleCount += styles.Count;
    }
}
