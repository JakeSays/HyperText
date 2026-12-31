using System.Numerics;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Pages;
using HyperText.Style.Selectors;

namespace HyperText.Painting.Scrolling;

// A scroll bar at the place of the mouse
internal sealed class ScrollbarHit
{
    // Leads from the coordinates of the page to those of the scroll bar.
    private readonly Matrix4x4 _fromPage;

    public ScrollbarPlaces Places { get; }

    public ScrollbarPart Part { get; }

    public ScrollbarHit(ScrollbarPlaces places, ScrollbarPart part, Matrix4x4 fromPage)
    {
        Places = places;
        Part = part;
        _fromPage = fromPage;
    }

    // The place of the mouse along the scroll bar, which can also be outside of it. The point
    // belongs to the page.
    public float FindCoordinate(Vector2 point)
    {
        HitPoint.Project(point, _fromPage, out var place);
        return Places.FindCoordinate(place);
    }
}
