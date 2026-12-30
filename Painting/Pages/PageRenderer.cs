using System;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using System.Threading;
using HyperText.Css;
using HyperText.Dom;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Forms;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Pagination;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Sizing;
using HyperText.Layout.Styles;
using HyperText.Layout.Timelines;
using HyperText.Painting.Display;
using HyperText.Painting.Floats;
using HyperText.Painting.Fonts;
using HyperText.Painting.Fonts.Web;
using HyperText.Painting.Images;
using HyperText.Painting.Layers;
using HyperText.Painting.Planes;
using HyperText.Painting.Recoloring;
using HyperText.Painting.ScrollMarks;
using HyperText.Painting.Svg;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Images;
using HyperText.Style.Rules;
using HyperText.Style.Values;

namespace HyperText.Painting.Pages;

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

    // Which of several positions boxes beside anchors had in the last frame. This stays the same if all boxes are created again.
    private readonly PositionStore _positions = new();

    // The state of the document for these boxes. An editor needs styles between two layouts, so the changes of styles alone do not
    // tell whether the boxes are still right.
    private long _changeCount;

    // The settings of the owner, which do not contain the fonts of the document
    private StyleEnvironment _environment;
    private FontSettings _fontSettings;
    private FontRendering _fontRendering;

    // Fonts depend on the size of the text, so every document has its own.
    private SkiaFontProvider _fonts;

    // The fonts of the style sheets, and the settings for all other fonts
    private WebFontCollection _webFonts;
    private bool _hasFontRules;

    // The measurer of the owner, and the same one together with the fonts of the document. A new one would mean that all styles have changed.
    private SkiaFontMeasurer? _baseMeasurer;
    private SkiaFontMeasurer? _measurer;

    // The block with the caret of the editor, or null
    private Element? _caretElement;

    // The state of the rules and of the files for these fonts, or null if they have to be created again
    private StyleDefinitions? _fontDefinitions;
    private int _fontChangeCount;

    public ImageStore Images { get; }

    // The files of the fonts in the style sheets
    public WebFontStore Fonts { get; }

    public StyleEngine Styles => _engine;

    // The colors for a document that lacks a dark design, or null to show such a document in its own colors
    public DarkPalette? DarkPalette { get; set; }

    // The color behind the document, or null for the usual one, which depends on its design
    public PaintColor? PaperColor { get; set; }

    // The look of the scroll bars in the page. Those of the window belong to the caller.
    public ScrollbarKind ScrollbarKind
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                _tree = null;
            }
        }
    }

    // The words that form fields contain in addition to the content of the document
    public FieldTexts Texts
    {
        get;
        set
        {
            if (value != field)
            {
                field = value;
                _tree = null;
            }
        }
    } = FieldTexts.English;

    // How far the user has scrolled the boxes
    public ScrollPositions ScrollPositions { get; } = new();

    // The scroll buttons and marks of the last layout, and which marks are the current ones
    public ScrollMarkStore ScrollMarks { get; } = new();

    // What the mouse does with one of the scroll bars in the page, or null
    public ScrollbarPointer? ScrollbarPointer { get; set; }

    // Another document above this one on paper, or null. The styles of the two do not affect each other.
    public Document? Header { get; set; }

    // The part of the page that the user sees, in pixels of the screen, or null for the start of the page. Animations can depend on it.
    public PhysicalRect? VisibleArea { get; set; }

    // Whether the page looks different after a change of the visible area.
    public bool DependsOnVisibleArea => _engine.Animations is { Clock: not null, DependsOnLayout: true } || _tree is { FollowsWindow: true };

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
        _environment = environment;
        Fonts = new WebFontStore(_limits.MaximumFontSize, _limits.MaximumFontVariantCount);
        _fontSettings = fontSettings ?? new FontSettings();
        _fontRendering = fontRendering ?? FontRendering.Default;
        _webFonts = CreateWebFonts(null);
        _fonts = CreateFonts();
        _engine = new StyleEngine(document, CreateEnvironment(), _limits.Styles, _limits.StyleSheets, ImageDecoder.Formats);
        _parserContext = new CssParserContext(
            document.Format is DocumentFormat.Html,
            document.Mode is DocumentMode.Quirks,
            _limits.StyleSheets);
        Images = new ImageStore(new ImageSourceSelector(environment, _parserContext, ImageDecoder.Formats), CreateFileSettings(environment), document)
        {
            HasReducedMotion = environment.Media.HasReducedMotion,
        };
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
        var hasSameDefaults = environment.HasSameDefaults(_environment);
        var hasOtherZoom = environment.Zoom != _environment.Zoom;
        _environment = environment;
        if (hasOtherFonts || hasOtherZoom)
        {
            // The old fonts have sizes that the text does not have anymore.
            _fontSettings = fontSettings;
            _fontRendering = fontRendering;
            _webFonts = CreateWebFonts(null);
            _hasFontRules = false;
            _fontDefinitions = null;
            _fonts = CreateFonts();
            _tree = null;
        }

        if (hasOtherFonts || !hasSameDefaults)
        {
            Images.FileSettings = CreateFileSettings(environment);
            _tree = null;
        }

        _engine.ChangeEnvironment(CreateEnvironment());
        Images.Selector = new ImageSourceSelector(environment, _parserContext, ImageDecoder.Formats);
        Images.HasReducedMotion = environment.Media.HasReducedMotion;
        _isTreeOutdated |= _tree?.InvalidateAdaptiveImages() is true;
    }

    // Changes the clock of the animations in style sheets, which returns the seconds since the start of the page. If the clock is null, which is the
    // default, the page looks as if all of them were finished. The number is the largest one of repetitions, or null if the style sheet decides.
    public void ChangeClock(Func<double>? clock, int? maximumIterationCount = null)
    {
        _engine.ChangeClock(clock, maximumIterationCount);
        Images.PlaysAnimations = clock is not null;
        Images.MaximumIterationCount = maximumIterationCount;
    }

    // When the page looks different because of an animation, in seconds of the clock. It is not in the future while an animation runs, and null if
    // the page stays as it is.
    public double? FindNextAnimationTime()
    {
        return _engine.Animations.FindNextTime();
    }

    // Tells the page which block contains the caret of the editor, or null. The lines of this block are complete, even if its style cuts off long ones. The result tells
    // whether the page looks different because of it.
    public bool ChangeCaretElement(Element? element)
    {
        if (element == _caretElement)
        {
            return false;
        }

        var previous = _caretElement;
        _caretElement = element;
        var hasNewLook = CutsLines(previous) | CutsLines(element);
        _isTreeOutdated |= hasNewLook;
        return hasNewLook;

        // Such a block needs another box.
        static bool CutsLines(Element? block)
        {
            if (block?.RenderingData is not ElementStyle { Style: { HasEllipsis: true, HasClippedOverflow: true } })
            {
                return false;
            }

            ElementStyle.InvalidateLayout(block);
            return true;
        }
    }

    // The next layout creates all boxes again, for example because an image has arrived.
    public void InvalidateBoxes()
    {
        _tree = null;
    }

    // Whether the document or its styles have changed since the last layout. This brings the styles up to date.
    public bool IsOutdated(CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        FindChanges(cancellationToken);
        return _tree is null || _isTreeOutdated;
    }

    // Does everything that is necessary for the window with this size. The background covers at least the second size. Both are in
    // pixels of the screen.
    public RenderedPage Render(PhysicalSize window, PhysicalSize background, CancellationToken cancellationToken = default)
    {
        Images.CancellationToken = cancellationToken;
        LayoutTree tree;
        BoxFragment root;
        SvgScene shapes;
        var passCount = 0;
        PhysicalRect? visibleArea = _engine.Animations.Clock is null
            ? null
            : VisibleArea ?? new PhysicalRect(default, background);
        _engine.StartFrame();
        try
        {
            do
            {
                tree = UpdateTree(cancellationToken);
                tree.VisibleArea = visibleArea;
                tree.WindowPosition = FindWindowPosition();
                tree.ScrollbarPointer = ScrollbarPointer;
                root = tree.Layout(window, cancellationToken);
                shapes = SvgScene.Create(tree, root, _fonts, _limits);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, ScrollMarks, passCount));
        }
        finally
        {
            _engine.FinishFrame();
            ScrollMarks.FinishFrame();
        }

        _positions.FinishFrame();
        ScrollPositions.FinishFrame();
        var size = PageMeasurer.Measure(root);
        var visibleSize = new PhysicalSize(LayoutUnit.Max(background.Width, size.Width), LayoutUnit.Max(background.Height, size.Height));
        cancellationToken.ThrowIfCancellationRequested();
        var list = DocumentPainter.Paint(tree, root, shapes, visibleSize, PaperColor);
        BackdropMap? backdrops = null;
        if (DarkPalette is { } palette && !HasDarkDesign())
        {
            list = Recolorer.Convert(list, palette, _engine.Environment.Zoom, out backdrops);
        }

        return new RenderedPage(tree, root, size, list, shapes, backdrops);
    }

    // Something else can be visible above the page, but the window of the page never starts before it.
    private PhysicalOffset FindWindowPosition()
    {
        var position = VisibleArea?.Offset ?? default;
        return new PhysicalOffset(LayoutUnit.Max(position.Left, LayoutUnit.Zero), LayoutUnit.Max(position.Top, LayoutUnit.Zero));
    }

    // Remembers whether the boxes are still right for the current state of the document.
    private void FindChanges(CancellationToken cancellationToken)
    {
        if (UpdateStyles(cancellationToken) is not StyleChange.None || _document.ChangeCount != _changeCount)
        {
            _isTreeOutdated = true;
        }

        _changeCount = _document.ChangeCount;
    }

    // The boxes for the current state of the document
    private LayoutTree UpdateTree(CancellationToken cancellationToken)
    {
        FindChanges(cancellationToken);
        if (_tree is null)
        {
            _tree = new LayoutTree(_engine, _fonts, Images, cancellationToken, keepsBoxes: true, texts: Texts)
            {
                Positions = _positions,
                ScrollPositions = ScrollPositions,
                ScrollbarKind = ScrollbarKind,
                CaretElement = _caretElement,
            };
            Configure(_tree);
        }
        else if (_isTreeOutdated)
        {
            _tree.CaretElement = _caretElement;
            _tree.Update(cancellationToken);
        }

        _isTreeOutdated = false;
        return _tree;
    }

    // Whether styles depend on the size of a container that has another size since the last layout. The size of a container never depends on its content,
    // so each pass finishes at least one more level of containers. Animations can also depend on the scroll position and on the size of the page, and so do scroll marks.
    // The shapes are those of the last layout.
    private bool NeedsLayout(LayoutTree tree, SvgScene shapes, ScrollMarkStore marks, int passCount)
    {
        tree.CreateShapeMeasurer = box => SvgShapeMeasurer.Create(box, shapes);
        return passCount < _limits.MaximumLayoutPassCount
            && (AnchoredStyles.Update(tree) | ContainerMeasurer.Update(tree) | TimelineMeasurer.Update(tree) | ScrollMarkUpdater.Update(tree, marks));
    }

    private void Configure(LayoutTree tree)
    {
        tree.MeasureOverflow = PageMeasurer.Measure;
        tree.MeasureContentArea = PageMeasurer.MeasureContentArea;
        tree.FloatShapes = new FloatShapeCreator(_limits);
        tree.Transforms = BoxTransforms.Instance;
        tree.MaximumColumnCount = _limits.MaximumColumnCount;
        tree.MaximumPositionCount = _limits.MaximumPositionCount;
    }

    // Whether the author has chosen colors for dark applications.
    private bool HasDarkDesign()
    {
        return _document.DocumentElement is { } root
            && (_engine.GetStyle(root).Style.IsDark || (_engine.Environment.Media.IsDark && _engine.DependsOnColorScheme()));
    }

    // The boxes of an SVG file whose elements another page uses. They never need a layout.
    public LayoutTree CreateTree(CancellationToken cancellationToken)
    {
        Images.CancellationToken = cancellationToken;
        UpdateStyles(cancellationToken);
        var tree = new LayoutTree(_engine, _fonts, Images, cancellationToken) { IsImage = true };
        Configure(tree);
        return tree;
    }

    // Renders an SVG file that is an image of another page. The window has whole pixels, in contrast to the image. The scale tells how much the other page
    // distorts the result. Everything outside the drawing is transparent.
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
        SvgScene shapes;
        var marks = new ScrollMarkStore();
        var passCount = 0;
        _engine.StartFrame();
        try
        {
            do
            {
                UpdateStyles(cancellationToken);
                tree = new LayoutTree(_engine, _fonts, Images, cancellationToken, imageSize, imagePart: view.Part)
                {
                    IsImage = true,
                    IsFrame = view.IsFrame,
                    ImageScale = scale,
                };
                Configure(tree);
                root = tree.Layout(window, cancellationToken);
                shapes = SvgScene.Create(tree, root, _fonts, _limits);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, marks, passCount));
        }
        finally
        {
            _engine.FinishFrame();
        }

        return DocumentPainter.Paint(tree, root, shapes, window);
    }

    // Renders the document for paper. The environment comes from "DocumentPaginator.CreateMedia" with the same settings.
    public ImmutableArray<PrintedPage> RenderPages(
        PaperSettings settings,
        bool printsBackgrounds,
        out bool isIncomplete,
        CancellationToken cancellationToken = default)
    {
        Images.CancellationToken = cancellationToken;
        ChangeClock(null);
        UpdateStyles(cancellationToken);
        var fonts = new SkiaFontProvider(_fontSettings, _fontRendering, _webFonts, true);
        using var headerStyles = Header is null
            ? null
            : CreateHeaderStyles(Header, cancellationToken);
        var headerTree = headerStyles is null
            ? null
            : new LayoutTree(headerStyles, new SkiaFontProvider(_fontSettings, _fontRendering, keepsText: true), Images, cancellationToken);
        if (headerTree is not null)
        {
            Configure(headerTree);
        }

        LayoutTree tree;
        PageSequence sequence;
        SvgScene shapes;
        var paper = PaperColors.CreateForPaper(printsBackgrounds);
        var marks = new ScrollMarkStore();
        var passCount = 0;
        _engine.StartFrame();
        try
        {
            do
            {
                UpdateStyles(cancellationToken);
                tree = new LayoutTree(_engine, fonts, Images, cancellationToken, header: headerTree, texts: Texts);
                Configure(tree);
                sequence = new DocumentPaginator(tree, settings).Paginate(cancellationToken);
                shapes = SvgScene.Create(tree, sequence, fonts, _limits, paper);
                passCount++;
            }
            while (NeedsLayout(tree, shapes, marks, passCount));
        }
        finally
        {
            _engine.FinishFrame();
        }

        isIncomplete = sequence.IsIncomplete;
        return PagePainter.Paint(shapes, sequence, cancellationToken);
    }

    private StyleEngine CreateHeaderStyles(Document header, CancellationToken cancellationToken)
    {
        // The background of the other document also fills the page behind the header, and it can be dark.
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
        return new ImageFileSettings(environment, _fontSettings, _fontRendering, _limits);
    }

    private SkiaFontProvider CreateFonts()
    {
        return new SkiaFontProvider(
            _fontSettings,
            _fontRendering,
            _webFonts,
            maximumCachedLength: _limits.MaximumCachedTextLength);
    }

    // The sizes of characters belong to the settings, because units such as "ex" depend on them.
    private StyleEnvironment CreateEnvironment()
    {
        if (_environment.Fonts is not SkiaFontMeasurer measurer)
        {
            return _environment;
        }

        if (_measurer is null || _baseMeasurer != measurer || !_measurer.Uses(_webFonts))
        {
            _baseMeasurer = measurer;
            _measurer = measurer.WithWebFonts(_webFonts);
        }

        return _environment.WithFonts(_measurer);
    }

    // Most documents do not have any rules for fonts. Their styles can still contain settings for installed fonts.
    private WebFontCollection CreateWebFonts(StyleDefinitions? definitions)
    {
        var context = new WebFontContext(
            _document,
            Fonts,
            FontLibrary.Shared,
            new FontPaletteSelector(definitions?.FontPalettes ?? [], new MediaValueContext(_environment)),
            new FontAlternates(definitions?.FontFeatures ?? []),
            _environment.Zoom);
        return new WebFontCollection(definitions?.Fonts ?? [], context);
    }

    // The style sheets define the fonts, and the fonts have an influence on the styles. So the styles are computed again after a change of the
    // fonts.
    private StyleChange UpdateStyles(CancellationToken cancellationToken)
    {
        var change = _engine.Update(cancellationToken);
        if (!UpdateFonts())
        {
            return change;
        }

        _engine.ChangeEnvironment(CreateEnvironment());
        _engine.Update(cancellationToken);
        return StyleChange.Layout;
    }

    // Finds the fonts of the style sheets again if the rules or the files have changed. The result tells whether the text can look different.
    private bool UpdateFonts()
    {
        var definitions = _engine.Definitions;
        var changeCount = Fonts.ChangeCount;
        if (changeCount == _fontChangeCount && _fontDefinitions is not null && HasSameFonts(definitions, _fontDefinitions))
        {
            _fontDefinitions = definitions;
            return false;
        }

        _fontDefinitions = definitions;
        _fontChangeCount = changeCount;
        var hasRules = !definitions.Fonts.IsEmpty || !definitions.FontFeatures.IsEmpty || !definitions.FontPalettes.IsEmpty;
        if (!hasRules && !_hasFontRules)
        {
            return false;
        }

        _hasFontRules = hasRules;
        _webFonts = CreateWebFonts(definitions);
        _fonts = CreateFonts();
        _tree = null;
        return true;
    }

    private static bool HasSameFonts(StyleDefinitions first, StyleDefinitions second)
    {
        return first == second
            || (first.Fonts.SequenceEqual(second.Fonts)
                && first.FontPalettes.SequenceEqual(second.FontPalettes)
                && first.FontFeatures.SequenceEqual(second.FontFeatures));
    }
}
