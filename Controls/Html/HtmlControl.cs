using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HyperText.Controls.Editor;
using HyperText.Controls.Fields;
using HyperText.Controls.Viewer;
using HyperText.Dom;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Display;
using HyperText.Painting.Pages;
using ResourceProvider = HyperText.Painting.Loading.ResourceProvider;

namespace HyperText.Controls.Html;

/// <summary>
/// The common base of <see cref="HtmlViewer" /> and <see cref="HtmlEditor" />. It displays an HTML
/// document, for example an email message, and lets the user select, copy and search text.
/// </summary>
/// <remarks>
/// The control uses the width of its container and reports the height that it needs, so it is
/// usually inside a <see cref="ScrollViewer" />. It never loads anything from the internet, never
/// runs a script, and never opens a link. The host does all of this, or decides against it. The
/// application has to draw with Skia, which is the default of Avalonia.
/// </remarks>
public abstract partial class HtmlControl : Control
{
    private const double DefaultZoom = 1;
    private const double DefaultSize = 16;
    private const string DefaultFamily = "Times New Roman";

    // The size for a container that does not have one
    private protected const double FallbackWidth = 800;
    private const double FallbackHeight = 600;

    /// <summary>Defines the property <see cref="ResourceProvider" />.</summary>
    public static readonly StyledProperty<ResourceProvider?> ResourceProviderProperty =
        AvaloniaProperty.Register<HtmlControl, ResourceProvider?>(nameof(ResourceProvider));

    /// <summary>Defines the property <see cref="Zoom" />.</summary>
    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<HtmlControl, double>(nameof(Zoom), DefaultZoom, validate: IsPositive);

    /// <summary>Defines the property <see cref="DefaultFontFamily" />.</summary>
    public static readonly StyledProperty<string> DefaultFontFamilyProperty =
        AvaloniaProperty.Register<HtmlControl, string>(nameof(DefaultFontFamily), DefaultFamily);

    /// <summary>Defines the property <see cref="DefaultFontSize" />.</summary>
    public static readonly StyledProperty<double> DefaultFontSizeProperty =
        AvaloniaProperty.Register<HtmlControl, double>(nameof(DefaultFontSize), DefaultSize, validate: IsPositive);

    /// <summary>Defines the property <see cref="UserStyleSheet" />.</summary>
    public static readonly StyledProperty<string?> UserStyleSheetProperty =
        AvaloniaProperty.Register<HtmlControl, string?>(nameof(UserStyleSheet));

    /// <summary>Defines the property <see cref="Limits" />.</summary>
    public static readonly StyledProperty<HtmlLimits> LimitsProperty =
        AvaloniaProperty.Register<HtmlControl, HtmlLimits>(nameof(Limits), HtmlLimits.Default);

    /// <summary>Defines the property <see cref="HoveredLink" />.</summary>
    public static readonly DirectProperty<HtmlControl, string?> HoveredLinkProperty =
        AvaloniaProperty.RegisterDirect<HtmlControl, string?>(nameof(HoveredLink), viewer => viewer.HoveredLink);

    private LoadedDocument? _loadedDocument;
    private string? _hoveredLink;

    // The part of the container that the user sees, or zero if it is not known yet
    private Size _viewport;

    /// <summary>
    /// Supplies images and other files. If it is null, the control only displays what the message
    /// itself contains.
    /// </summary>
    public ResourceProvider? ResourceProvider
    {
        get => GetValue(ResourceProviderProperty);
        set => SetValue(ResourceProviderProperty, value);
    }

    /// <summary>The factor for the size of everything. The default is 1.</summary>
    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>
    /// The font for messages that do not choose one. The default is Times New Roman.
    /// </summary>
    public string DefaultFontFamily
    {
        get => GetValue(DefaultFontFamilyProperty);
        set => SetValue(DefaultFontFamilyProperty, value);
    }

    /// <summary>
    /// The size of the font for messages that do not choose one. The default is 16.
    /// </summary>
    public double DefaultFontSize
    {
        get => GetValue(DefaultFontSizeProperty);
        set => SetValue(DefaultFontSizeProperty, value);
    }

    /// <summary>
    /// A style sheet for every message, or null. Its rules have less weight than those of the
    /// message, except for important ones, which have more. For example,
    /// <c>body { font-family: Arial !important }</c> replaces the font of most messages.
    /// </summary>
    /// <remarks>
    /// The style sheet only changes how the control displays a message. A message from the editor
    /// never contains any of its rules.
    /// </remarks>
    public string? UserStyleSheet
    {
        get => GetValue(UserStyleSheetProperty);
        set => SetValue(UserStyleSheetProperty, value);
    }

    /// <summary>The limits for the next message.</summary>
    public HtmlLimits Limits
    {
        get => GetValue(LimitsProperty);
        set => SetValue(LimitsProperty, value);
    }

