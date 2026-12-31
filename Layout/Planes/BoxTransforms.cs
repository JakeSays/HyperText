using System.Numerics;
using HyperText.Layout.Anchors;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Style;

namespace HyperText.Layout.Planes;

// Passes the places of transformed anchors to the layout.
internal sealed class BoxTransforms : TransformSource
{
    public static readonly BoxTransforms Instance = new();

    private BoxTransforms()
    {
    }

    public override Matrix4x4? Find(BoxFragment box)
    {
        return StackingRules.HasTransform(box.Style)
            ? TransformFactory.Create(box, default)
            : null;
    }

    public override bool SharesSpace(ComputedStyle style)
    {
        return StackingRules.SharesSpace(style);
    }

    public override Matrix4x4? FindPerspective(ComputedStyle style, PhysicalSize size)
    {
        return StackingRules.HasPerspective(style)
            ? TransformFactory.CreateForChildren(style, new PhysicalRect(default, size))
            : null;
    }
}
