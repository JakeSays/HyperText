using System.Numerics;
using HyperText.Layout.Anchors;
using HyperText.Layout.Boxes;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;

namespace HyperText.Layout.Scrolling;

// The place of a box inside of a container, including the transforms between the two. The
// coordinates of the box start at the offset, and the matrix changes them into those of the
// container afterward.
internal readonly struct ContentPlace
{
    private readonly PhysicalOffset _offset;
    private readonly Matrix4x4? _matrix;

    // The place of the container itself in the coordinates of the result, which is zero for its own
    // ones
    public ContentPlace(PhysicalOffset offset)
        : this(offset, null)
    {
    }

    private ContentPlace(PhysicalOffset offset, Matrix4x4? matrix)
    {
        _offset = offset;
        _matrix = matrix;
    }

    // The place of a box in this one
    public ContentPlace FindInner(LayoutTree tree, BoxFragment parent, BoxFragment box, PhysicalOffset boxOffset)
    {
        var offset = _offset + boxOffset;
        if (tree.Transforms.FindInnerMatrix(parent.Style, parent.Size, box, boxOffset) is not { } innerMatrix)
        {
            return new ContentPlace(offset, _matrix);
        }

        innerMatrix = tree.Transforms.SharesSpace(parent.Style)
            ? innerMatrix
            : Flatten(innerMatrix);
        var matrix = innerMatrix * Matrix4x4.CreateTranslation(offset.Left.ToSingle(), offset.Top.ToSingle(), 0) * (_matrix ?? Matrix4x4.Identity);
        return new ContentPlace(default, matrix);
    }

    // Changes the coordinates of a rectangle in the box into those of the container.
    public PhysicalRect FindArea(PhysicalRect rect)
    {
        rect = rect.Move(_offset);
        return _matrix is { } matrix
            ? new AnchorArea(rect).Transform(matrix).Bounds
            : rect;
    }

    // Moves everything into the plane of the box around it, except for boxes that share a space.
    private static Matrix4x4 Flatten(Matrix4x4 matrix)
    {
        matrix.M13 = 0;
        matrix.M23 = 0;
        matrix.M33 = 0;
        matrix.M43 = 0;
        return matrix;
    }
}
