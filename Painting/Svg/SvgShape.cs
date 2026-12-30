using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Css;
using HyperText.Css.Shapes;
using HyperText.Dom.Svg;
using HyperText.Painting.Display;
using HyperText.Painting.Geometry;
using HyperText.Painting.Skia;
using HyperText.Style;

namespace HyperText.Painting.Svg;

// A line, a rectangle, a path, or another shape.
internal sealed class SvgShape : SvgNode
{
    private readonly PaintRect? _fillBounds;
    private PaintRect? _strokeBounds;

    // The path is null if the shape is not visible at all, for example a circle whose radius is zero.
    public PaintPath? Path { get; }

    public StrokeStyle Stroke => field ??= SvgStrokes.Create(this);

    // Whether symbols can be at the corners of the shape.
    public bool AllowsMarkers => Element is SvgLineElement or SvgPolylineElement or SvgPolygonElement or SvgPathElement;

    // Whether the width of the line does not depend on transformations.
    public bool HasFixedStroke => Style.Geometry.VectorEffect is CssValueKeyword.NonScalingStroke;

    public override PaintRect? FillBounds => _fillBounds;

    public override PaintRect Place { get; }

    public override PaintRect? StrokeBounds
    {
        get
        {
            if (Path is null || !SvgPaints.HasStroke(Style))
            {
                return _fillBounds;
            }

            // The gaps of the line do not matter.
            return _strokeBounds ??= SkiaPaths.FindStrokeBounds(Path, Stroke.WithoutDashes()).Unite(_fillBounds ?? default);
        }
    }

    // From the coordinates of the shape to those in which the line has its fixed width. These only contain the screen scale.
    public Matrix3x2 FindFixedStrokeTransform()
    {
        var transform = FindScreenTransform() * Matrix3x2.CreateScale(FindImageScale() / Style.EffectiveZoom);
        transform.Translation = Vector2.Zero;
        return transform;
    }

    private Vector2 FindImageScale()
    {
        var outermost = Parent;
        while (outermost?.Parent is { } parent)
        {
            outermost = parent;
        }

        return (outermost as SvgRoot)?.ImageScale ?? Vector2.One;
    }

    // How much larger a symbol becomes because of the width of the line
    public float FindMarkerScale()
    {
        if (!HasFixedStroke)
        {
            return Stroke.Width;
        }

        var transform = FindFixedStrokeTransform();
        if (!Matrix3x2.Invert(transform, out _))
        {
            return 0;
        }

        var squares = new Vector2(transform.M11, transform.M12).LengthSquared() + new Vector2(transform.M21, transform.M22).LengthSquared();
        return Stroke.Width / MathF.Sqrt(squares / 2);
    }

    public List<SvgMarkerPosition> FindMarkerPositions()
    {
        return Element is SvgPathElement && Style.Geometry.D is CssPathValue path
            ? SvgMarkerFinder.Find(path.Segments)
            : SvgMarkerFinder.Find(Path ?? PaintPath.Empty);
    }

    // The bounds are null if they follow from the path.
    public SvgShape(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent, PaintPath? path, PaintRect? bounds = null)
        : base(element, style, viewport, parent)
    {
        Path = path;
        _fillBounds = path is null
            ? null
            : bounds ?? path.FindTightBounds();
        Place = _fillBounds ?? bounds ?? default;
    }
}
