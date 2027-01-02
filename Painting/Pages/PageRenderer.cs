using System;
using System.Collections.Immutable;
using System.Numerics;
using System.Threading;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Fonts.Web;
using HyperText.Layout.Boxes;
using HyperText.Layout.Floats;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pages;
using HyperText.Layout.Pagination;
using HyperText.Layout.ScrollMarks;
using HyperText.Painting.Display;
using HyperText.Painting.Floats;
using HyperText.Painting.Images;
using HyperText.Painting.Layers;
using HyperText.Painting.Recoloring;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Environment;

namespace HyperText.Painting.Pages;

// Lays out a document and creates the list of drawing steps. Only one thread at a time can use it,
// because the document belongs to that thread as well.
internal sealed class PageRenderer : DocumentLayout
{
    private readonly Document _document;
    private readonly RenderingLimits _limits;
    private readonly SkiaDocumentFonts _fonts;

    // Creates the dark version of light pages. It is null until a page needs this.
    private PageRecolorer? _recolorer;

    // The settings of the owner, which do not contain the fonts of the document
    private StyleEnvironment _environment;

    public override ImageStore Images { get; }

    // The files of the fonts in the style sheets
    public WebFontStore Fonts => _fonts.Files;

    // The colors for a document that lacks a dark design, or null to show such a document in its
    // own colors
    public DarkPalette? DarkPalette { get; set; }

    // The color behind the document, or null for the usual one, which depends on its design
    public PaintColor? PaperColor { get; set; }

    // Another document above this one on paper, or null. The styles of the two do not affect each
    // other.
    public Document? Header { get; set; }

    // The environment needs a measurer with the same font settings, which "CreateMeasurer" returns.
    public PageRenderer(
        Document document,
        StyleEnvironment environment,
        FontSettings? fontSettings = null,
        FontRendering? fontRendering = null,
        RenderingLimits? limits = null)
        : this(document, environment, CreateFonts(document, environment, fontSettings, fontRendering, limits), limits ?? RenderingLimits.Default)
    {
    }

    private PageRenderer(Document document, StyleEnvironment environment, SkiaDocumentFonts fonts, RenderingLimits limits)
        : base(document, fonts, limits.LayoutLimits, ImageDecoder.Formats)
    {
        _document = document;
        _limits = limits;
        _environment = environment;
        _fonts = fonts;
        Images = new ImageStore(CreateSelector(environment), CreateFileSettings(environment), document)
        {
            HasReducedMotion = environment.Media.HasReducedMotion,
        };
    }

    public static FontMeasurer CreateMeasurer(FontSettings? settings = null, FontRendering? rendering = null)
    {
        return new SkiaFontMeasurer(settings, rendering);
    }

    // Changes the size of the window, the zoom, the colors, or the fonts.
    public void ChangeEnvironment(StyleEnvironment environment, FontSettings fontSettings, FontRendering fontRendering)
    {
        var hasOtherFonts = !fontSettings.Equals(_fonts.Settings) || !fontRendering.Equals(_fonts.Rendering);
        var hasSameDefaults = environment.HasSameDefaults(_environment);
        _environment = environment;
        _fonts.ChangeSettings(environment, fontSettings, fontRendering);
        var needsNewBoxes = hasOtherFonts || !hasSameDefaults;
        if (needsNewBoxes)
        {
            Images.FileSettings = CreateFileSettings(environment);
        }

        Images.HasReducedMotion = environment.Media.HasReducedMotion;
        ChangeEnvironment(environment, needsNewBoxes);
    }

    // Changes the clock of the animations in style sheets, which returns the seconds since the
    // start of the page. If the clock is null, which is the default, the page looks as if all of
    // them were finished. The number is the largest one of repetitions, or null if the style sheet
    // decides.
    public void ChangeClock(Func<double>? clock, int? maximumIterationCount = null)
    {
        Styles.ChangeClock(clock, maximumIterationCount);
        Images.PlaysAnimations = clock is not null;
        Images.MaximumIterationCount = maximumIterationCount;
    }

    // When the page looks different because of an animation, in seconds of the clock. It is not in
    // the future while an animation runs, and null if the page stays as it is.
    public double? FindNextAnimationTime()
    {
        return Styles.Animations.FindNextTime();
    }

    // Does everything that is necessary for the window with this size. The background covers at
    // least the second size. Both are in pixels of the screen. With the last page, boxes that are
    // far from the visible area can keep their layout from there, so that the result is not
    // complete.
    public RenderedPage Render(
        PhysicalSize window,
        PhysicalSize background,
        CancellationToken cancellationToken = default,
        RenderedPage? lastPage = null)
    {
        var page = Layout(window, background, cancellationToken, lastPage?.Root);
        var shapes = (SvgPaintScene)page.Shapes;
        var size = PageMeasurer.Measure(page.Root);
        if (!page.IsComplete && lastPage?.Size.Width <= lastPage?.Root.Size.Width)
        {
            // Lines for a wider window must not lead to a scroll bar.
            size = new PhysicalSize(LayoutUnit.Min(size.Width, window.Width), size.Height);
        }

        var visibleSize = new PhysicalSize(LayoutUnit.Max(background.Width, size.Width), LayoutUnit.Max(background.Height, size.Height));
        cancellationToken.ThrowIfCancellationRequested();
        var list = DocumentPainter.Paint(page.Tree, page.Root, shapes, visibleSize, PaperColor);
        BackdropMap? backdrops = null;
        if (DarkPalette is { } palette && !HasDarkDesign())
        {
            if (_recolorer?.IsUsable(palette, Styles.Environment.Zoom) is not true)
            {
                _recolorer = new PageRecolorer(palette, Styles.Environment.Zoom);
            }

            list = _recolorer.Convert(list, out backdrops);
        }

        return new RenderedPage(page, size, list, shapes, backdrops);
    }

