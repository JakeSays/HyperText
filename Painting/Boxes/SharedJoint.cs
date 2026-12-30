using HyperText.Layout.Geometry;

namespace HyperText.Painting.Boxes;

// The place where shared borders of a table meet.
internal readonly struct SharedJoint
{
    public LogicalSize Size { get; }

    // Whether the border in question covers the place.
    public bool IsCovered { get; }

    public SharedJoint(LogicalSize size, bool isCovered)
    {
        Size = size;
        IsCovered = isCovered;
    }
}