    /// <summary>
    /// The words that form fields contain in addition to the content of the message. A host
    /// replaces them to translate them.
    /// </summary>
    public FieldLabels FieldLabels
    {
        get;
        set
        {
            field = value;
            InvalidateMeasure();
            InvalidateVisual();
        }
    } = new();

    /// <summary>
    /// The URI of the link under the mouse, or null. An application should display it, because the
    /// text of a link can contain another URI.
    /// </summary>
    public string? HoveredLink
    {
        get => _hoveredLink;
        private set => SetAndRaise(HoveredLinkProperty, ref _hoveredLink, value);
    }

    /// <summary>
    /// The document of the current message, or null. A host can use it on the thread of the
    /// control.
    /// </summary>
    /// <remarks>
    /// In an <see cref="HtmlViewer" />, the host can also change the document. The page displays
    /// all changes with the next layout. In an <see cref="HtmlEditor" />, only commands may change
    /// it, because the user can undo them.
    /// </remarks>
    public Document? Document => _loadedDocument?.Document;

    private protected LoadedDocument? LoadedDocument => _loadedDocument;

    // Whether the user can fill out forms.
    private protected virtual bool FieldsEnabled => false;

    // Whether the document has not changed since the last layout.
    private bool IsPageUpToDate => _loadedDocument is { Document: { } document, Page: not null } && document.ChangeCount == _pageChangeCount;

    // What is on top of the page and of the selection, for example the caret
    private protected DisplayList? TopList
    {
        get;
        set
        {
            field = value;
            InvalidateVisual();
        }
    }

    /// <summary>The user activated a link. The host decides whether to open the URI.</summary>
    public event EventHandler<LinkEventArgs>? LinkActivated;

    static HtmlControl()
    {
        AffectsMeasure<HtmlControl>(ZoomProperty, DefaultFontFamilyProperty, DefaultFontSizeProperty, UserStyleSheetProperty);
        AffectsMeasure<HtmlControl>(ColorSchemeProperty, UnsupportedDarkModeProperty, DarkBackgroundProperty, DarkTextProperty);
        AffectsMeasure<HtmlControl>(PlayAnimationsProperty, AnimationLoopCountProperty);
        AffectsRender<HtmlControl>(PlayAnimationsProperty, AnimationLoopCountProperty);
        AffectsMeasure<HtmlControl>(OverlayScrollBarsProperty, ShowImagePlaceholdersProperty, UseCustomCursorsProperty);
        AffectsRender<HtmlControl>(OverlayScrollBarsProperty, ShowImagePlaceholdersProperty);
        AffectsRender<HtmlControl>(ZoomProperty, DefaultFontFamilyProperty, DefaultFontSizeProperty, UserStyleSheetProperty);
        AffectsRender<HtmlControl>(ColorSchemeProperty, UnsupportedDarkModeProperty, DarkBackgroundProperty, DarkTextProperty);
        ClipToBoundsProperty.OverrideDefaultValue<HtmlControl>(true);
        FocusableProperty.OverrideDefaultValue<HtmlControl>(true);
        AcceptMenuRequests();
    }

    private protected HtmlControl()
    {
        _animations = new AnimationPlayer(InvalidateVisual);
        _changeWatcher = new ChangeWatcher(OnNodeChanged);
        _frameTimer.Tick += (_, _) => DrawFrame();
        LayoutUpdated += (_, _) => OnLayoutUpdated();
        StartTouch();
    }

    /// <summary>Draws the visible part of the message.</summary>
    /// <param name="context">The target.</param>
    public override void Render(DrawingContext context)
    {
        if (_loadedDocument?.Page is { } page)
        {
            var area = new Rect(Bounds.Size);
            context.Custom(new PageDrawOperation(area, page.DisplayList, _markList, TopList, GetScaling(), _animations.Version));
            StartAnimations(_loadedDocument);
        }
    }

    /// <summary>Lays out the message for the width of the container.</summary>
    /// <param name="availableSize">The size of the container.</param>
    /// <returns>The size of the whole message.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        _settings = CreateSettings(availableSize.Width);
        if (_loadedDocument is null)
        {
            return default;
        }