    // Renders an SVG file that is an image of another page. The window has whole pixels, in
    // contrast to the image. The scale is the factor by which the other page distorts the result.
    // Everything outside the drawing is transparent.
    public DisplayList RenderImage(
        PhysicalSize window,
        PhysicalSize imageSize,
        SvgFileView view,
        Vector2 scale,
        CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        LayoutTree tree;
        BoxFragment root;
        SvgPaintScene shapes;
        var marks = new ScrollMarkStore();
        var passCount = 0;
        Styles.StartFrame();
        try
        {
            do
            {
                UpdateStyles(cancellationToken);
                tree = new LayoutTree(Styles, _fonts.Provider, Images, cancellationToken, imageSize, imagePart: view.Part)
                {
                    IsImage = true,
                    IsFrame = view.IsFrame,
                    ImageScale = scale,
                };
                Configure(tree);
                root = tree.Layout(window, cancellationToken);
                shapes = CreateScene(tree, root);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, marks, passCount));
        }
        finally
        {
            Styles.FinishFrame();
        }

        return DocumentPainter.Paint(tree, root, shapes, window);
    }

    // Renders the document for paper. The environment comes from "DocumentPaginator.CreateMedia"
    // with the same settings.
    public ImmutableArray<PrintedPage> RenderPages(
        PaperSettings settings,
        bool printsBackgrounds,
        out bool isIncomplete,
        CancellationToken cancellationToken = default)
    {
        Images.CancellationToken = cancellationToken;
        ChangeClock(null);
        UpdateStyles(cancellationToken);
        var fonts = _fonts.CreateProviderForPaper();
        using var headerStyles = Header is null
            ? null
            : CreateHeaderStyles(Header, cancellationToken);
        var headerTree = headerStyles is null
            ? null
            : new LayoutTree(headerStyles, new SkiaFontProvider(_fonts.Settings, _fonts.Rendering, keepsText: true), Images, cancellationToken);
        if (headerTree is not null)
        {
            Configure(headerTree);
        }

        LayoutTree tree;
        PageSequence sequence;
        SvgPaintScene shapes;
        var paper = PaperColors.CreateForPaper(printsBackgrounds);
        var marks = new ScrollMarkStore();
        var passCount = 0;
        Styles.StartFrame();
        try
        {
            do
            {
                UpdateStyles(cancellationToken);
                tree = new LayoutTree(Styles, fonts, Images, cancellationToken, header: headerTree, texts: Texts);
                Configure(tree);
                sequence = new DocumentPaginator(tree, settings).Paginate(cancellationToken);
                shapes = SvgPaintScene.Create(tree, sequence, _limits, paper);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, marks, passCount));
        }
        finally
        {
            Styles.FinishFrame();
        }

        isIncomplete = sequence.IsIncomplete;
        return PagePainter.Paint(shapes, sequence, cancellationToken);
    }

    protected override SvgPaintScene CreateScene(LayoutTree tree, BoxFragment root)
    {
        return SvgPaintScene.Create(tree, root, _limits);
    }

    protected override FloatShapeFactory CreateFloatShapes()
    {
        return new DrawnShapeCreator(_limits);
    }

    private static SkiaDocumentFonts CreateFonts(
        Document document,
        StyleEnvironment environment,
        FontSettings? settings,
        FontRendering? rendering,
        RenderingLimits? limits)
    {
        var usedLimits = limits ?? RenderingLimits.Default;
        var files = new WebFontStore(usedLimits.MaximumFontSize, usedLimits.MaximumFontVariantCount);
        return new SkiaDocumentFonts(
            document,
            environment,
            settings ?? new FontSettings(),
            rendering ?? FontRendering.Default,
            files,
            FontLibrary.Shared,
            usedLimits.MaximumCachedTextLength);
    }

    // Whether the author has chosen colors for dark applications.
    private bool HasDarkDesign()
    {
        return _document.DocumentElement is { } root
            && (Styles.GetStyle(root).Style.IsDark || (Styles.Environment.Media.IsDark && Styles.DependsOnColorScheme()));
    }

    private StyleEngine CreateHeaderStyles(Document header, CancellationToken cancellationToken)
    {
        // The background of the other document also fills the page behind the header, and it can be
        // dark.
        const string StyleSheet = "html { background: white }";
        var styles = new StyleEngine(
            header,
            _environment,
            _limits.Styles,
            _limits.StyleSheets,
            ImageDecoder.Formats);
        styles.ChangeUserSheet(StyleSheet);
        styles.Update(cancellationToken);
        return styles;
    }

    private ImageFileSettings CreateFileSettings(StyleEnvironment environment)
    {
        return new ImageFileSettings(environment, _fonts.Settings, _fonts.Rendering, _limits);
    }
}
