using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using HyperText.Dom;
using HyperText.Editing.Images;
using HyperText.Fonts.Web;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.ScrollMarks;
using HyperText.Layout.Scrolling;
using HyperText.Layout.Snapping;
using HyperText.Painting.Images;
using HyperText.Painting.Pages;
using HyperText.Parsing;
using HyperText.Style;
using HyperText.Style.Environment;

namespace HyperText.Ui.Common.Html;

// A document with its styles and images, and the rendered page. The control creates a new instance
// for each document that it loads, and disposes the previous one.
internal sealed class LoadedDocument : IDisposable
{
    // Cancels the requests for files that are still running when the message is disposed.
    private readonly CancellationTokenSource _lifetime = new();
    private readonly PageRenderer _renderer;

    // The time of the animations in style sheets
    private readonly Stopwatch _clock = new();

    // The duration of the last layout
    public TimeSpan RenderTime { get; private set; }

    // The pictures that the editor added. They stay even if the text does not refer to them
    // anymore, because the user can undo that.
    private readonly List<EmbeddedImage> _embeddedImages = [];
    private FontMeasurer _measurer;
    private PageSettings _settings;
    private bool _isUpToDate;

    // Whether the next layout contains the whole page, even if the user has changed the width.
    private bool _needsCompletePage;

    public Document Document { get; }

    public HtmlParseOutcome ParseOutcome { get; }

    // Whether the document belongs to the host, which can change it at any time.
    public bool IsHostDocument { get; }

    public RenderedPage? Page { get; private set; }

    public ImageStore Images => _renderer.Images;

    public WebFontStore Fonts => _renderer.Fonts;

    public StyleEngine Styles => _renderer.Styles;

    // The scroll buttons and marks of the page
    public ScrollMarkStore ScrollMarks => _renderer.ScrollMarks;

    public CancellationToken Lifetime => _lifetime.Token;

    public LoadedDocument(Document document, HtmlParseOutcome parseOutcome, PageSettings settings, HtmlLimits limits, bool isHostDocument = false)
    {
        IsHostDocument = isHostDocument;
        Document = document;
        ParseOutcome = parseOutcome;
        _settings = settings;
        _measurer = PageRenderer.CreateMeasurer(settings.Fonts, settings.FontRendering);
        _renderer = new PageRenderer(
            Document,
            settings.CreateEnvironment(_measurer),
            settings.Fonts,
            settings.FontRendering,
            limits)
        {
            DarkPalette = settings.DarkPalette,
            ScrollbarKind = settings.ScrollbarKind,
            Texts = settings.FieldTexts,
        };
        Styles.ChangeUserSheet(settings.StyleSheet);
        Styles.InputEnabled = settings.InputEnabled;
        Images.HasPlaceholders = settings.HasImagePlaceholders;
        Images.LoadsCursors = settings.UsesCustomCursors;
        ChangeClock(settings);
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        _renderer.Dispose();
    }

    // Adds a picture that the text will refer to. Large files need a while, so this can happen in
    // the background. The result is null if the file does not contain a picture that we can
    // display.
    public ReplacedContent? AddImage(EmbeddedImage image)
    {
        if (Images.Add(image.Uri, image.Data) is not { } content)
        {
            return null;
        }

        lock (_embeddedImages)
        {
            _embeddedImages.Add(image);
        }

        return content;
    }

    public EmbeddedImage[] GetEmbeddedImages()
    {
        lock (_embeddedImages)
        {
            return [.. _embeddedImages];
        }
    }

    // The animations start when the user sees the message, and not when it is prepared.
    public void StartClock()
    {
        _clock.Start();
    }

    // How long the page stays as it is, or null if this does not depend on the time. A running
    // animation changes it at once.
    public TimeSpan? FindRemainingTime()
    {
        return _renderer.FindNextAnimationTime() is { } time
            ? TimeSpan.FromSeconds(double.Max(time - _clock.Elapsed.TotalSeconds, 0))
            : null;
    }

    // Whether animations depend on the scroll position.
    public bool DependsOnVisibleArea => _renderer.DependsOnVisibleArea;

    // Changes the part of the message that the user sees, in pixels of the screen. The result is
    // true if the page looks different because of it. The style of the page can depend on the
    // direction of a movement by the user, but not on that of a jump to a certain place.
    public bool ChangeVisibleArea(PhysicalRect area, bool isJump)
    {
        if (area == _renderer.VisibleArea)
        {
            return false;
        }

        if (!isJump && Page is { } page && _renderer.VisibleArea is { } previousArea && previousArea.Size == area.Size)
        {
            _renderer.ScrollPositions.RememberDirection(page.Tree.Root, LimitWindow(area.Offset) - LimitWindow(previousArea.Offset));
            if (WindowScrolling.FindRootBox(page.Tree) is { } root)
            {
                ScrollMarks.Release(root);
            }
        }

        _renderer.VisibleArea = area;
        if (!DependsOnVisibleArea)
        {
            return false;
        }

        _isUpToDate = false;
        return true;
    }

    // How far the user has scrolled a box in the message. The page can still display an earlier
    // position.
    public PhysicalOffset FindScrollPosition(LayoutBox box)
    {
        return _renderer.ScrollPositions.Find(box);
    }

