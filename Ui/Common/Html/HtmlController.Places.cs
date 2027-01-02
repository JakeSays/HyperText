using HyperText.Dom;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Painting.Pages;
using HyperText.Ui.Common.Geometry;

namespace HyperText.Ui.Common.Html;

// Where the elements of the document are, for the host
public abstract partial class HtmlController
{
    // The places of all elements, and the page that they belong to
    private PagePlaces? _places;
    private RenderedPage? _placesPage;

    // The smallest area around an element, or null if it is not displayed
    internal ViewRect? FindBounds(Element element)
    {
        if (element.Document != Document || FindCurrentPage() is not { } page)
        {
            return null;
        }

        return BlockPlaceFinder.Find(page.Tree, page.Root, element) is { } place
            ? ToViewRect(place)
            : FindOtherBounds(page, element);
    }

    // The innermost element at a point, or null if the point is outside the document
    internal Element? FindElement(ViewPoint point)
    {
        FindCurrentPage();
        var isInside = point.X >= 0 && point.Y >= 0 && point.X < Host.Size.Width && point.Y < Host.Size.Height;
        return isInside
            ? FindHit(point)?.Element ?? Document?.DocumentElement
            : null;
    }

    // Scrolls until the element is at the upper edge of the window, like a link to it.
    internal void ScrollTo(Element element)
    {
        if (element.Document == Document && CreatePlaces()?.FindStart(element) is { } place)
        {
            ShowTarget(element, place);
        }
    }

    // The page with all changes of the document. If the last one is still valid, this does not
    // start a layout, because the host can need a place while the window reports the end of one.
    private RenderedPage? FindCurrentPage()
    {
        var isCurrent = IsPageUpToDate && _settings is not null && _loadedDocument!.IsUpToDate(_settings);
        return isCurrent
            ? _loadedDocument!.Page
            : FindUpdatedPage();
    }

    private ViewRect? FindOtherBounds(RenderedPage page, Element element)
    {
        if (_places is null || _placesPage != page)
        {
            _places = new PagePlaces(page.Tree, page.Root, page.Shapes, page.Text);
            _placesPage = page;
        }

        return PagePlaces.Unite(_places.Find(element)) is { } place
            ? ToViewRect(place)
            : null;
    }

    private ViewRect ToViewRect(PaintRect place)
    {
        var scaling = Host.Scaling;
        return new ViewRect(place.Left / scaling, place.Top / scaling, place.Width / scaling, place.Height / scaling);
    }
}
