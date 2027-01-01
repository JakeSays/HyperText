using System;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Hosting;

// A container around the control that scrolls it
internal abstract class ScrollArea
{
    // How far the content has moved
    public abstract ViewVector Position { get; }

    public abstract ViewVector MaximumPosition { get; }

    // The size of the part that the user sees
    public abstract ViewSize ViewportSize { get; }

    // The size of the whole container, together with its scroll bars
    public abstract ViewSize Size { get; }

    // Changes the position, and returns the new one. Some toolkits only move their content with the
    // next layout, so the current position can still be the old one.
    public abstract ViewVector MoveTo(ViewVector position);

    public abstract void Move(ScrollStep step);

    // Converts a place in the control to one in the visible part of the container. This and the
    // other conversions return null if both are not in the same window anymore.
    public abstract ViewPoint? ConvertFromControl(ViewPoint point);

    public abstract ViewPoint? ConvertToControl(ViewPoint point);

    // Converts a place in the control to one in the whole content of the container.
    public abstract ViewPoint? ConvertToContent(ViewPoint point);

    public abstract ViewPoint? ConvertFromWindow(ViewPoint point);

    // Moves by a distance, but not beyond the ends. The result is the new position.
    public ViewVector MoveBy(ViewVector distance)
    {
        var maximum = MaximumPosition;
        var target = Position + distance;
        return MoveTo(new ViewVector(Math.Clamp(target.X, 0, maximum.X), Math.Clamp(target.Y, 0, maximum.Y)));
    }
}
