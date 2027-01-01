using System;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Html;

// Scrolls while the user drags something near the edge of the visible part.
internal sealed class EdgeScroller
{
    private const double EdgeSize = 24;
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(30);

    private readonly ControllerHost _host;
    private readonly ControllerTimer _timer;
    private ScrollArea? _scroller;
    private ViewPoint _point;

    // The content has moved below the mouse.
    public event Action? Scrolled;

    public EdgeScroller(ControllerHost host)
    {
        _host = host;
        _timer = host.CreateTimer(Interval);
        _timer.Tick += Scroll;
    }

    // The point is relative to the visible part of the container.
    public void Update(ScrollArea scroller, ViewPoint point)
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

        var position = scroller.Position;
        if (scroller.MoveBy(FindDistance()) != position)
        {
            // Most containers only move their content with the next layout.
            _host.UpdateLayout();
            Scrolled?.Invoke();
        }
    }

    // The closer the mouse is to the edge, the faster the content moves.
    private ViewVector FindDistance()
    {
        return _scroller is { Size: var size }
            ? new ViewVector(FindDistance(_point.X, size.Width), FindDistance(_point.Y, size.Height))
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
