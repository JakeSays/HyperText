using System;
using Avalonia;
using Avalonia.Layout;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Pages;
using Vector = Avalonia.Vector;

namespace Std.Html.Controls.Messages;

// Keeps the text in its place while the message changes above it, for example because an image arrives, or because the zoom changes. The
// container then scrolls by the same distance.
public abstract partial class MessageControl
{
    // The page that the user sees, and its pixels of the screen for each unit of the control
    private RenderedPage? _displayedPage;
    private double _displayedScaling;

    // What has to stay in its place, or null if the page has not changed since the last layout.
    private ScrollAnchor? _scrollAnchor;

    // Renders the message for the current settings. This is the last moment to look at the previous page, because both use the same boxes.
    private RenderedPage RenderPage(Message message, PageSettings settings)
    {
        // If an animation follows the scroll position, a correction of the position would move the animation again.
        var isOutdated = !message.IsUpToDate(settings) && !_isFollowingScroller;
        if (isOutdated && _scrollAnchor is null && message.Page is { } page && page == _displayedPage && IsPageUpToDate)
        {
            _scrollAnchor = FindScrollAnchor(page);
        }

        return message.Render(settings);
    }

    // At the start of the message, new content should push the rest down. The same is true if the user cannot see the message.
    private ScrollAnchor? FindScrollAnchor(RenderedPage page)
    {
        if (FindScroller(Orientation.Vertical) is not { } scroller || this.TranslatePoint(default, scroller) is not { } start)
        {
            return null;
        }

        var top = -start.Y;
        if (top <= 0 || top >= Bounds.Height)
        {
            return null;
        }

        var visibleTop = LayoutUnit.FromPixels(top * _displayedScaling);
        var visibleBottom = LayoutUnit.FromPixels((top + scroller.Viewport.Height) * _displayedScaling);
        return ScrollAnchorFinder.Find(page.Root, visibleTop, visibleBottom) is { } position
            && CreateFinder() is { } finder
            && ScrollAnchor.FindTop(position, finder) is { } place
            ? new ScrollAnchor(position, place.ToSingle() / _displayedScaling, scroller.Offset.Y)
            : null;
    }

    // Runs after each layout of the window, because the container can only then scroll to all of the new content.
    private void FollowScrollAnchor()
    {
        if (_scrollAnchor is not { } anchor)
        {
            return;
        }

        _scrollAnchor = null;
        if (FindScroller(Orientation.Vertical) is not { } scroller || CreateFinder() is not { } finder || anchor.FindTop(finder) is not { } place)
        {
            return;
        }

        // A fraction of a pixel would blur the text.
        var pixels = Math.Round(place.ToSingle() - (anchor.Top * _displayedScaling));

        // If the message has become shorter, the container has already moved to its new end.
        var excess = Math.Max(0, anchor.ScrollOffset - scroller.Offset.Y);
        ScrollBy(scroller, new Vector(0, excess + (pixels / _displayedScaling)));
    }
}
