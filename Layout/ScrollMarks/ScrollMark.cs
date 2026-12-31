using HyperText.Css.Selectors;
using HyperText.Layout.Boxes;
using HyperText.Style;

namespace HyperText.Layout.ScrollMarks;

// A scroll mark, or a link in an element with the property "scroll-target-group"
internal sealed class ScrollMark
{
    // The part or the link that has the states, such as ":target-current"
    public StyleTarget Target { get; }

    // The box or inline element of the mark itself
    public LayoutNode Node { get; }

    // What the mark stands for. For the mark of a column, it is the box around all columns. It is
    // null for a link to something that lacks a box, which still can be the current one if there is
    // nothing to scroll.
    public LayoutNode? Destination { get; }

    // The box that scrolls to the destination, or that of the window
    public LayoutBox Scroller { get; }

    public int? ColumnIndex => Node.ColumnIndex;

    // The node whose place in the document decides about the order of the marks
    public LayoutNode Origin => Target.PseudoElement is null
        ? Node
        : Destination!;

    // The style that decides where the destination should be. A column has one of its own.
    public ComputedStyle? DestinationStyle => ColumnIndex is null
        ? Destination?.Style
        : (Target.Element.RenderingData as ElementStyle)?.FindPseudoElement(CssPseudoElement.Column) ?? Destination?.Style;

    public ScrollMark(StyleTarget target, LayoutNode node, LayoutNode? destination, LayoutBox scroller)
    {
        Target = target;
        Node = node;
        Destination = destination;
        Scroller = scroller;
    }

    // The closest box around a node that scrolls, or the node itself
    public static LayoutBox FindScroller(LayoutNode? node, LayoutTree tree)
    {
        while (node is not null and not LayoutBox { IsScrollContainer: true })
        {
            node = node.Parent;
        }

        return node as LayoutBox ?? tree.Root;
    }
}
