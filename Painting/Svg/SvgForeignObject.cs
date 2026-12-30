using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Fragments;
using HyperText.Layout.Geometry;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// The element "foreignObject", which contains HTML. Its boxes have the pixels of the screen as their coordinates, like those of
// the page.
internal sealed class SvgForeignObject : SvgNode
{
    public BoxFragment Box { get; }

    // The place of the box in its own coordinates
    public PhysicalOffset Offset { get; }

    // From the coordinates of the box to those of the image
    public Matrix3x2 BoxTransform => Matrix3x2.CreateScale(1 / Style.EffectiveZoom);

    public override PaintRect? FillBounds { get; }

    public SvgForeignObject(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, PaintRect area, BoxFragment box)
        : base(element, style, viewport, parent)
    {
        FillBounds = area;
        Box = box;
        var place = area.TopLeft * style.EffectiveZoom;
        Offset = new PhysicalOffset(LayoutUnit.Floor(place.X), LayoutUnit.Floor(place.Y));
    }
}
