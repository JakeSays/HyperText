using HyperText.Layout.Geometry;

namespace HyperText.Layout.Anchors;

// The areas of a container for an absolute box. If the container can scroll, a box with an anchor
// can use all of its content.
internal readonly struct ContainerAreas
{
    // The area that the position relates to. In a grid, it can be a part of the container.
    public PhysicalRect Area { get; }

    public PhysicalRect AnchoredArea { get; }

    // The area that the box can overlap if it is too large
    public PhysicalRect LimitArea { get; }

    public PhysicalRect AnchoredLimitArea { get; }

    public ContainerAreas(PhysicalRect area, PhysicalRect anchoredArea, PhysicalRect limitArea, PhysicalRect anchoredLimitArea)
    {
        Area = area;
        AnchoredArea = anchoredArea;
        LimitArea = limitArea;
        AnchoredLimitArea = anchoredLimitArea;
    }
}
