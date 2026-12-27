using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Vector = Avalonia.Vector;

namespace Std.Html.Controls.Messages;

// The containers that move the message. An application can use one for both directions, or put each message of a long list into a container
// that only moves to the side.
public abstract partial class MessageControl
{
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

    // Moves a height of the message to the upper edge of the container.
    private void ScrollTo(double top)
    {
        if (FindScroller(Orientation.Vertical) is { Content: Visual content } scroller
            && this.TranslatePoint(new Point(0, top), content) is { } point)
        {
            scroller.Offset = scroller.Offset.WithY(Math.Clamp(point.Y, 0, scroller.ScrollBarMaximum.Y));
        }
        else
        {
            ShowArea(new Rect(0, top, 1, 1));
        }
    }

    // Scrolls until the user can see an area of the message.
    private protected void ShowArea(Rect area)
    {
        var visibleArea = area.Intersect(new Rect(Bounds.Size));
        this.BringIntoView(visibleArea);
        if (FindScroller(Orientation.Horizontal) != FindScroller(Orientation.Vertical))
        {
            // The request ends at the first container that moves, so the other one needs a request of its own.
            this.BringIntoView(visibleArea);
        }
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
