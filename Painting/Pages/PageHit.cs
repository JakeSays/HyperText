using System.Numerics;
using Std.Html.Dom;
using Std.Html.Layout.Boxes;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Layout.Positions;
using Std.Html.Style;

namespace Std.Html.Painting.Pages;

// What is at a point of a page
internal readonly struct PageHit
{
    private readonly Element? _element;

    // The text or box at the point
    public LayoutNode Node { get; }

    // The box itself, or the block with the line
    public BoxFragment Box { get; }

    // The distance of the point from the corner of the box
    public Vector2 Point { get; }

    // The style of what is at the point, for example with the shape of the mouse pointer
    public ComputedStyle Style { get; }

    // The deepest element, or null if the point is outside of all elements.
    public Element? Element
    {
        get
        {
            if (_element is not null)
            {
                return _element;
            }

            var node = Node;
            while (node is not null)
            {
                switch (node.Source)
                {
                    case Element element:
                        return element;
                    case Dom.Text text:
                        return text.GetComposedParent() as Element;
                    default:
                        node = node.Parent;
                        break;
                }
            }

            return null;
        }
    }

    public PageHit(LayoutNode node, BoxFragment box, Vector2 point)
        : this(node, box, point, null, node.Style)
    {
    }

    private PageHit(LayoutNode node, BoxFragment box, Vector2 point, Element? element, ComputedStyle style)
    {
        Node = node;
        Box = box;
        Point = point;
        _element = element;
        Style = style;
    }

    // The same place with an element that does not have a box, such as a shape in an image
    public PageHit WithElement(Element element, ComputedStyle style)
    {
        return new PageHit(Node, Box, Point, element, style);
    }

    // The closest position in the document, or null if the page is empty.
    public DomPosition? FindPosition()
    {
        var point = new PhysicalOffset(LayoutUnit.FromPixels(Point.X), LayoutUnit.FromPixels(Point.Y));
        return Node is LayoutText text
            ? PositionFinder.FindInText(text, Box, point)
            : PositionFinder.Find(Box, point);
    }
}
