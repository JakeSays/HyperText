using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Anchors;

// An element that other boxes can relate to, and its place in one of the boxes around it
internal sealed class AnchorPlace
{
    public LayoutNode Node { get; }

    public AnchorArea Area { get; }

    // The part that is not cut off by the boxes between the anchor and this one. The value is null
    // if nothing is left.
    public PhysicalRect? VisibleArea { get; }

    // Whether the anchor is in an absolute box that directly relates to this one. Such boxes only
    // know those before them.
    public bool IsAbsolute { get; }

    public AnchorPlace(LayoutNode node, AnchorArea area, PhysicalRect? visibleArea, bool isAbsolute)
    {
        Node = node;
        Area = area;
        VisibleArea = visibleArea;
        IsAbsolute = isAbsolute;
    }

    public AnchorPlace Move(PhysicalOffset distance)
    {
        return new AnchorPlace(Node, Area.Move(distance), VisibleArea?.Move(distance), IsAbsolute);
    }

    // The area of an element with several parts, for example in two lines
    public AnchorPlace Unite(AnchorPlace other)
    {
        var visibleArea = VisibleArea is { } own && other.VisibleArea is { } otherArea
            ? Unite(own, otherArea)
            : VisibleArea ?? other.VisibleArea;
        return new AnchorPlace(Node, new AnchorArea(Unite(Area.Bounds, other.Area.Bounds)), visibleArea, IsAbsolute);
    }

    // Empty parts do not count, for example those in the lines around a block in an inline element.
    // If there is nothing else, the last one counts.
    private static PhysicalRect Unite(PhysicalRect first, PhysicalRect second)
    {
        if (first.IsEmpty)
        {
            return second;
        }

        return second.IsEmpty
            ? first
            : first.UniteEvenIfEmpty(second);
    }
}