    // Scrolls a box in the message. The result is true if the page looks different because of it.
    public bool Scroll(LayoutBox box, PhysicalOffset position)
    {
        if (position == FindScrollPosition(box))
        {
            return false;
        }

        _renderer.ScrollPositions.Change(box, position);
        _isUpToDate = false;
        return true;
    }

    // Remembers in which direction the user has moved the content of a box, because styles can
    // depend on it. The page follows after the next scroll.
    public void RememberDirection(LayoutBox box, PhysicalOffset distance)
    {
        _renderer.ScrollPositions.RememberDirection(box, distance);
    }

    // The places at which the content of a box stops, or null
    public SnapContainer? FindSnaps(LayoutBox box)
    {
        return _renderer.ScrollPositions.FindSnaps(box);
    }

    // Changes the areas at which the content of a box stops. After a change of the message, the
    // content follows them.
    public void ChangeSnapTargets(LayoutBox box, SnapTargets targets)
    {
        _renderer.ScrollPositions.ChangeSnapTargets(box, targets);
    }

    // Stores what the mouse does with one of the scroll bars. The result is true if the page looks
    // different because of it.
    public bool ChangeScrollbarPointer(ScrollbarPointer? pointer)
    {
        if (Equals(pointer, _renderer.ScrollbarPointer))
        {
            return false;
        }

        _renderer.ScrollbarPointer = pointer;
        _isUpToDate = false;
        return true;
    }

    // Changes the block that contains the caret. The result is true if the page looks different
    // because of it.
    public bool ChangeCaretElement(Element? element)
    {
        if (!_renderer.ChangeCaretElement(element))
        {
            return false;
        }

        _isUpToDate = false;
        return true;
    }

    // Whether the page already shows the current state for these settings.
    public bool IsUpToDate(PageSettings settings)
    {
        return Page is not null && _isUpToDate && settings.Equals(_settings);
    }

    // Lays out the message for the settings, unless this is done already. If only the width of a
    // large page is different, boxes that are far from the visible part follow later.
    public RenderedPage Render(PageSettings settings, CancellationToken cancellationToken = default)
    {
        var isIncomplete = Page is { IsComplete: false };
        if (!settings.Equals(_settings))
        {
            isIncomplete |= settings.HasSameLook(_settings);
            if (!settings.Fonts.Equals(_settings.Fonts) || !settings.FontRendering.Equals(_settings.FontRendering))
            {
                _measurer = PageRenderer.CreateMeasurer(settings.Fonts, settings.FontRendering);
            }

            if (settings.StyleSheet != _settings.StyleSheet)
            {
                Styles.ChangeUserSheet(settings.StyleSheet);
            }

            if (settings.HasImagePlaceholders != _settings.HasImagePlaceholders)
            {
                Images.HasPlaceholders = settings.HasImagePlaceholders;
                _renderer.InvalidateBoxes();
            }

            if (settings.UsesCustomCursors != _settings.UsesCustomCursors)
            {
                Images.LoadsCursors = settings.UsesCustomCursors;
                _renderer.InvalidateBoxes();
            }

            _settings = settings;
            ChangeClock(settings);
            Styles.InputEnabled = settings.InputEnabled;
            _renderer.DarkPalette = settings.DarkPalette;
            _renderer.ScrollbarKind = settings.ScrollbarKind;
            _renderer.Texts = settings.FieldTexts;
            _renderer.ChangeEnvironment(settings.CreateEnvironment(_measurer), settings.Fonts, settings.FontRendering);
            _isUpToDate = false;
        }

        if (Page is null || !_isUpToDate)
        {
            var start = Stopwatch.GetTimestamp();
            var lastPage = isIncomplete && !_needsCompletePage
                ? Page
                : null;
            Page = _renderer.Render(settings.LayoutSize, settings.PaintSize, cancellationToken, lastPage);
            RenderTime = Stopwatch.GetElapsedTime(start);
            _isUpToDate = true;
            _needsCompletePage = false;
        }

        return Page;
    }

    // The next layout contains the boxes that the last one has left out. The result is false if the
    // page is already complete.
    public bool CompletePage()
    {
        if (Page is not { IsComplete: false })
        {
            return false;
        }

        _needsCompletePage = true;
        _isUpToDate = false;
        return true;
    }

    // Whether the visible part contains boxes that the last layout has left out. The next one
    // contains them then.
    public bool UpdateVisibleBoxes(PhysicalRect area)
    {
        if (!_isUpToDate || Page?.IsOutdatedIn(area) is not true)
        {
            return false;
        }

        _isUpToDate = false;
        return true;
    }

    // The next layout uses the files that have arrived.
    public void Invalidate()
    {
        _renderer.InvalidateBoxes();
        _isUpToDate = false;
    }

    // The next layout displays the changes of the document, and the current state of the
    // animations.
    public void ApplyChanges()
    {
        _isUpToDate = false;
    }

    // Something else can be visible above the message, but the window of the page never starts
    // before it.
    private static PhysicalOffset LimitWindow(PhysicalOffset position)
    {
        return new PhysicalOffset(position.Left.ClampNegativeToZero(), position.Top.ClampNegativeToZero());
    }

    private void ChangeClock(PageSettings settings)
    {
        Func<double>? clock = settings.PlaysAnimations
            ? () => _clock.Elapsed.TotalSeconds
            : null;
        _renderer.ChangeClock(clock, settings.AnimationLoopCount);
    }
}
