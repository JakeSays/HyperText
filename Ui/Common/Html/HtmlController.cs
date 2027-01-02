using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using HyperText.Dom;
using HyperText.Fonts;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Display;
using HyperText.Painting.Loading;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Fields;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

/// <summary>
/// The behavior of a control that displays an HTML document: loading, layout, scrolling, selecting,
/// copying and searching. The control of a toolkit passes its settings and events on to this class,
/// and draws the picture that the class creates.
/// </summary>
/// <remarks>
/// An application only needs this class if it changes the behavior of an editor, with a class that
/// derives from <see cref="Editor.EditorController" />.
/// </remarks>
public abstract partial class HtmlController
{
    internal const double DefaultZoom = 1;
    internal const double DefaultSize = 16;
    internal const string DefaultFamily = "Times New Roman";

    // The size for a container that does not have one
    private protected const double FallbackWidth = 800;
    private const double FallbackHeight = 600;

    private LoadedDocument? _loadedDocument;

    // The part of the container that the user sees, or zero if it is not known yet
    private ViewSize _viewport;

    internal ResourceProvider? ResourceProvider { get; set; }

    internal double Zoom
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultZoom;

    internal string DefaultFontFamily
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultFamily;

    internal double DefaultFontSize
    {
        get;
        set => ChangeLook(ref field, value);
    } = DefaultSize;

    internal string? UserStyleSheet
    {
        get;
        set => ChangeLook(ref field, value);
    }

    internal HtmlLimits Limits { get; set; } = HtmlLimits.Default;

    // The clock for movements of the content
    internal TimeProvider Clock { get; set; } = TimeProvider.System;

    internal FieldLabels FieldLabels
    {
        get;
        set => ChangeLook(ref field, value);
    } = new();

    // The URI of the link under the mouse, or null
    internal string? HoveredLink
    {
        get;
        private set
        {
            if (field != value)
            {
                field = value;
                HoveredLinkChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    internal Document? Document => _loadedDocument?.Document;

    private protected ControllerHost Host { get; }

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
            Host.RequestDrawing();
        }
    }

    // The user has activated a link.
    internal event EventHandler<LinkEventArgs>? LinkActivated;

    internal event EventHandler? HoveredLinkChanged;

    private protected HtmlController(ControllerHost host)
    {
        Host = host;
        _animations = new AnimationPlayer(host);
        _changeWatcher = new ChangeWatcher(OnNodeChanged);
        _frameTimer = host.CreateTimer();
        _frameTimer.Tick += DrawFrame;
    }

    // Lays out the document for the width of the container. The result is the size of the whole
    // document.
    internal ViewSize Measure(double availableWidth)
    {
        _settings = CreateSettings(availableWidth);
        if (_loadedDocument is null)
        {
            return default;
        }

        var page = RefreshPage(_loadedDocument, _settings);
        var scaling = _settings.Scaling;
        return new ViewSize(
            Math.Max(_settings.Width, page.Size.Width.ToSingle() / scaling),
            page.Size.Height.ToSingle() / scaling);
    }

    // The control has its new place in the container. The next picture displays the last layout.
    internal void Arrange()
    {
        _displayedPage = _loadedDocument?.Page;
        _displayedScaling = _settings?.Scaling ?? 1;
    }

    // Everything that the user sees at this moment, or null if this is nothing. The control calls
    // this each time it draws, because the animations go on from here.
    internal PagePicture? CreatePicture()
    {
        if (_loadedDocument is not { Page: { } page } loadedDocument)
        {
            return null;
        }

        var picture = new PagePicture(page.DisplayList, _markList, TopList, FindOutlines(), Host.Scaling, _animations.Version);
        StartAnimations(loadedDocument);
        return picture;
    }

    // Runs after each layout of the window.
    internal void FollowLayout()
    {
        FollowScrollAnchor();
        UpdateVisibleArea();
        MoveMarkGroups();
        if (_hasScrolledBox && _scrollbarPress is null)
        {
            _hasScrolledBox = false;
            RepeatHover();
        }

        UpdatePointer();
        if (_isDrawnHidden && Host.IsVisible)
        {
            Host.RequestDrawing();
        }

        FollowChanges();
    }

    // The part of the control that the user sees has another size, or is at another place. In a
    // container that scrolls to the side, the available width is endless, but the document should
    // fit into the visible part.
    internal void ChangeViewport(ViewSize visibleSize)
    {
        // Another container around the document can hide a part of it, but the window of a page is
        // always the whole container.
        var height = Host.FindScrollArea(ScrollAxis.Vertical)?.ViewportSize.Height ?? visibleSize.Height;
        var size = new ViewSize(visibleSize.Width, height);
        if (size.Width > 0 && size != _viewport)
        {
            _viewport = size;
            Host.RequestLayout();
        }

        UpdateVisibleArea();
        RepeatHover();
    }

    // The page with all changes of the document
    private protected RenderedPage? FindUpdatedPage()
    {
        Host.UpdateLayout();
        ShowChanges();
        return IsPageUpToDate
            ? _loadedDocument?.Page
            : _loadedDocument?.Render(_settings ?? CreateSettings(Host.Size.Width));
    }

    // Everything has a new place after a layout.
    private protected virtual void OnPageChanged()
    {
    }

    // The lines around something that the user can change with the mouse. They do not belong to the
    // page.
    private protected virtual ImmutableArray<PageOutline> FindOutlines()
    {
        return [];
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
            : Host.WindowHeight ?? FallbackHeight;
        var palette = CreatePalette();
        var isDark = ColorScheme is ColorScheme.Dark && (palette is null || SupportsDarkDesigns);
        var fonts = new FontSettings(DefaultFontFamily, systemInterface: Host.SystemFontFamily);
        var scrollbarKind = OverlayScrollBars
            ? ScrollbarKind.Overlay
            : ScrollbarKind.Standard;
        return new PageSettings(
            width,
            height,
            Host.Scaling,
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

    // Changes a setting that has an effect on the layout. The page follows with the next one.
    private protected void ChangeLook<TValue>(ref TValue setting, TValue value)
    {
        if (!EqualityComparer<TValue>.Default.Equals(setting, value))
        {
            setting = value;
            Host.RequestLayout();
            Host.RequestDrawing();
        }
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
            WaitForResize(page, previousPage);
            UpdateMarks();
            OnPageChanged();
            Host.ScreenReader?.ScheduleUpdate();
        }

        return page;
    }
}
