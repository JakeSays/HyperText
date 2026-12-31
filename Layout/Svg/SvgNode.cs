using System;
using System.Numerics;
using HyperText.Css;
using HyperText.Dom.Svg;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Styles;
using HyperText.Style;
using HyperText.Style.Values;

namespace HyperText.Layout.Svg;

// A visible element of an SVG image. The same element can have several nodes, because "use"
// displays copies. All coordinates are in CSS pixels, while the lengths of the style contain the
// zoom.
internal abstract class SvgNode
{
    private Matrix3x2? _transform;
    private bool _isFindingTransform;

    public SvgElement Element { get; }

    public ComputedStyle Style { get; }

    // The size that percentages relate to
    public Vector2 Viewport { get; }

    public SvgContainer? Parent { get; }

    // The node that this one inherits from. In a text, this can be another part of the text.
    public virtual SvgNode? OuterNode => Parent;

    // From the coordinates inside of the element to those of its parent
    public Matrix3x2 Transform
    {
        get
        {
            if (_transform is { } transform)
            {
                return transform;
            }

            // The transformation can relate to the bounds, and the size of text relates to the
            // transformation.
            if (_isFindingTransform)
            {
                return Matrix3x2.Identity;
            }

            _isFindingTransform = true;
            var result = FindTransform();
            _transform = result;
            _isFindingTransform = false;
            return result;
        }
    }

    // The smallest rectangle around the shapes themselves, in the coordinates of the element. Their
    // lines do not count. The value is null if the element does not have any shape, so that it does
    // not count for the bounds of its parent.
    public abstract PaintRect? FillBounds { get; }

    // The same with the lines
    public virtual PaintRect? StrokeBounds => FillBounds;

    // The same as the first one for "getBoundingClientRect". A shape with a size of zero also has a
    // place.
    public virtual PaintRect Place => FillBounds ?? default;

    public bool IsVisible => Style.Text.Visibility is CssValueKeyword.Visible;

    protected SvgNode(SvgElement element, ComputedStyle style, Vector2 viewport, SvgContainer? parent)
    {
        Element = element;
        Style = style;
        Viewport = viewport;
        Parent = parent;
    }

    // The length in CSS pixels
    public float Resolve(StyleLength length, SvgAxis axis)
    {
        return Resolve(length, axis, Style.EffectiveZoom, Viewport);
    }

    public Vector2 Resolve(StyleLength x, StyleLength y)
    {
        return new Vector2(Resolve(x, SvgAxis.Horizontal), Resolve(y, SvgAxis.Vertical));
    }

    public static float Resolve(StyleLength length, SvgAxis axis, float zoom, Vector2 viewport)
    {
        var dimension = axis switch
        {
            SvgAxis.Horizontal => viewport.X,
            SvgAxis.Vertical => viewport.Y,
            SvgAxis.Diagonal => MathF.Sqrt(viewport.LengthSquared() / 2),
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "The axis is not defined."),
        };
        return length.ToSingle(dimension * zoom) / zoom;
    }

    // From the coordinates inside of the element to those of the screen
    public Matrix3x2 FindScreenTransform()
    {
        var transform = Transform;
        for (var ancestor = Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            transform *= ancestor.Transform;
        }

        return transform;
    }

    // The rectangle of the shape for the properties "clip-path", "mask", and "transform-box"
    public PaintRect FindReferenceBox(CssValueKeyword box)
    {
        return box switch
        {
            CssValueKeyword.PaddingBox or CssValueKeyword.ContentBox or CssValueKeyword.FillBox => Place,
            CssValueKeyword.MarginBox or CssValueKeyword.BorderBox or CssValueKeyword.StrokeBox => StrokeBounds ?? Place,
            CssValueKeyword.ViewBox => new PaintRect(0, 0, Viewport.X, Viewport.Y),
            _ => throw new ArgumentOutOfRangeException(nameof(box), box, "The box is not defined."),
        };
    }

    // The matrix of the property "transform" and those that are similar. The rectangle is in CSS
    // pixels.
    public static Matrix3x2 FindStyleTransform(SvgElement element, ComputedStyle style, PaintRect box)
    {
        // The lengths of the style contain the zoom, so the rectangle needs it as well.
        var zoom = style.EffectiveZoom;
        var usedBox = new PaintRect(box.Left * zoom, box.Top * zoom, box.Right * zoom, box.Bottom * zoom);
        var matrix = TransformFactory.Create(style, usedBox, MotionPath.Create(element, style));
        return new Matrix3x2(matrix.M11, matrix.M12, matrix.M21, matrix.M22, matrix.M41 / zoom, matrix.M42 / zoom);
    }

    protected virtual Matrix3x2 FindTransform()
    {
        return FindStyleTransform();
    }

    protected Matrix3x2 FindStyleTransform()
    {
        return StackingRules.HasTransform(Style)
            ? FindStyleTransform(Element, Style, FindReferenceBox(FindTransformBox()))
            : Matrix3x2.Identity;
    }

    // The width of a line that does not scale depends on the transformation, so its area cannot
    // influence the transformation.
    private CssValueKeyword FindTransformBox()
    {
        var box = Style.Effect.TransformBox;
        return box is CssValueKeyword.StrokeBox or CssValueKeyword.BorderBox && Style.Geometry.VectorEffect is CssValueKeyword.NonScalingStroke
            ? CssValueKeyword.FillBox
            : box;
    }
}
