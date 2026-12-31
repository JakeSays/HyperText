using System;
using System.Collections.Immutable;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using HyperText.Css.ObjectModel;
using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Layout.Loading;
using HyperText.Layout.Pages;
using HyperText.Layout.Placements;
using HyperText.Layout.Text;
using HyperText.Style;
using HyperText.Style.Rules;

namespace HyperText.Layout;

/// <summary>
/// Lays out a document in a rectangle. This class is for applications that draw a page themselves,
/// for example with their own graphics library: the result contains the place of everything on the
/// page, down to the glyphs, in the order for drawing.
/// </summary>
/// <remarks>
/// <para>
/// The fonts come from the class <c>FontCollection</c> in the library <c>HyperText.Fonts</c>. The
/// engine never loads anything itself, and requests all files from a
/// <see cref="LayoutEngineHost" />.
/// </para>
/// <para>
/// The places are those of a browser. Animations look as if they were finished, and all scroll
/// positions are at the start.
/// </para>
/// <para>
/// A document can only have one engine at a time. Like the document, the engine is for a single
/// thread. Several documents can have different threads at the same time.
/// </para>
/// </remarks>
public sealed class LayoutEngine : IDisposable
{
    private readonly LayoutLimits _limits;
    private readonly LayoutEngineHost? _host;
    private readonly MeasuredPage _page;
    private readonly StyleReader _styles;
    private readonly EditableSheets _sheets;

    // Null if the host is missing
    private readonly ResourceLoader? _loader;
    private LayoutOptions _options;

    // The size of the window for the styles, in CSS pixels
    private SizeF _windowSize;

    // The last layout with its rectangle, or null if there is none for the current options
    private LaidOutPage? _laidOutPage;
    private PageLayout? _result;
    private bool _isRunning;
    private bool _isDisposed;

    /// <summary>The document.</summary>
    public Document Document { get; }

    /// <summary>Connects the engine with a document.</summary>
    /// <param name="document">
    /// The document. If it refers to files with relative URIs, it needs a URI itself.
    /// </param>
    /// <param name="fonts">The fonts. Several engines can share them.</param>
    /// <param name="host">
    /// Supplies the files that the document refers to, or null. In that case, all files count as
    /// missing, unless the document contains them as data.
    /// </param>
    /// <param name="options">
    /// The settings of the user, or null for the default of each. Later changes of this object do
    /// not have an effect.
    /// </param>
    /// <param name="limits">The limits for the document, or null for the default of each.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A number in the options is not possible.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// A control or another object already uses the document.
    /// </exception>
    public LayoutEngine(Document document, FontSource fonts, LayoutEngineHost? host = null, LayoutOptions? options = null, LayoutLimits? limits = null)
    {
        // The size only matters until the first layout.
        const float FirstWidth = 800;
        const float FirstHeight = 600;
        _options = options?.Copy() ?? new LayoutOptions();
        _options.Check();
        StyleEngine.PrepareDocument(document);
        Document = document;
        _host = host;
        _limits = limits ?? LayoutLimits.Default;
        _windowSize = new SizeF(FirstWidth, FirstHeight);
        var environment = _options.CreateEnvironment(FirstWidth, FirstHeight);
        _page = new MeasuredPage(document, new PageSettings(fonts, environment, _options.DefaultFontFamily, host, _limits));
        _page.Images.IsBlocking = host is null;
        _page.DocumentFonts.IsBlocking = host is null;
        _loader = host is null
            ? null
            : new ResourceLoader(_page, host.LoadSafely);
        _styles = new StyleReader(_page.Styles, _options.DefaultFontFamily);
        _sheets = new EditableSheets(_page.Styles);
        UseOptions();
    }

    /// <summary>
    /// Ends the connection with the document. After that, another object can use it. Results of the
    /// engine stay valid.
    /// </summary>
    public void Dispose()
    {
        if (!_isDisposed)
        {
            _isDisposed = true;
            _page.Dispose();
            StyleEngine.ClearStyles(Document);
        }
    }

    /// <summary>
    /// Lays out the current state of the document. If files are missing, the engine requests them
    /// from the <see cref="LayoutEngineHost" />, and runs the layout again, until nothing is
    /// missing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The width of the rectangle is that of the window, in which the lines break. The height only
    /// counts for units such as <c>vh</c>, for percentages of the root element, for fixed boxes and
    /// for <c>@media</c>. Longer content continues below the rectangle. The position moves all
    /// places in the result.
    /// </para>
    /// <para>
    /// The engine only lays out what depends on the changes since the last call. While the task
    /// runs, nobody can use the document or this object. If the host is missing, the task is
    /// complete when the method returns.
    /// </para>
    /// </remarks>
    /// <param name="area">The rectangle in CSS pixels.</param>
    /// <param name="cancellationToken">
    /// Cancels the work. The engine stays usable, and the next call starts again.
    /// </param>
    /// <returns>The places of everything on the page.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The width is not larger than zero, the height is negative, or one of the numbers is
    /// infinite.
    /// </exception>
    /// <exception cref="OperationCanceledException">The work was canceled.</exception>
    public Task<PageLayout> Layout(RectangleF area, CancellationToken cancellationToken = default)
    {
        CheckState();
        var isPossible = float.IsFinite(area.X)
            && float.IsFinite(area.Y)
            && float.IsFinite(area.Width)
            && float.IsFinite(area.Height)
            && area is { Width: > 0, Height: >= 0 };
        if (!isPossible)
        {
            throw new ArgumentOutOfRangeException(nameof(area), area, "A layout in this rectangle is not possible.");
        }

        return Run(area, cancellationToken);
    }

    /// <summary>
    /// The next layout requests all files again that were not available, for example after the user
    /// has allowed remote images.
    /// </summary>
    public void ReloadResources()
    {
        CheckState();
        _loader?.ForgetFailures();
        Invalidate();
    }

