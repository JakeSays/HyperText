using System;
using System.Collections.Generic;
using HyperText.Ui.Common.Geometry;
using HyperText.Ui.Common.Hosting;

namespace HyperText.Ui.Common.Tests.Hosting;

// A container that fills the whole window. The control is its only content.
internal sealed class MemoryScrollArea : ScrollArea
{
    private readonly MemoryHost _host;
    private ViewVector _position;

    // The position after the next layout, or null if it stays
    private ViewVector? _nextPosition;

    // Whether a new position only has an effect with the next layout, as in WinUI
    public bool IsDelayed { get; set; }

    // All steps so far
    public List<ScrollStep> Steps { get; } = [];

    public override ViewVector Position => _position;

    public override ViewVector MaximumPosition => new(
        Math.Max(0, _host.Size.Width - _host.WindowSize.Width),
        Math.Max(0, _host.Size.Height - _host.WindowSize.Height));

    public override ViewSize ViewportSize => _host.WindowSize;

    public override ViewSize Size => _host.WindowSize;

    public MemoryScrollArea(MemoryHost host)
    {
        _host = host;
    }

    public override ViewVector MoveTo(ViewVector position)
    {
        if (IsDelayed)
        {
            _nextPosition = position;
            _host.RequestLayout();
        }
        else
        {
            _position = position;
        }

        return position;
    }

    public override void Move(ScrollStep step)
    {
        Steps.Add(step);
    }

    public override ViewPoint? ConvertFromControl(ViewPoint point)
    {
        return new ViewPoint(point.X - _position.X, point.Y - _position.Y);
    }

    public override ViewPoint? ConvertToControl(ViewPoint point)
    {
        return new ViewPoint(point.X + _position.X, point.Y + _position.Y);
    }

    public override ViewPoint? ConvertToContent(ViewPoint point)
    {
        return point;
    }

    public override ViewPoint? ConvertFromWindow(ViewPoint point)
    {
        return point;
    }

    // Runs with each layout. The content can also have become shorter.
    public void Arrange()
    {
        var target = _nextPosition ?? _position;
        var maximum = MaximumPosition;
        _position = new ViewVector(Math.Clamp(target.X, 0, maximum.X), Math.Clamp(target.Y, 0, maximum.Y));
        _nextPosition = null;
    }
}