        var page = RefreshPage(_loadedDocument, _settings);
        var scaling = _settings.Scaling;
        return new Size(
            Math.Max(_settings.Width, page.Size.Width.ToSingle() / scaling),
            page.Size.Height.ToSingle() / scaling);
    }

    /// <summary>Applies the settings that do not change the layout.</summary>
    /// <param name="change">The property and its values.</param>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectionColorProperty)
        {
            UpdateMarks();
        }
        else if (change.Property == PlayAnimationsProperty || change.Property == AnimationLoopCountProperty)
        {
            _animations.ChangeSettings(PlayAnimations, AnimationLoopCount);
        }
        else if (change.Property == UseCustomCursorsProperty)
        {
            _isCursorOutdated = true;
        }
    }

    /// <summary>Uses all of the place that the container assigns.</summary>
    /// <param name="finalSize">The size of the place.</param>
    /// <returns>The same size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        _displayedPage = _loadedDocument?.Page;
        _displayedScaling = _settings?.Scaling ?? 1;
        ArrangePeers(finalSize);
        return finalSize;
    }

    /// <summary>Starts to follow the scale factor of the screen.</summary>
    /// <param name="e">The new place in the application.</param>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.ScalingChanged += OnScalingChanged;
        }

        EffectiveViewportChanged += OnViewportChanged;
        InvalidateMeasure();
    }

    /// <summary>Stops to follow the scale factor of the screen.</summary>
    /// <param name="e">The previous place in the application.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is { } window)
        {
            window.ScalingChanged -= OnScalingChanged;
        }

        EffectiveViewportChanged -= OnViewportChanged;
        ClearCursors();
        base.OnDetachedFromVisualTree(e);
    }

    // The page with all changes of the document
    private protected RenderedPage? FindUpdatedPage()
    {
        UpdateLayout();
        ShowChanges();
        return IsPageUpToDate
            ? _loadedDocument?.Page
            : _loadedDocument?.Render(_settings ?? CreateSettings(Bounds.Width));
    }

    // Lays out the document for the settings, and brings everything up to date that belongs to the
    // page.
    private RenderedPage RefreshPage(LoadedDocument loadedDocument, PageSettings settings)
    {
        if (_isPageOutdated)
        {
            _isPageOutdated = false;
            OnContentChanging();
        }

        // A host that blocks files does so at once, so the second layout already displays the
        // alternative texts.
        var previousPage = loadedDocument.Page;
        RenderPage(loadedDocument, settings);
        RequestFiles(loadedDocument);
        var page = RenderPage(loadedDocument, settings);
        _pageChangeCount = loadedDocument.Document.ChangeCount;
        _isFollowingScroller = false;
        if (page != previousPage)
        {
            UpdateMarks();
            OnPageChanged();
            Peer?.ScheduleUpdate();
        }

        return page;
    }

    // Runs after each layout of the window.
    private void OnLayoutUpdated()
    {
        FollowScrollAnchor();
        UpdateVisibleArea();
        MoveMarkGroups();
        if (_hasScrolledBox && _scrollbarPress is null)
        {
            _hasScrolledBox = false;
            RepeatHover();
        }

        UpdateCursor();
        if (_isDrawnHidden && IsEffectivelyVisible)
        {
            InvalidateVisual();
        }

        FollowChanges();
    }

    // Everything has a new place after a layout.
    private protected virtual void OnPageChanged()
    {
    }

    private protected double GetScaling()
    {
        return TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
    }

    // In a container that scrolls to the side, the available width is endless, but the message
    // should fit into the visible part.
    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        // Another container around the message can hide a part of it, but the window of a page is
        // always the whole container.
        var height = FindScroller(Orientation.Vertical)?.Viewport.Height ?? e.EffectiveViewport.Height;
        var size = new Size(e.EffectiveViewport.Width, height);
        if (size.Width > 0 && size != _viewport)
        {
            _viewport = size;
            InvalidateMeasure();
        }

        UpdateVisibleArea();
        RepeatHover();
    }

    private static bool IsPositive(double number)
    {
        return number > 0 && double.IsFinite(number);
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    private protected PageSettings CreateSettings(double availableWidth)
    {
        var visibleWidth = _viewport.Width > 0
            ? _viewport.Width
            : FallbackWidth;
        var width = double.IsFinite(availableWidth) && availableWidth > 0
            ? availableWidth
            : visibleWidth;
        var height = _viewport.Height > 0
            ? _viewport.Height
            : TopLevel.GetTopLevel(this)?.ClientSize.Height ?? FallbackHeight;
        var palette = CreatePalette();
        var isDark = ColorScheme is ColorScheme.Dark && (palette is null || SupportsDarkDesigns);
        var fonts = ApplicationFont.CreateSettings(DefaultFontFamily);
        var scrollbarKind = OverlayScrollBars
            ? ScrollbarKind.Overlay
            : ScrollbarKind.Standard;
        return new PageSettings(
            width,
            height,
            GetScaling(),
            Zoom,
            isDark,
            palette,
            fonts,
            DefaultFontSize,
            UserStyleSheet,
            PlayAnimations,
            AnimationLoopCount,
            scrollbarKind,
            FieldsEnabled,
            FieldLabels,
            ShowImagePlaceholders,
            UseCustomCursors);
    }
}
