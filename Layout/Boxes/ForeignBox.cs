using System.Numerics;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Boxes;

// The place of the HTML in an SVG image, which is the content of the element "foreignObject".
internal readonly struct ForeignBox
{
    public BoxFragment Fragment { get; }

    // The place in the coordinates of the HTML
    public PhysicalOffset Offset { get; }

    // From these coordinates to the distance from the corner of the image's box
    public Matrix3x2 Transform { get; }

    public LayoutReplaced Image => (LayoutReplaced)Fragment.Node.Parent!;

    public ForeignBox(BoxFragment fragment, PhysicalOffset offset, Matrix3x2 transform)
    {
        Fragment = fragment;
        Offset = offset;
        Transform = transform;
    }

    // The distance of a point in the HTML from the corner of the image's box
    public PhysicalOffset FindDistance(PhysicalOffset point)
    {
        var result = Vector2.Transform(new Vector2(point.Left.ToSingle(), point.Top.ToSingle()), Transform);
        return new PhysicalOffset(LayoutUnit.FromPixels(result.X), LayoutUnit.FromPixels(result.Y));
    }
}
