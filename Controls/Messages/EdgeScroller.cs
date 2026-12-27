using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Vector = Avalonia.Vector;

namespace Std.Html.Controls.Messages;

// Scrolls while the user drags something near the edge of the visible part.
internal sealed class EdgeScroller
{
    private const double EdgeSize = 24;
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(30);

    private readonly DispatcherTimer _timer = new() { Interval = Interval };
    private ScrollViewer? _scroller;
    private Point _point;

    // The content has moved below the mouse.
    public event Action? Scrolled;

    public EdgeScroller()
    {
        _timer.Tick += (_, _) => Scroll();
    }

    // The point is relative to the container.
    public void Update(ScrollViewer scroller, Point point)
    {
        _scroller = scroller;
        _point = point;
        if (FindDistance() == default)
        {
            _timer.Stop();
        }
        else
        {
            _timer.Start();
        }
    }

    public void Stop()
    {
        _timer.Stop();
        _scroller = null;
    }

    private void Scroll()
    {
        if (_scroller is not { } scroller)
        {
            return;
        }

        var maximum = scroller.ScrollBarMaximum;
        var target = scroller.Offset + FindDistance();
        var offset = new Vector(Math.Clamp(target.X, 0, maximum.X), Math.Clamp(target.Y, 0, maximum.Y));
        if (offset != scroller.Offset)
        {
            scroller.Offset = offset;
            Scrolled?.Invoke();
        }
    }

    // The closer the mouse is to the edge, the faster the content moves.
    private Vector FindDistance()
    {
        return _scroller is { Bounds.Size: var size }
            ? new Vector(FindDistance(_point.X, size.Width), FindDistance(_point.Y, size.Height))
            : default;
    }

    private static double FindDistance(double position, double size)
    {
        if (position < EdgeSize)
        {
            return position - EdgeSize;
        }

        return position > size - EdgeSize
            ? position - size + EdgeSize
            : 0;
    }
}
