using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// The content of an element that others refer to, such as a pattern. The property "transform" has another meaning there, so it
// does not change the content itself.
internal sealed class SvgResource : SvgContainer
{
    private readonly Matrix3x2 _transform;

    public SvgResource(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, Matrix3x2 transform)
        : base(element, style, viewport, parent)
    {
        _transform = transform;
    }

    protected override Matrix3x2 FindTransform()
    {
        return _transform;
    }
}
