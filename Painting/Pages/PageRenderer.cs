using System;
using System.Threading;
using Std.Html.Css;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Display;
using Std.Html.Painting.Fonts;
using Std.Html.Painting.Images;
using Std.Html.Painting.Layers;
using Std.Html.Painting.Recoloring;
using Std.Html.Painting.Svg;
using Std.Html.Style;
using Std.Html.Style.Environment;
using Std.Html.Style.Images;
using Std.Html.Style.Values;

namespace Std.Html.Painting.Pages;

// Runs all stages for a document: styles, boxes, layout, and the list of drawing steps. Only one thread at a time can use
// it, because the document belongs to that thread as well.
internal sealed class PageRenderer : IDisposable
{
    private readonly Document _document;
    private readonly StyleEngine _engine;
    private readonly CssParserContext _parserContext;
    private readonly RenderingLimits _limits;

    // The boxes, or null if all of them have to be created again, for example because of other fonts
    private LayoutTree? _tree;

    // Whether the document has changed since the boxes were created. Most of them stay the same then.
    private bool _isTreeOutdated;

    // The state of the document for these boxes. An editor needs styles between two layouts, so the changes of styles alone do not
    // tell whether the boxes are still right.
    private long _changeCount;

    private FontSettings _fontSettings;
    private FontRendering _fontRendering;

    // Fonts depend on the size of the text, so every document has its own.
    private SkiaFontProvider _fonts;

    public ImageStore Images { get; }

    public StyleEngine Styles => _engine;

    // The colors for a document that lacks a dark design, or null to show such a document in its own colors
    public DarkPalette? DarkPalette { get; set; }

    // The environment needs a measurer with the same font settings, which "CreateMeasurer" returns.
    public PageRenderer(
        Document document,
        StyleEnvironment environment,
        FontSettings? fontSettings = null,
        FontRendering? fontRendering = null,
        RenderingLimits? limits = null)
    {
        _document = document;
        _limits = limits ?? RenderingLimits.Default;
        _fontSettings = fontSettings ?? new FontSettings();
        _fontRendering = fontRendering ?? FontRendering.Default;
        _fonts = CreateFonts();
        _engine = new StyleEngine(document, environment, _limits.Styles, _limits.StyleSheets);
        _parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            _limits.StyleSheets);
        Images = new ImageStore(document, new ImageSourceSelector(environment, _parserContext), CreateFileSettings(environment));
    }

    public static FontMeasurer CreateMeasurer(FontSettings? settings = null, FontRendering? rendering = null)
    {
        return new SkiaFontMeasurer(settings, rendering);
    }

    public void Dispose()
    {
        _engine.Dispose();
    }

    // Changes the size of the window, the zoom, the colors, or the fonts.
    public void ChangeEnvironment(StyleEnvironment environment, FontSettings fontSettings, FontRendering fontRendering)
    {
        var hasOtherFonts = !fontSettings.Equals(_fontSettings) || !fontRendering.Equals(_fontRendering);
        if (hasOtherFonts || environment.Zoom != _engine.Environment.Zoom)
        {
            // The old fonts have sizes that the text does not have anymore.
            _fontSettings = fontSettings;
            _fontRendering = fontRendering;
            _fonts = CreateFonts();
            _tree = null;
        }

        if (hasOtherFonts || !environment.HasSameDefaults(_engine.Environment))
        {
            Images.FileSettings = CreateFileSettings(environment);
            _tree = null;
        }

        _engine.ChangeEnvironment(environment);
        Images.Selector = new ImageSourceSelector(environment, _parserContext);
        _isTreeOutdated |= _tree?.InvalidateAdaptiveImages() is true;
    }

    // The next layout creates all boxes again, for example because an image has arrived.
    public void InvalidateBoxes()
    {
        _tree = null;
    }

    // Does everything that is necessary for the window with this size. The background covers at least the second size. Both are in
    // pixels of the screen.
    public RenderedPage Render(PhysicalSize window, PhysicalSize background, CancellationToken cancellationToken = default)
    {
        Images.CancellationToken = cancellationToken;
        if (_engine.Update(cancellationToken) is not StyleChange.None || _document.ChangeCount != _changeCount)
        {
            _isTreeOutdated = true;
        }

        _changeCount = _document.ChangeCount;
        if (_tree is null)
        {
            _tree = new LayoutTree(_engine, _fonts, Images, cancellationToken, keepsBoxes: true);
        }
        else if (_isTreeOutdated)
        {
            _tree.Update(cancellationToken);
        }

        _isTreeOutdated = false;
        var root = _tree.Layout(window, cancellationToken);
        var size = PageMeasurer.Measure(root);
        var visibleSize = new PhysicalSize(LayoutUnit.Max(background.Width, size.Width), LayoutUnit.Max(background.Height, size.Height));
        cancellationToken.ThrowIfCancellationRequested();
        var shapes = SvgScene.Create(_tree, root, _fonts, _limits);
        var list = DocumentPainter.Paint(_tree, root, shapes, visibleSize);
        BackdropMap? backdrops = null;
        if (DarkPalette is { } palette && !HasDarkDesign())
        {
            list = Recolorer.Convert(list, palette, _engine.Environment.Zoom, out backdrops);
        }

        return new RenderedPage(_tree, root, size, list, shapes, backdrops);
    }

    // Whether the author has chosen colors for dark applications.
    private bool HasDarkDesign()
    {
        return _document.DocumentElement is { } root
            && (_engine.GetStyle(root).Style.IsDark || (_engine.Environment.Media.IsDark && _engine.DependsOnColorScheme()));
    }

    // Renders an SVG file that is an image of another page. The window has whole pixels, in contrast to the image. Everything
    // outside of the drawing is transparent.
    public DisplayList RenderImage(PhysicalSize window, PhysicalSize imageSize, CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        _engine.Update(cancellationToken);
        var tree = new LayoutTree(_engine, _fonts, Images, cancellationToken, imageSize);
        var root = tree.Layout(window, cancellationToken);
        var shapes = SvgScene.Create(tree, root, _fonts, _limits);
        return DocumentPainter.Paint(tree, root, shapes, window);
    }

    private ImageFileSettings CreateFileSettings(StyleEnvironment environment)
    {
        return new ImageFileSettings(environment, _fontSettings, _fontRendering, _limits);
    }

    private SkiaFontProvider CreateFonts()
    {
        return new SkiaFontProvider(_fontSettings, _fontRendering);
    }
}
