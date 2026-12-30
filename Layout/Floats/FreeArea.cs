using HyperText.Layout.Geometry;

namespace HyperText.Layout.Floats;

// A free area beside or below floating boxes
internal readonly struct FreeArea
{
    public FlowRect Rect { get; }

    // The floating boxes at the area, or null if all of them are usual rectangles
    public ShapedAreas? Shapes { get; }

    public FreeArea(FlowRect rect, ShapedAreas? shapes = null)
    {
        Rect = rect;
        Shapes = shapes;
    }
}
