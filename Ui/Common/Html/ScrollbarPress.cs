using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Scrolling;
using HyperText.Style.Selectors;

namespace HyperText.Ui.Common.Html;

// A scroll bar in the message that the user holds with the mouse
internal sealed class ScrollbarPress
{
    private readonly ScrollbarHit _hit;

    // The places of the mouse and of the thumb at the start
    private readonly float _firstCoordinate;
    private readonly int _firstThumbOffset;

    // The current place of the mouse along the scroll bar
    private float _coordinate;

    public ScrollbarPart Part { get; }

    public ScrollbarPlaces Places => _hit.Places;

    public ScrollTarget Target { get; }

    public bool IsHorizontal => Places.State.IsHorizontal;

    // Whether the mouse is still at the part that the user has pressed.
    public bool IsMouseAtPart { get; private set; } = true;

    // The point is a place on the page. The middle of the thumb can jump to the mouse.
    public ScrollbarPress(ScrollbarHit hit, Vector2 point, bool centersThumb)
    {
        _hit = hit;
        Target = new ScrollTarget(hit.Places.Box);
        _firstCoordinate = hit.FindCoordinate(point);
        _coordinate = _firstCoordinate;
        _firstThumbOffset = centersThumb
            ? Places.FindThumbOffset(_firstCoordinate)
            : Places.ThumbOffset;
        Part = centersThumb
            ? ScrollbarPart.Thumb
            : hit.Part;
    }

    public void MoveMouse(Vector2 point, ScrollbarHit? hit)
    {
        _coordinate = _hit.FindCoordinate(point);
        IsMouseAtPart = hit is not null
            && hit.Part == Part
            && hit.Places.State.IsHorizontal == IsHorizontal
            && Target.Equals(new ScrollTarget(hit.Places.Box));
    }

    // The scroll position for the thumb at the mouse. In the other direction, the position stays as
    // it is.
    public PhysicalOffset FindPosition(PhysicalOffset currentPosition)
    {
        var position = Places.FindPosition(_firstThumbOffset + (int)(_coordinate - _firstCoordinate));
        return IsHorizontal
            ? new PhysicalOffset(position.Left, currentPosition.Top)
            : new PhysicalOffset(currentPosition.Left, position.Top);
    }

    // Whether the thumb has arrived at the mouse after some steps. The container is the box on the
    // current page.
    public bool IsThumbAtMouse(ScrollContainer container)
    {
        return ScrollbarPlaces.Create(container.Fragment, Places.Offset, IsHorizontal)?.IsThumbAt(_coordinate) is not false;
    }
}
