using System;
using HyperText.Layout.Geometry;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// The containers that move the message. An application can use one for both directions, or put each
// message of a long list into a container that only moves to the side.
public abstract partial class HtmlController
{
    // Whether the next layout is only necessary because an animation follows the scroll position
    private bool _isFollowingScroller;

    // The position of the container after the control has moved it to a certain place, for example
    // because of a link
    private double? _jumpPosition;

    // Updates the part of the message that the user sees, because animations can depend on this.
    private void UpdateVisibleArea()
    {
        if (_loadedDocument is null || _settings is not { } settings || FindVisibleArea() is not { } area)
        {
            return;
        }

        var pageArea = ConvertToPage(area, settings);
        OnVisibleAreaChanged(pageArea);
        var isJump = Host.FindScrollArea(ScrollAxis.Vertical)?.Position.Y == _jumpPosition;
        if (!isJump)
        {
            // The user can return to the same place later.
            _jumpPosition = null;
        }

        if (_loadedDocument.ChangeVisibleArea(pageArea, isJump))
        {
            _isFollowingScroller = true;
            Host.RequestLayout();
            Host.RequestDrawing();
        }
        else if (_loadedDocument.UpdateVisibleBoxes(pageArea))
        {
            Host.RequestLayout();
            Host.RequestDrawing();
        }
    }

    // The user sees this part of the page now, which can also be the same one as before.
    private protected virtual void OnVisibleAreaChanged(PhysicalRect area)
    {
    }

    // The visible part of the page in pixels of the screen, or null before the first layout
    private protected PhysicalRect? FindVisiblePageArea()
    {
        return _settings is { } settings && FindVisibleArea() is { } area
            ? ConvertToPage(area, settings)
            : null;
    }

    private static PhysicalRect ConvertToPage(ViewRect area, PageSettings settings)
    {
        return new PhysicalRect(
            new PhysicalOffset(LayoutUnit.FromPixels(area.Left * settings.Scaling), LayoutUnit.FromPixels(area.Top * settings.Scaling)),
            new PhysicalSize(LayoutUnit.FromPixels(area.Width * settings.Scaling), LayoutUnit.FromPixels(area.Height * settings.Scaling)));
    }

    // The visible part of the message, or null before the first layout. Another container around
    // the message can hide a part of it, but the window of a page is always the whole container.
    private ViewRect? FindVisibleArea()
    {
        if (_viewport.Width <= 0)
        {
            return null;
        }

        var horizontal = Host.FindScrollArea(ScrollAxis.Horizontal);
        var vertical = Host.FindScrollArea(ScrollAxis.Vertical);
        var left = -(horizontal?.ConvertFromControl(default)?.X ?? 0);
        var top = -(vertical?.ConvertFromControl(default)?.Y ?? 0);
        return new ViewRect(left, top, horizontal?.ViewportSize.Width ?? _viewport.Width, _viewport.Height);
    }

    // Moves a height of the message to the upper edge of the container.
    private void ScrollTo(double top, bool isSmooth = false)
    {
        ChangeWindowMovement(null);
        if (Host.FindScrollArea(ScrollAxis.Vertical) is not { } scroller
            || scroller.ConvertToContent(new ViewPoint(0, top)) is not { } point)
        {
            ShowArea(new ViewRect(0, Math.Max(0, top), 1, 1));
            return;
        }

        var end = Math.Clamp(point.Y, 0, scroller.MaximumPosition.Y);
        if (isSmooth && PlayAnimations)
        {
            var movement = new SmoothMovement(
                new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(scroller.Position.Y)),
                new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(end)),
                Clock);
            ChangeWindowMovement(movement, top + end - point.Y);
            RequestMovement();
        }
        else
        {
            MoveWindow(end);
        }
    }

    // Changes the position of the container.
    private void MoveWindow(double position)
    {
        if (Host.FindScrollArea(ScrollAxis.Vertical) is { } scroller)
        {
            _jumpPosition = scroller.MoveTo(scroller.Position.WithY(position)).Y;
        }
    }

    // Scrolls until the user can see an area of the message.
    private protected void ShowArea(ViewRect area)
    {
        _jumpPosition = Host.ShowArea(area.Intersect(new ViewRect(Host.Size)));
    }
}
