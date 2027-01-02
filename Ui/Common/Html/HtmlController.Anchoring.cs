using System;
using HyperText.Layout.Geometry;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// Keeps the text in its place while the message changes above it, for example because an image
// arrives, or because the zoom changes. The container then scrolls by the same distance.
public abstract partial class HtmlController
{
    // The page that the user sees, and its pixels of the screen for each unit of the control
    private RenderedPage? _displayedPage;
    private double _displayedScaling;

    // What has to stay in its place, or null if the page has not changed since the last layout.
    private ScrollAnchor? _scrollAnchor;

    // The position of the container after the last correction, or null before the first one. A host
    // can distinguish it from a movement by the user.
    internal double? AnchoredPosition { get; private set; }

    // Renders the message for the current settings. This is the last moment to look at the previous
    // page, because both use the same boxes.
    private RenderedPage RenderPage(LoadedDocument loadedDocument, PageSettings settings)
    {
        // If an animation follows the scroll position, a correction of the position would move the
        // animation again.
        var isOutdated = !loadedDocument.IsUpToDate(settings) && !_isFollowingScroller;
        if (isOutdated && IsPageUpToDate)
        {
            RememberScrollAnchor();
        }

        return loadedDocument.Render(settings);
    }

    // The page still has to be the one that the user sees.
    private void RememberScrollAnchor()
    {
        if (_scrollAnchor is null && _loadedDocument?.Page is { } page && page == _displayedPage)
        {
            _scrollAnchor = FindScrollAnchor(page);
        }
    }

    // At the start of the message, new content should push the rest down. The same is true if the
    // user cannot see the message.
    private ScrollAnchor? FindScrollAnchor(RenderedPage page)
    {
        if (Host.FindScrollArea(ScrollAxis.Vertical) is not { } scroller || scroller.ConvertFromControl(default) is not { } start)
        {
            return null;
        }

        var top = -start.Y;
        if (top <= 0 || top >= Host.Size.Height)
        {
            return null;
        }

        var visibleTop = LayoutUnit.FromPixels(top * _displayedScaling);
        var visibleBottom = LayoutUnit.FromPixels((top + scroller.ViewportSize.Height) * _displayedScaling);
        return ScrollAnchorFinder.Find(page.Root, visibleTop, visibleBottom, out var place) is { } position
            ? new ScrollAnchor(position, place.ToSingle() / _displayedScaling, scroller.Position.Y)
            : null;
    }

    // Runs after each layout of the window, because the container can only then scroll to all of
    // the new content.
    private void FollowScrollAnchor()
    {
        if (_scrollAnchor is not { } anchor)
        {
            return;
        }

        _scrollAnchor = null;
        if (Host.FindScrollArea(ScrollAxis.Vertical) is not { } scroller
            || _loadedDocument?.Page is not { } page
            || ScrollAnchorLocator.FindTop(page.Root, anchor.Position) is not { } place)
        {
            return;
        }

        // A fraction of a pixel would blur the text.
        var pixels = Math.Round(place.ToSingle() - (anchor.Top * _displayedScaling));

        // If the message has become shorter, the container has already moved to its new end.
        var excess = Math.Max(0, anchor.ScrollOffset - scroller.Position.Y);
        AnchoredPosition = scroller.MoveBy(new ViewVector(0, excess + (pixels / _displayedScaling))).Y;
    }
}
