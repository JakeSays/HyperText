using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Drawing;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Css.ObjectModel;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout.Geometry;
using HyperText.Layout.Loading;
using HyperText.Layout.Positions;
using HyperText.Painting.Display;
using HyperText.Painting.Loading;
using HyperText.Painting.Pages;
using HyperText.Painting.Printing;
using HyperText.Painting.Recoloring;
using HyperText.Painting.Skia;
using HyperText.Style;
using HyperText.Style.Environment;
using HyperText.Style.Rules;
using SkiaSharp;

namespace HyperText.Painting;

/// <summary>
/// Lays out and draws a document that is not in a control, for example on a server. The class finds
/// the places of elements and texts, and creates pictures and PDF files.
/// </summary>
/// <remarks>
/// <para>
/// The layout happens when something needs it for the first time, and again after changes of the
/// document. All places are in CSS pixels, and start at the upper left corner of the document.
/// Animations look as if they were finished.
/// </para>
/// <para>
/// This class never loads anything itself. Images, style sheets and fonts at other URIs count as
/// missing until <see cref="LoadResources" /> gets them from the application.
/// </para>
/// <para>
/// A document can only have one object of this class at a time. Like the document, it is for a
/// single thread. Several documents can have different threads at the same time.
/// </para>
/// </remarks>
public sealed class DocumentRenderer : IDisposable
{
    private readonly RenderingLimits _limits;
    private readonly PageRenderer _renderer;
    private readonly StyleReader _styles;
    private readonly EditableSheets _sheets;
    private DocumentRenderOptions _options;
    private FontSettings _fonts;
    private FontRendering _fontRendering;
    private FontMeasurer _measurer;

    // The source of the last files, which printing uses as well
    private ResourceProvider? _resourceProvider;

    // The result of the last layout, or null if there is none for the current options
    private RenderedPage? _page;
    private PagePlaces? _places;
    private bool _isLoading;
    private bool _isDisposed;

    /// <summary>The document.</summary>
    public Document Document { get; }

    /// <summary>
    /// The size of the whole document in CSS pixels. It can be larger or smaller than the window. A
    /// box outside the window, for example after a long word, belongs to it, but nothing on the
    /// left of the document or above it.
    /// </summary>
    public SizeF ContentSize
    {
        get
        {
            var size = UpdatePage(CancellationToken.None).Size;
            return new SizeF(ToCssPixels(size.Width.ToSingle()), ToCssPixels(size.Height.ToSingle()));
        }
    }

    /// <summary>Connects the layout with a document.</summary>
    /// <param name="document">
    /// The document. If it refers to files with relative URIs, it needs a URI itself.
    /// </param>
    /// <param name="options">
    /// The window and the settings of the user, or null for the default of each.
    /// </param>
    /// <param name="limits">The limits for the document, or null for the default of each.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A size in the options is not possible.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A control or another object already uses the document.
    /// </exception>
    public DocumentRenderer(Document document, DocumentRenderOptions? options = null, RenderingLimits? limits = null)
    {
        _options = options?.Copy() ?? new DocumentRenderOptions();
        CheckOptions(_options);
        StyleEngine.PrepareDocument(document);
        Document = document;
        _limits = limits ?? RenderingLimits.Default;
        _fonts = CreateFonts(_options);
        _fontRendering = CreateFontRendering(_options);
        _measurer = PageRenderer.CreateMeasurer(_fonts, _fontRendering);
        _renderer = new PageRenderer(document, CreateEnvironment(), _fonts, _fontRendering, _limits);
        _renderer.Images.HasStillImages = true;
        _renderer.Images.IsBlocking = true;
        _renderer.Fonts.IsBlocking = true;
        _styles = new StyleReader(_renderer.Styles, _options.DefaultFontFamily);
        _sheets = new EditableSheets(_renderer.Styles);
        UseOptions();
    }

