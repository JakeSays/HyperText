using System;
using System.Collections.Generic;
using System.Numerics;
using Std.Html.Dom.Svg;
using Std.Html.Painting.Geometry;
using Std.Html.Style;

namespace Std.Html.Painting.Svg;

// The element "text" with everything in it
internal sealed class SvgText : SvgNode
{
    private readonly SvgScene _scene;
    private List<SvgTextFragment>? _fragments;
    private PaintRect? _bounds;
    private bool _hasBounds;

    public SvgTextSpan Root { get; }

    // The parts of the text in the order from the left to the right. The font depends on the size on the screen, so they do not
    // exist before.
    public List<SvgTextFragment> Fragments => _fragments ??= SvgTextLayout.Create(_scene, this);

    public override PaintRect? FillBounds
    {
        get
        {
            if (!_hasBounds)
            {
                _hasBounds = true;
                _bounds = FindBounds();
            }

            return _bounds;
        }
    }

    // Chromium does not calculate the exact line around letters either.
    public override PaintRect? StrokeBounds => FillBounds is { IsEmpty: false } bounds && SvgPaints.HasStroke(Style)
        ? bounds.Expand(Resolve(Style.Shape.StrokeWidth, SvgAxis.Diagonal))
        : FillBounds;

    public SvgText(SvgScene scene, SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent)
        : base(element, style, viewport, parent)
    {
        _scene = scene;
        Root = new SvgTextSpan(scene, this, element, style, null);
    }

    // How many pixels of the screen a unit has. If the directions differ, this is between both.
    public float FindScreenScale()
    {
        var transform = FindScreenTransform();
        var squares = (transform.M11 * transform.M11)
            + (transform.M12 * transform.M12)
            + (transform.M21 * transform.M21)
            + (transform.M22 * transform.M22);

        // The calculation of a rotation has tiny errors, which must not choose another font size.
        const int Digits = 5;
        const float SmallestRoundedScale = 0.1f;
        var scale = MathF.Sqrt(squares / 2);
        return scale > SmallestRoundedScale
            ? MathF.Round(scale, Digits)
            : scale;
    }

    private PaintRect? FindBounds()
    {
        // A text without visible letters still has a place for the bounds of its parent.
        PaintRect? bounds = Root.Content.Exists(static item => item is SvgTextSpan)
            ? default(PaintRect)
            : null;
        foreach (var fragment in Fragments)
        {
            var fragmentBounds = fragment.FindBounds();
            bounds = bounds is { IsEmpty: false } previous
                ? previous.Unite(fragmentBounds)
                : fragmentBounds;
        }

        return bounds;
    }
}
