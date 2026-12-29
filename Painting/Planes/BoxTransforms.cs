using System.Numerics;
using Std.Html.Layout.Anchors;
using Std.Html.Layout.Fragments;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Layers;
using Std.Html.Style;

namespace Std.Html.Painting.Planes;

// Tells the layout where transformed anchors are.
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