    /// <summary>
    /// Ends the connection with the document. After that, another object can use it.
    /// </summary>
    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _renderer.Dispose();
            StyleEngine.ClearStyles(Document);
        }
    }

    /// <summary>Changes the window or the settings of the user.</summary>
    /// <param name="options">
    /// The new options. Later changes of this object do not have an effect.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A size in the options is not possible.
    /// </exception>
    public void ChangeOptions(DocumentRenderOptions options)
    {
        CheckState();
        CheckOptions(options);
        _options = options.Copy();
        var fonts = CreateFonts(_options);
        var fontRendering = CreateFontRendering(_options);
        if (!fonts.Equals(_fonts) || !fontRendering.Equals(_fontRendering))
        {
            // A new measurer makes the styles start again.
            _fonts = fonts;
            _fontRendering = fontRendering;
            _measurer = PageRenderer.CreateMeasurer(fonts, fontRendering);
        }

        UseOptions();
        _renderer.ChangeEnvironment(CreateEnvironment(), _fonts, _fontRendering);
        Invalidate();
    }

    /// <summary>
    /// Requests all images, style sheets and fonts of the document from the application. This
    /// includes files that are only necessary because of others, for example an image in a style
    /// sheet. After changes of the document, another call requests what is new.
    /// </summary>
    /// <remarks>
    /// The layout happens in the background, and the provider runs on the current thread. Until the
    /// task ends, nobody can use the document or this object.
    /// </remarks>
    /// <param name="provider">Supplies the files.</param>
    /// <param name="cancellationToken">Ends the work early. What is missing stays missing.</param>
    /// <returns>
    /// Whether the work was canceled, or whether a layout lasted longer than
    /// <see cref="RenderingLimits.MaximumLoadTime" />. Missing files do not have an effect on the
    /// result.
    /// </returns>
    public async Task<LoadOutcome> LoadResources(ResourceProvider provider, CancellationToken cancellationToken = default)
    {
        CheckState();
        _resourceProvider = provider;
        _isLoading = true;
        try
        {
            _renderer.Images.IsBlocking = false;
            _renderer.Fonts.IsBlocking = false;
            var loader = new ResourceLoader(_renderer, provider.LoadSafely);
            loader.ForgetFailures();
            Invalidate();
            bool hasNewFiles;
            do
            {
                using var limit = new CancellationTokenSource(_limits.MaximumLoadTime);
                using var preparation = CancellationTokenSource.CreateLinkedTokenSource(limit.Token, cancellationToken);
                var token = preparation.Token;
                try
                {
                    await Task.Run(() => Render(token));
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return cancellationToken.IsCancellationRequested
                        ? LoadOutcome.Canceled
                        : LoadOutcome.TimedOut;
                }

                hasNewFiles = await loader.LoadMissingFiles(cancellationToken);
                if (hasNewFiles)
                {
                    Invalidate();
                }
            }
            while (hasNewFiles);

            return cancellationToken.IsCancellationRequested
                ? LoadOutcome.Canceled
                : LoadOutcome.Complete;
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>
    /// Lays out the document for its current state. This is only necessary to cancel the work for a
    /// large document. All other methods do it themselves.
    /// </summary>
    /// <param name="cancellationToken">Cancels the work.</param>
    /// <exception cref="OperationCanceledException">The work was canceled.</exception>
    public void Update(CancellationToken cancellationToken)
    {
        UpdatePage(cancellationToken);
    }

    /// <summary>
    /// Finds the place of an element, like <c>getBoundingClientRect</c> in browsers.
    /// </summary>
    /// <param name="element">
    /// The element. Its place includes its padding and its border, but not its margin.
    /// </param>
    /// <returns>
    /// The smallest rectangle around the element after all transformations. It is null if the
    /// element does not have a box, for example because of <c>display: none</c>.
    /// </returns>
    public RectangleF? FindBounds(Element element)
    {
        var page = UpdatePage(CancellationToken.None);
        return ToRectangle(BlockPlaceFinder.Find(page.Tree, page.Root, element) ?? PagePlaces.Unite(FindPlaces().Find(element)));
    }

    /// <summary>
    /// Finds the place of the content between two positions, for example of a word.
    /// </summary>
    /// <param name="range">A range in the document.</param>
    /// <returns>
    /// The smallest rectangle around the content, or null if nothing of it has a place.
    /// </returns>
    /// <exception cref="ArgumentException">The range is in another document.</exception>
    public RectangleF? FindBounds(AbstractDomRange range)
    {
        return ToRectangle(PagePlaces.UniteContent(FindInRange(range)));
    }

    /// <summary>
    /// Finds the places of all parts of an element, like <c>getClientRects</c> in browsers. An
    /// element in a text has a part in each line, and a box in columns has one in each column.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The rectangles. The list is empty if the element does not have a box.</returns>
    public ImmutableArray<RectangleF> FindRectangles(Element element)
    {
        return ToRectangles(FindPlaces().Find(element));
    }

    /// <summary>
    /// Finds the places of all texts and elements between two positions. A text has a rectangle in
    /// each line. For an element that is completely between them, this is its box, and the elements
    /// inside it do not count.
    /// </summary>
    /// <param name="range">A range in the document.</param>
    /// <returns>The rectangles.</returns>
    /// <exception cref="ArgumentException">The range is in another document.</exception>
    public ImmutableArray<RectangleF> FindRectangles(AbstractDomRange range)
    {
        return ToRectangles(FindInRange(range));
    }

    /// <summary>Finds the element at a point, like a click with the mouse.</summary>
    /// <param name="point">The point in CSS pixels.</param>
    /// <returns>
    /// The innermost element at the top, or null if the point is outside the document. Elements
    /// with <c>pointer-events: none</c> do not count. As in browsers, this is the root element
    /// where the document is empty.
    /// </returns>
    public Element? FindElement(PointF point)
    {
        var page = UpdatePage(CancellationToken.None);
        var place = new Vector2(point.X, point.Y) * (float)_options.PixelRatio;
        var window = FindWindowSize();
        var isInside = place.X >= 0
            && place.Y >= 0
            && place.X < float.Max(window.Width.ToSingle(), page.Size.Width.ToSingle())
            && place.Y < float.Max(window.Height.ToSingle(), page.Size.Height.ToSingle());
        return isInside
            ? PageHitTester.Find(page, place).Element ?? Document.DocumentElement
            : null;
    }

    /// <summary>
    /// Finds the value of a CSS property, like <see cref="DocumentStyles.GetValue" />.
    /// </summary>
    /// <remarks>
    /// In contrast to <see cref="DocumentStyles" />, rules in <c>@container</c> have an effect. The
    /// value still does not contain results of the layout, so a width of <c>auto</c> stays as it
    /// is. The method <see cref="FindBounds(Element)" /> finds the size.
    /// </remarks>
    /// <param name="element">
    /// An element of the document. It can also be one with <c>display: none</c>.
    /// </param>
    /// <param name="property">The name of a property, a shorthand or a variable.</param>
    /// <returns>The value as text.</returns>
    /// <exception cref="ArgumentException">
    /// The element is not in the document, or the property does not exist.
    /// </exception>
    public string GetValue(Element element, string property)
    {
        UpdatePage(CancellationToken.None);
        return _styles.GetValue(element, property);
    }

    /// <summary>
    /// Finds the value of a property for a part of an element, like
    /// <see cref="DocumentStyles.FindPartValue" />.
    /// </summary>
    /// <param name="element">An element of the document.</param>
    /// <param name="part">The name of the part, for example <c>::before</c>.</param>
    /// <param name="property">The name of a property, a shorthand or a variable.</param>
    /// <returns>
    /// The value as text, or null if the style sheets lack rules for this part of the element.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// The element is not in the document, or the property does not exist.
    /// </exception>
    public string? FindPartValue(Element element, string part, string property)
    {
        UpdatePage(CancellationToken.None);
        return _styles.FindPartValue(element, part, property);
    }

    /// <summary>
    /// Finds all style sheets of the document, so that the application can read and change their
    /// rules. The next picture or place already contains the result of a change.
    /// </summary>
    /// <remarks>
    /// The result contains <c>&lt;style&gt;</c> elements, files of <c>&lt;link&gt;</c> elements,
    /// and files that other style sheets import, if <see cref="LoadResources" /> loaded them. An
    /// imported one is directly in front of the one that imports it.
    /// </remarks>
    /// <returns>
    /// The style sheets in the order of the document, whether they apply to this window or not.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The document is still loading its files.
    /// </exception>
    public ImmutableArray<StyleSheet> FindStyleSheets()
    {
        CheckState();
        return _sheets.FindAll();
    }

    /// <summary>
    /// Creates a picture of the whole document. It is at least as wide as the window, and as high
    /// as the content. One CSS pixel has the number of pixels in
    /// <see cref="DocumentStyleOptions.PixelRatio" />.
    /// </summary>
    /// <returns>
    /// The bytes of a PNG file. If the document has more pixels than
    /// <see cref="RenderingLimits.MaximumImagePixelCount" />, the end of it is missing.
    /// </returns>
    public byte[] CreatePng()
    {
        var page = UpdatePage(CancellationToken.None);
        var width = Math.Max(1, (int)float.Ceiling(LayoutUnit.Max(FindWindowSize().Width, page.Size.Width).ToSingle()));
        var height = Math.Max(1, (int)float.Ceiling(page.Size.Height.ToSingle()));
        var maximumHeight = Math.Max(1, _limits.MaximumImagePixelCount / width);
        return Encode(page, new Rectangle(0, 0, width, (int)Math.Min(height, maximumHeight)));
    }

    /// <summary>
    /// Creates a picture of a part of the document, for example of the place of an element. What is
    /// outside the document is transparent.
    /// </summary>
    /// <param name="area">
    /// The area in CSS pixels. If it ends between two pixels of the picture, the picture includes
    /// both.
    /// </param>
    /// <returns>The bytes of a PNG file.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The area is empty, or has more pixels than
    /// <see cref="RenderingLimits.MaximumImagePixelCount" />.
    /// </exception>
    public byte[] CreatePng(RectangleF area)
    {
        var ratio = _options.PixelRatio;
        var left = Math.Floor(area.Left * ratio);
        var top = Math.Floor(area.Top * ratio);
        var width = Math.Ceiling(area.Right * ratio) - left;
        var height = Math.Ceiling(area.Bottom * ratio) - top;
        if (!(width > 0 && height > 0 && width * height <= _limits.MaximumImagePixelCount))
        {
            throw new ArgumentOutOfRangeException(nameof(area), area, "A picture with this size is not possible.");
        }

        return Encode(UpdatePage(CancellationToken.None), new Rectangle((int)left, (int)top, (int)width, (int)height));
    }

    /// <summary>
    /// Draws a part of the document into memory. An application can use this for its own bitmaps.
    /// </summary>
    /// <param name="area">
    /// The area in pixels of the picture. One CSS pixel has the number of them in
    /// <see cref="DocumentStyleOptions.PixelRatio" />.
    /// </param>
    /// <param name="pixels">
    /// The address of the first pixel. Each pixel has four bytes: blue, green, red and alpha. If it
    /// is partly transparent, the colors are already multiplied with alpha.
    /// </param>
    /// <param name="rowBytes">The number of bytes from one row to the next one.</param>
    public void Draw(Rectangle area, nint pixels, int rowBytes)
    {
        var page = UpdatePage(CancellationToken.None);
        PictureWriter.Draw(area, pixels, rowBytes, SKColors.Transparent, canvas => SkiaPainter.Draw(canvas, page.DisplayList));
    }

    /// <summary>
    /// Lays out the document in pages, for example for a PDF file. This happens in the background
    /// with a copy of the document, so the application can go on using the original.
    /// </summary>
    /// <param name="options">The paper and the like, or null for the default options.</param>
    /// <param name="cancellationToken">
    /// Cancels the preparation. The result is empty in this case.
    /// </param>
    /// <returns>The pages.</returns>
    public async Task<PaginatedDocument> Paginate(PrintOptions? options = null, CancellationToken cancellationToken = default)
    {
        CheckState();
        var usedOptions = options ?? new PrintOptions();
        var settings = new PrintableDocument("")
        {
            ResourceProvider = _resourceProvider,
            ShowImagePlaceholders = _options.ShowImagePlaceholders,
            DefaultFontFamily = _options.DefaultFontFamily,
            SystemFontFamily = _options.SystemFontFamily,
            DefaultFontSize = _options.DefaultFontSize,
            UserStyleSheet = _options.UserStyleSheet,
            FieldTexts = _options.FieldTexts,
            Limits = _limits,
        };
        var copy = DocumentCopier.Copy(Document, usedOptions.SelectionOnly);
        using var printer = new DocumentPrinter(copy, true, settings, usedOptions);
        printer.CopyFiles(_renderer.Fonts, _renderer.Images, _renderer.Styles.ExternalSheets);
        return await printer.Run(cancellationToken);
    }

    private static void CheckOptions(DocumentRenderOptions options)
    {
        options.CreateMedia();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.PixelRatio);
    }

    private static FontSettings CreateFonts(DocumentRenderOptions options)
    {
        return new FontSettings(options.DefaultFontFamily, systemInterface: options.SystemFontFamily);
    }

    private static FontRendering CreateFontRendering(DocumentRenderOptions options)
    {
        return FontRendering.Default.Adapt((float)options.PixelRatio);
    }

    private static PaintColor CreateColor(Color color)
    {
        const float Maximum = byte.MaxValue;
        return new PaintColor(new Vector3(color.R, color.G, color.B) / Maximum, color.A / Maximum);
    }

    private StyleEnvironment CreateEnvironment()
    {
        return new StyleEnvironment(_options.CreateMedia(), null, _measurer, (float)_options.DefaultFontSize, zoom: (float)_options.PixelRatio);
    }

    private void UseOptions()
    {
        var isRecolored = _options is { UseDarkColors: true, UnsupportedDarkMode: UnsupportedDarkMode.Recolor };
        _renderer.DarkPalette = isRecolored
            ? new DarkPalette(CreateColor(Color.FromArgb(byte.MaxValue, _options.DarkBackground)), CreateColor(Color.FromArgb(byte.MaxValue, _options.DarkText)))
            : null;
        _renderer.PaperColor = _options.Background is { } background
            ? CreateColor(background)
            : null;
        _renderer.ScrollbarKind = _options.ScrollBars;
        _renderer.Texts = _options.FieldTexts;
        _renderer.Images.HasPlaceholders = _options.ShowImagePlaceholders;
        _renderer.Styles.ChangeUserSheet(_options.UserStyleSheet);
        _styles.DefaultFontFamily = _options.DefaultFontFamily;
    }

    // The next layout creates all boxes again.
    private void Invalidate()
    {
        _renderer.InvalidateBoxes();
        _page = null;
        _places = null;
    }

    private void CheckState()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (_isLoading)
        {
            throw new InvalidOperationException("The document is still loading its files.");
        }
    }

    // The window in pixels of the screen
    private PhysicalSize FindWindowSize()
    {
        return new PhysicalSize(ToPixels(_options.Width), ToPixels(_options.Height));

        LayoutUnit ToPixels(double length)
        {
            return LayoutUnit.FromPixels((float)Math.Round(length * _options.PixelRatio));
        }
    }

    private RenderedPage UpdatePage(CancellationToken cancellationToken)
    {
        CheckState();
        return Render(cancellationToken);
    }

    private RenderedPage Render(CancellationToken cancellationToken)
    {
        if (_renderer.IsOutdated(cancellationToken) || _page is null)
        {
            // If the work is canceled, the old page does not fit anymore.
            _page = null;
            _places = null;
            var window = FindWindowSize();
            _page = _renderer.Render(window, window, cancellationToken);
        }

        return _page;
    }

    private static byte[] Encode(RenderedPage page, Rectangle area)
    {
        return PictureWriter.Encode(area, SKColors.Transparent, canvas => SkiaPainter.Draw(canvas, page.DisplayList));
    }

    private PagePlaces FindPlaces()
    {
        var page = UpdatePage(CancellationToken.None);
        return _places ??= new PagePlaces(page.Tree, page.Root, page.Shapes, page.Text);
    }

    private List<PaintRect> FindInRange(AbstractDomRange range)
    {
        return range.Start.Node.Document == Document
            ? FindPlaces().Find(range.Start, range.End)
            : throw new ArgumentException("The range is in another document.", nameof(range));
    }

    private RectangleF? ToRectangle(PaintRect? rect)
    {
        return rect is { } place
            ? ToRectangle(place)
            : null;
    }

    private ImmutableArray<RectangleF> ToRectangles(List<PaintRect> rects)
    {
        var result = ImmutableArray.CreateBuilder<RectangleF>(rects.Count);
        foreach (var rect in rects)
        {
            result.Add(ToRectangle(rect));
        }

        return result.MoveToImmutable();
    }

    private RectangleF ToRectangle(PaintRect rect)
    {
        return RectangleF.FromLTRB(ToCssPixels(rect.Left), ToCssPixels(rect.Top), ToCssPixels(rect.Right), ToCssPixels(rect.Bottom));
    }

    private float ToCssPixels(float length)
    {
        return (float)(length / _options.PixelRatio);
    }
}
