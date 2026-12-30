using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom.Svg;
using HyperText.Painting.Geometry;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// An element with other shapes in it: a group, a link, a copy with "use", or an image with coordinates of its own.
internal class SvgContainer : SvgNode
{
    private readonly Vector2 _offset;
    private PaintRect? _fillBounds;
    private PaintRect? _strokeBounds;
    private bool _hasBounds;

    public List<SvgNode> Children { get; } = [];

    // The size that percentages in the content relate to
    public Vector2 ContentViewport { get; }

    // From the coordinates of the content to those of the area with the clip, if both are different
    public Matrix3x2 ContentTransform { get; }

    // The area to which the content is limited, or null
    public PaintRect? Clip { get; }

    public override PaintRect? FillBounds
    {
        get
        {
            FindBounds();
            return _fillBounds;
        }
    }

    public override PaintRect? StrokeBounds
    {
        get
        {
            FindBounds();
            return _strokeBounds;
        }
    }

    // The offset is that of the element "use".
    public SvgContainer(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, Vector2 offset = default)
        : base(element, style, viewport, parent)
    {
        _offset = offset;
        ContentViewport = viewport;
        ContentTransform = Matrix3x2.Identity;
    }

    // An image with coordinates of its own. The area is in the coordinates of the parent.
    public SvgContainer(
        SvgElement element,
        ComputedStyle style,
        Vector2 viewport,
        SvgContainer? parent,
        PaintRect area,
        Matrix3x2 viewBoxTransform,
        Vector2 contentViewport)
        : base(element, style, viewport, parent)
    {
        ContentViewport = contentViewport;
        ContentTransform = viewBoxTransform * Matrix3x2.CreateTranslation(area.TopLeft);
        if (style.Box.OverflowX is CssValueKeyword.Hidden or CssValueKeyword.Clip or CssValueKeyword.Scroll)
        {
            // An empty area hides everything.
            Clip = Matrix3x2.Invert(ContentTransform, out var inverse)
                ? area.Transform(inverse)
                : default;
        }
    }

    protected override Matrix3x2 FindTransform()
    {
        return ContentTransform * Matrix3x2.CreateTranslation(_offset) * FindStyleTransform();
    }

    private void FindBounds()
    {
        if (_hasBounds)
        {
            return;
        }

        _hasBounds = true;
        foreach (var child in Children)
        {
            if (child.FillBounds is { } fillBounds)
            {
                _fillBounds = Unite(_fillBounds, fillBounds.Transform(child.Transform));
            }

            if (child.StrokeBounds is { } strokeBounds)
            {
                _strokeBounds = Unite(_strokeBounds, strokeBounds.Transform(child.Transform));
            }
        }
    }

    // An area whose width is zero still counts, for example that of a vertical line.
    private static PaintRect Unite(PaintRect? first, PaintRect second)
    {
        return first is { } rect
            ? new PaintRect(
                float.Min(rect.Left, second.Left),
                float.Min(rect.Top, second.Top),
                float.Max(rect.Right, second.Right),
                float.Max(rect.Bottom, second.Bottom))
            : second;
    }
}
