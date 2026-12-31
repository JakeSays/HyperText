using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Dom.Svg;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Style;

namespace HyperText.Layout.Svg;

// The element "text" with everything in it
internal sealed class SvgText : SvgNode
{
    private readonly SvgScene _scene;
    private List<SvgTextFragment>? _fragments;
    private LayoutBlock? _block;
    private PaintRect? _bounds;
    private bool _hasBounds;

    public SvgTextSpan Root { get; }

    // The parts of the text in the order from the left to the right. The font depends on the size
    // on the screen, so they do not exist before.
    public List<SvgTextFragment> Fragments => _fragments ??= CreateFragments();

    // The block with the characters of the text
    public LayoutBlock Block
    {
        get
        {
            _fragments ??= CreateFragments();
            return _block!;
        }
    }

    // Whether the text is a copy that belongs to the element "use". The document contains it only
    // once.
    public bool IsCopy { get; }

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

    public SvgText(SvgScene scene, SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, bool isCopy)
        : base(element, style, viewport, parent)
    {
        _scene = scene;
        IsCopy = isCopy;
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

    private List<SvgTextFragment> CreateFragments()
    {
        var fragments = SvgTextLayout.Create(_scene, this, out var block);
        _block = block;
        return fragments;
    }

    private PaintRect? FindBounds()
    {
        // Even if none of its letters is visible, a text has a place for the bounds of its parent.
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
