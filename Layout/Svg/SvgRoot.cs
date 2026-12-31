using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// The outermost element of an image. The property "transform" applies to its box, like that of an
// HTML element.
internal sealed class SvgRoot : SvgContainer
{
    private readonly Matrix3x2 _viewBoxTransform;

    // The size of the box in CSS pixels
    public Vector2 Size { get; }

    // How much another page distorts the finished image
    public Vector2 ImageScale { get; }

    public SvgRoot(SvgRootElement element, ComputedStyle style, Vector2 viewport, Vector2 size, Matrix3x2 viewBoxTransform, Vector2 imageScale)
        : base(element, style, viewport, null)
    {
        Size = size;
        ImageScale = imageScale;
        _viewBoxTransform = viewBoxTransform;
    }

    protected override Matrix3x2 FindTransform()
    {
        return _viewBoxTransform * Matrix3x2.CreateScale(Style.EffectiveZoom);
    }
}
