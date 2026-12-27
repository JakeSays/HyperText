using Std.Html.Dom;
using Std.Html.Editing.Carets;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Positions;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;

namespace Std.Html.Controls.Messages;

// Finds the places of elements on a page.
internal sealed class ElementPlaces
{
    private readonly RenderedPage _page;
    private readonly CaretFinder _finder;

    public ElementPlaces(RenderedPage page, CaretFinder finder)
    {
        _page = page;
        _finder = finder;
    }

    // The area of a box, or that of the text and the images in an inline element. The result is null if the user cannot see anything.
    public PhysicalRect? Find(Element element)
    {
        if (_page.Text.FindBox(element) is not LayoutBox)
        {
            return FindContent(element);
        }

        return _finder.FindArea(element) is { IsEmpty: false } area
            ? area
            : null;
    }

    // The same, but an empty element also has a place, which is that of the text around it.
    public PhysicalRect? FindStart(Element element)
    {
        return Find(element) ?? _finder.Find(new CaretPosition(DomPosition.GetBefore(element)))?.PageRect;
    }

    private PhysicalRect? FindContent(Element element)
    {
        var start = new DomPosition(element, 0);
        var end = new DomPosition(element, element.ChildNodes.Count);
        if (PageSelection.Create(_page.Text, start, end) is not { } content)
        {
            return null;
        }

        var marks = new PageMarks();
        content.AddTo(marks);
        PaintRect? place = null;
        foreach (var rect in MarkPainter.FindRects(_page, marks))
        {
            place = place?.Unite(rect) ?? rect;
        }

        return place is { IsEmpty: false } visiblePlace
            ? visiblePlace.ToPhysicalRect()
            : null;
    }
}