    /// <summary>Changes the settings of the user. They apply to the next layout.</summary>
    /// <param name="options">
    /// The new options. Later changes of this object do not have an effect.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A number in the options is not possible.
    /// </exception>
    public void ChangeOptions(LayoutOptions options)
    {
        CheckState();
        options.Check();
        _options = options.Copy();
        ChangeEnvironment();
        UseOptions();
        Invalidate();
    }

    /// <summary>
    /// Finds the current value of a CSS property, like <see cref="DocumentStyles.GetValue" />.
    /// </summary>
    /// <remarks>
    /// In contrast to <see cref="DocumentStyles" />, rules in <c>@container</c> have an effect
    /// after a layout. The value still does not contain results of the layout, so a width of
    /// <c>auto</c> stays as it is. The method <see cref="PageLayout.FindBounds" /> finds the size.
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
        CheckState();
        return _styles.GetValue(element, property);
    }

    /// <summary>
    /// Finds the value of a CSS property for something in the result of a layout, for example the
    /// color of a text. The value is that at the time of the layout.
    /// </summary>
    /// <remarks>
    /// This also works for parts of an element such as <c>::before</c>, and for the first line of a
    /// block, whose texts can have other values than the element.
    /// </remarks>
    /// <param name="placement">A box, a text or another object in a result of this engine.</param>
    /// <param name="property">The name of a property, a shorthand or a variable.</param>
    /// <returns>
    /// The value as text. It is empty if the object does not have a style, which is only the case
    /// for the corner between two scroll bars.
    /// </returns>
    /// <exception cref="ArgumentException">The property does not exist.</exception>
    public string GetValue(Placement placement, string property)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        return placement.Style is { } style
            ? _styles.GetValue(style, property)
            : "";
    }

    /// <summary>
    /// Finds the value of a CSS property for an item of <see cref="PageLayout.DrawingOrder" />,
    /// like <see cref="GetValue(Placement, string)" />.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="property">The name of a property, a shorthand or a variable.</param>
    /// <returns>The value as text.</returns>
    /// <exception cref="ArgumentException">The property does not exist.</exception>
    public string GetValue(DrawingItem item, string property)
    {
        return GetValue(item.Placement, property);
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
        CheckState();
        return _styles.FindPartValue(element, part, property);
    }

    /// <summary>
    /// Finds all style sheets of the document, so that the application can read and change their
    /// rules. The next layout contains the result of a change.
    /// </summary>
    /// <remarks>
    /// The result contains <c>&lt;style&gt;</c> elements, files of <c>&lt;link&gt;</c> elements,
    /// and files that other style sheets import, if a layout has loaded them. An imported one is
    /// directly in front of the one that imports it.
    /// </remarks>
    /// <returns>
    /// The style sheets in the order of the document, whether they apply to this window or not.
    /// </returns>
    public ImmutableArray<StyleSheet> FindStyleSheets()
    {
        CheckState();
        return _sheets.FindAll();
    }

    private void CheckState()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
        if (_isRunning)
        {
            throw new InvalidOperationException("The last layout is not finished yet.");
        }
    }

    private void UseOptions()
    {
        _page.ScrollbarKind = _options.ScrollBars;
        _page.Texts = _options.FieldTexts;
        _page.Images.HasPlaceholders = _options.ShowImagePlaceholders;
        _page.Styles.ChangeUserSheet(_options.UserStyleSheet);
        _styles.DefaultFontFamily = _options.DefaultFontFamily;
    }

    // The next layout creates all boxes again.
    private void Invalidate()
    {
        _page.InvalidateBoxes();
        _laidOutPage = null;
        _result = null;
    }

    private void ChangeEnvironment()
    {
        _page.ChangeEnvironment(_options.CreateEnvironment(_windowSize.Width, _windowSize.Height), _options.DefaultFontFamily);
    }

    private async Task<PageLayout> Run(RectangleF area, CancellationToken cancellationToken)
    {
        _isRunning = true;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (area.Size != _windowSize)
            {
                _windowSize = area.Size;
                _laidOutPage = null;
                ChangeEnvironment();
            }

            var result = Update(area, cancellationToken);
            while (_loader is not null && await _loader.LoadMissingFiles(cancellationToken))
            {
                Invalidate();
                result = Update(area, cancellationToken);
            }

            if (cancellationToken.IsCancellationRequested)
            {
                // Some files may only count as missing because their requests were canceled, so the
                // next layout has to request them again.
                _loader?.ForgetFailures();
                Invalidate();
                throw new OperationCanceledException(cancellationToken);
            }

            return result;
        }
        finally
        {
            _isRunning = false;
        }
    }

    // The window in pixels of the screen
    private PhysicalSize FindWindow()
    {
        return new PhysicalSize(ToPixels(_windowSize.Width), ToPixels(_windowSize.Height));

        LayoutUnit ToPixels(double length)
        {
            return LayoutUnit.FromPixels((float)Math.Round(length * _options.PixelRatio));
        }
    }

    // The files that are still missing are only known after this, because the texts and images in
    // SVG images do not matter for the layout of the page itself.
    private PageLayout Update(RectangleF area, CancellationToken cancellationToken)
    {
        if (_page.IsOutdated(cancellationToken) || _laidOutPage is null)
        {
            // If the work is canceled, the old layout does not fit anymore.
            _laidOutPage = null;
            _result = null;
            _laidOutPage = _page.Layout(FindWindow(), cancellationToken);
        }

        if (_result is null || _result.Area != area)
        {
            _result = PageLayout.Create(_laidOutPage, FindWindow(), area, (float)_options.PixelRatio, _limits);
        }

        return _result;
    }
}
