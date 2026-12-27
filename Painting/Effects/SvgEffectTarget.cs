using System.Numerics;
using Std.Html.Css;
using Std.Html.Css.Values;
using Std.Html.Layout.Geometry;
using Std.Html.Painting.Backgrounds;
using Std.Html.Painting.Boxes;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Svg;

namespace Std.Html.Painting.Effects;

// A shape or a group of an SVG image
internal sealed class SvgEffectTarget : EffectTarget
{
    private readonly SvgNode _node;

    public override Matrix3x2 UserSpace => Matrix3x2.Identity;

    public override Matrix3x2 MaskTransform => Matrix3x2.CreateScale(1 / Style.EffectiveZoom);

    public override PaintRect ReferenceBox => _node.FillBounds ?? default;

    public override PaintRect FilterBox => ReferenceBox;

    public override Vector2 FilterViewport => _node.Viewport;

    public override Vector2 FilterOrigin => Vector2.Zero;

    public override float FilterScale => 1;

    public override float FunctionScale => 1 / Style.EffectiveZoom;

    public SvgEffectTarget(SvgNode node)
        : base(node.Element, node.Style)
    {
        _node = node;
    }

    public override PaintPath FindBoxPath(CssValueKeyword box)
    {
        return PaintPath.CreateRectangle(_node.FindReferenceBox(box));
    }

    // The lengths of the style contain the zoom, so the box needs it as well.
    public override PaintPath FindShapePath(CssValue shape, CssValueKeyword box)
    {
        var zoom = Style.EffectiveZoom;
        var rect = _node.FindReferenceBox(box);
        var zoomedRect = new PaintRect(rect.Left * zoom, rect.Top * zoom, rect.Right * zoom, rect.Bottom * zoom);
        return BasicShapes.Create(shape, zoomedRect, zoom).Transform(Matrix3x2.CreateScale(1 / zoom));
    }

    public override BackgroundArea FindMaskArea(BackgroundLayer layer)
    {
        var paintRect = FindZoomedRect(layer.Clip is CssValueKeyword.NoClip or CssValueKeyword.Text
            ? CssValueKeyword.StrokeBox
            : layer.Clip);
        return new BackgroundArea(paintRect, FindZoomedRect(layer.Origin), default, default, BoxSides.All, false);
    }

    private PhysicalRect FindZoomedRect(CssValueKeyword box)
    {
        var zoom = Style.EffectiveZoom;
        var rect = _node.FindReferenceBox(box);
        return new PhysicalRect(
            new PhysicalOffset(LayoutUnit.FromPixels(rect.Left * zoom), LayoutUnit.FromPixels(rect.Top * zoom)),
            new PhysicalSize(LayoutUnit.FromPixels(rect.Width * zoom), LayoutUnit.FromPixels(rect.Height * zoom)));
    }
}
