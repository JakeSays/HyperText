using System.Numerics;
using HyperText.Dom;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Positions;
using HyperText.Layout.Svg;
using HyperText.Painting.Scrolling;
using HyperText.Style;

namespace HyperText.Painting.Pages;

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

    // How close the box is to the user, if it shares its space with others. The largest number is
    // in front.
    public float Depth { get; }

    // The scroll bar of the box at the point, or null
    public ScrollbarHit? Scrollbar { get; }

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

    // Whether letters are at the point. Generated content does not count.
    public bool IsText { get; }

    public PageHit(LayoutNode node, BoxFragment box, Vector2 point, ScrollbarHit? scrollbar = null)
        : this(node, box, point, null, node.Style, 0, scrollbar, node is LayoutText { Source: Dom.Text })
    {
    }

    private PageHit(
        LayoutNode node,
        BoxFragment box,
        Vector2 point,
        Element? element,
        ComputedStyle style,
        float depth,
        ScrollbarHit? scrollbar,
        bool isText)
    {
        IsText = isText;
        Scrollbar = scrollbar;
        Depth = depth;
        Node = node;
        Box = box;
        Point = point;
        _element = element;
        Style = style;
    }

    // The same place with an element that does not have a box, such as a shape in an image
    public PageHit WithElement(Element element, ComputedStyle style)
    {
        return new PageHit(Node, Box, Point, element, style, Depth, Scrollbar, IsText);
    }

    public PageHit WithDepth(float depth)
    {
        return new PageHit(Node, Box, Point, _element, Style, depth, Scrollbar, IsText);
    }

    // The same for the letters in such an image
    public PageHit WithText()
    {
        return new PageHit(Node, Box, Point, _element, Style, Depth, Scrollbar, true);
    }

    // The closest position in the texts of an SVG image. The result is null if the image does not
    // contain any, or if the point is somewhere else.
    public DomPosition? FindPositionInDrawing(SvgScene shapes)
    {
        if (Box is not { Node: LayoutReplaced { Source: SvgRootElement svg } })
        {
            return null;
        }

        var distance = Box.Borders + Box.Padding;
        return SvgPositionFinder.Find(shapes, svg, Point - new Vector2(distance.Left.ToSingle(), distance.Top.ToSingle()));
    }

    // The closest position in the document, or null if the page is empty. An SVG image counts as a
    // single character.
    public DomPosition? FindPosition()
    {
        var point = new PhysicalOffset(LayoutUnit.FromPixels(Point.X), LayoutUnit.FromPixels(Point.Y));
        return Node is LayoutText text
            ? PositionFinder.FindInText(text, Box, point)
            : PositionFinder.Find(Box, point);
    }
}
