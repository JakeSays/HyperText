using HyperText.Dom;
using HyperText.Editing.Carets;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Scrolling;
using HyperText.Painting.Geometry;
using HyperText.Painting.Pages;
using HyperText.Painting.ScrollMarks;

namespace HyperText.Controls.Html;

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

    public LayoutBlock? FindBlock(Element element)
    {
        return FindNode(element) as LayoutBlock;
    }

    // The box or inline element, or null if it is not displayed
    public LayoutNode? FindNode(Element element)
    {
        return _page.Text.FindBox(element);
    }

    // Whether the user can scroll the box of an element.
    public bool CanScroll(Element element)
    {
        return _page.Tree.ScrollbarKind is not ScrollbarKind.Hidden
            && _page.Text.FindBox(element) is LayoutBox { IsScrollContainer: true } box
            && _page.Scrollers.FindAround(box) is { } container
            && container.Box == box
            && (container.AllowsUser(true) || container.AllowsUser(false));
    }

    // The area of a box, or that of the text and the images in an inline element. The result is null if the user cannot see anything.
    public PhysicalRect? Find(Element element)
    {
        var node = _page.Text.FindBox(element);
        if (node is { IsInHiddenBox: true })
        {
            return null;
        }

        if (node is not LayoutBox)
        {
            return FindContent(element);
        }

        return _finder.FindArea(element) is { IsEmpty: false } area
            ? area
            : null;
    }

    // The area of a scroll button or mark, or null if the user cannot see it
    public PhysicalRect? FindPart(LayoutNode node)
    {
        return !node.IsInHiddenBox && node.IsVisible && ScrollMarkTargets.FindArea(_page, node, null) is { IsEmpty: false } area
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
