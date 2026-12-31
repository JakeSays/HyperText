using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using HyperText.Layout.Geometry;
using Vector = Avalonia.Vector;

namespace HyperText.Controls.Html;

// The containers that move the message. An application can use one for both directions, or put each
// message of a long list into a container that only moves to the side.
public abstract partial class HtmlControl
{
    // Whether the next layout is only necessary because an animation follows the scroll position
    private bool _isFollowingScroller;

    // The position of the container after the control has moved it to a certain place, for example
    // because of a link
    private double? _jumpPosition;

    // Returns the closest container that can move the message in a direction.
    private protected ScrollViewer? FindScroller(Orientation direction)
    {
        foreach (var ancestor in this.GetVisualAncestors())
        {
            if (ancestor is ScrollViewer scroller && CanScroll(scroller, direction))
            {
                return scroller;
            }
        }

        return null;
    }

    private static bool CanScroll(ScrollViewer scroller, Orientation direction)
    {
        var visibility = direction switch
        {
            Orientation.Horizontal => scroller.HorizontalScrollBarVisibility,
            Orientation.Vertical => scroller.VerticalScrollBarVisibility,
            _ => throw new ArgumentOutOfRangeException(nameof(direction)),
        };
        return visibility is not ScrollBarVisibility.Disabled;
    }

    // Updates the part of the message that the user sees, because animations can depend on this.
    private void UpdateVisibleArea()
    {
        if (_loadedDocument is null || _settings is not { } settings || FindVisibleArea() is not { } area)
        {
            return;
        }

        var offset = new PhysicalOffset(LayoutUnit.FromPixels(area.X * settings.Scaling), LayoutUnit.FromPixels(area.Y * settings.Scaling));
        var size = new PhysicalSize(LayoutUnit.FromPixels(area.Width * settings.Scaling), LayoutUnit.FromPixels(area.Height * settings.Scaling));
        var isJump = FindScroller(Orientation.Vertical)?.Offset.Y == _jumpPosition;
        if (!isJump)
        {
            // The user can return to the same place later.
            _jumpPosition = null;
        }

        if (_loadedDocument.ChangeVisibleArea(new PhysicalRect(offset, size), isJump))
        {
            _isFollowingScroller = true;
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    // The visible part of the message, or null before the first layout. Another container around
    // the message can hide a part of it, but the window of a page is always the whole container.
    private Rect? FindVisibleArea()
    {
        if (_viewport.Width <= 0)
        {
            return null;
        }

        var horizontal = FindScroller(Orientation.Horizontal);
        var vertical = FindScroller(Orientation.Vertical);
        var left = horizontal is null
            ? 0
            : -(this.TranslatePoint(default, horizontal)?.X ?? 0);
        var top = vertical is null
            ? 0
            : -(this.TranslatePoint(default, vertical)?.Y ?? 0);
        return new Rect(left, top, horizontal?.Viewport.Width ?? _viewport.Width, _viewport.Height);
    }

    // Moves a height of the message to the upper edge of the container.
    private void ScrollTo(double top, bool isSmooth = false)
    {
        ChangeWindowMovement(null);
        if (FindScroller(Orientation.Vertical) is not { Content: Visual content } scroller
            || this.TranslatePoint(new Point(0, top), content) is not { } point)
        {
            ShowArea(new Rect(0, Math.Max(0, top), 1, 1));
            return;
        }

        var end = Math.Clamp(point.Y, 0, scroller.ScrollBarMaximum.Y);
        if (isSmooth && PlayAnimations)
        {
            var movement = new SmoothMovement(
                new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(scroller.Offset.Y)),
                new PhysicalOffset(LayoutUnit.Zero, LayoutUnit.FromPixels(end)));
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
        if (FindScroller(Orientation.Vertical) is { } scroller)
        {
            scroller.Offset = scroller.Offset.WithY(position);
            _jumpPosition = scroller.Offset.Y;
        }
    }

    // Scrolls until the user can see an area of the message.
    private protected void ShowArea(Rect area)
    {
        var visibleArea = area.Intersect(new Rect(Bounds.Size));
        this.BringIntoView(visibleArea);
        if (FindScroller(Orientation.Horizontal) != FindScroller(Orientation.Vertical))
        {
            // The request ends at the first container that moves, so the other one needs a request
            // of its own.
            this.BringIntoView(visibleArea);
        }

        _jumpPosition = FindScroller(Orientation.Vertical)?.Offset.Y;
    }

    private static void ScrollBy(ScrollViewer? scroller, Vector distance)
    {
        if (scroller is null)
        {
            return;
        }

        var maximum = scroller.ScrollBarMaximum;
        var target = scroller.Offset + distance;
        scroller.Offset = new Vector(Math.Clamp(target.X, 0, maximum.X), Math.Clamp(target.Y, 0, maximum.Y));
    }
}
