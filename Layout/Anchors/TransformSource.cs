using System.Numerics;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Style;

namespace HyperText.Layout.Anchors;

// Finds the transforms of boxes. The painting code replaces this object, because the layout itself
// does not need any transforms.
internal class TransformSource
{
    public static readonly TransformSource None = new();

    // The matrix of a box, or null if it does not have one. The coordinates start at the corner of
    // the box.
    public virtual Matrix4x4? Find(BoxFragment box)
    {
        return null;
    }

    // Whether the children of a box are in the same space as the box itself, because of
    // "transform-style: preserve-3d".
    public virtual bool SharesSpace(ComputedStyle style)
    {
        return false;
    }

    // The matrix of the property "perspective" for everything directly in a box of this size, or
    // null.
    public virtual Matrix4x4? FindPerspective(ComputedStyle style, PhysicalSize size)
    {
        return null;
    }

    // The matrix of a box at a place in another one, together with the perspective of the other
    // one, or null if nothing changes. The coordinates start at the corner of the inner box.
    public Matrix4x4? FindInnerMatrix(ComputedStyle containerStyle, PhysicalSize containerSize, BoxFragment box, PhysicalOffset offset)
    {
        if (!box.Style.HasTransform || box.IsInlineBox)
        {
            return null;
        }

        var matrix = Find(box);
        if (FindPerspective(containerStyle, containerSize) is not { } perspective)
        {
            return matrix;
        }

        var move = Matrix4x4.CreateTranslation(offset.Left.ToSingle(), offset.Top.ToSingle(), 0);
        var moveBack = Matrix4x4.CreateTranslation(-offset.Left.ToSingle(), -offset.Top.ToSingle(), 0);
        return (matrix ?? Matrix4x4.Identity) * move * perspective * moveBack;
    }
}
