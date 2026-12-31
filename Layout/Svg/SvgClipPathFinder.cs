using System.Numerics;
using HyperText.Css;
using HyperText.Css.Values;
using HyperText.Layout.Geometry;
using HyperText.Layout.Shapes;

namespace HyperText.Layout.Svg;

// The shapes for the property "clip-path" of an element in an SVG image
internal sealed class SvgClipPathFinder : ClipPathFinder
{
    private readonly SvgNode _node;

    public SvgClipPathFinder(SvgNode node)
    {
        _node = node;
    }

    protected override PaintPath FindBoxPath(CssValueKeyword box)
    {
        return PaintPath.CreateRectangle(_node.FindReferenceBox(box));
    }

    // The lengths of the style contain the zoom, so the box needs it as well.
    protected override PaintPath FindShapePath(CssValue shape, CssValueKeyword box)
    {
        var zoom = _node.Style.EffectiveZoom;
        var rect = _node.FindReferenceBox(box);
        var zoomedRect = new PaintRect(rect.Left * zoom, rect.Top * zoom, rect.Right * zoom, rect.Bottom * zoom);
        return BasicShapes.Create(shape, zoomedRect, zoom).Transform(Matrix3x2.CreateScale(1 / zoom));
    }
}
