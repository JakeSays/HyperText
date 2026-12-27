using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using Std.Html.Painting.Filters;
using Std.Html.Painting.Geometry;
using Std.Html.Painting.Pages;

namespace Std.Html.Painting.Display;

// Collects the steps of a display list. Steps that do not have a visible result are left out.
internal sealed class DisplayListBuilder
{
    private readonly List<PaintStep> _steps = [];

    // For each open save step or layer: its index, and the number of drawing steps before it
    private readonly Stack<(int Index, int DrawingCount)> _openSteps = new();
    private int _drawingCount;

    private readonly RenderingLimits _limits;

    // The number of all shapes, and of those in images and patterns
    private long _shapeCount;
    private long _innerShapeCount;
    private int _depth;

    // An image or a pattern that would exceed the limits is left out.
    public DisplayListBuilder(RenderingLimits limits)
    {
        _limits = limits;
    }

    public DisplayList Build()
    {
        return new DisplayList([.. _steps], _shapeCount, _depth);
    }

    public void Add(DrawingStep step)
    {
        if (step.InnerDrawing is { } drawing)
        {
            if (_innerShapeCount + drawing.ShapeCount > _limits.MaximumShapeCount || drawing.Depth >= _limits.MaximumImageDepth)
            {
                return;
            }

            _innerShapeCount += drawing.ShapeCount;
            _shapeCount += drawing.ShapeCount;
            _depth = int.Max(_depth, drawing.Depth + 1);
        }

        _shapeCount++;
        _drawingCount++;
        _steps.Add(step);
    }

    public void Fill(PaintRect rect, PaintColor color)
    {
        Fill(new RoundedRect(rect), color);
    }

    public void Fill(RoundedRect shape, PaintColor color, float blur = 0, bool hasSoftEdges = true)
    {
        if (!shape.IsEmpty && !color.IsTransparent)
        {
            Add(new FillStep(shape, new SolidFill(color), default, blur, hasSoftEdges));
        }
    }

    // The origin is the place of the corner of a gradient at the top left.
    public void Fill(PaintRect rect, PaintFill fill, Vector2 origin)
    {
        var isInvisible = rect.IsEmpty || fill is SolidFill { Color.IsTransparent: true };
        if (!isInvisible)
        {
            Add(new FillStep(new RoundedRect(rect), fill, origin));
        }
    }

    public void FillRing(RoundedRect outer, RoundedRect inner, PaintColor color, float blur = 0)
    {
        if (outer.IsEmpty || color.IsTransparent)
        {
            return;
        }

        if (inner.IsEmpty)
        {
            Fill(outer, color, blur);
            return;
        }

        Add(new RingStep(outer, inner, color, blur));
    }

    public void FillPolygon(Vector2[] points, PaintColor color)
    {
        if (!color.IsTransparent)
        {
            Add(new PolygonStep(points, color));
        }
    }

    // The path is filled if the line does not have a width.
    public void DrawPath(PaintPath path, PaintColor color, float? lineWidth = null, bool hasSoftEdges = true)
    {
        if (!color.IsTransparent)
        {
            var stroke = lineWidth is { } width
                ? new StrokeStyle(width)
                : null;
            Add(new PathStep(path, new SolidFill(color), 1, stroke, hasSoftEdges));
        }
    }

    public void DrawStroke(PaintPath path, PaintColor color, StrokeStyle stroke)
    {
        if (!color.IsTransparent)
        {
            Add(new PathStep(path, new SolidFill(color), 1, stroke, true));
        }
    }

    public void DrawLine(Vector2 start, Vector2 end, float width, DashPattern? dashes, PaintColor color)
    {
        if (!color.IsTransparent)
        {
            Add(new LineStep(start, end, width, dashes, color));
        }
    }

    public void DrawOutline(RoundedRect shape, float width, DashPattern? dashes, PaintColor color, bool hasSoftEdges = true)
    {
        if (!color.IsTransparent)
        {
            Add(new OutlineStep(shape, width, dashes, color, hasSoftEdges));
        }
    }

    public void Save()
    {
        Open(SaveStep.Instance);
    }

    public void BeginLayer(float opacity, PaintBlendMode blendMode = PaintBlendMode.Normal, bool isLuminance = false)
    {
        Open(new LayerStep(opacity, blendMode, isLuminance));
    }

    // The filter changes the next steps after they are complete. It counts like the shapes of an image.
    public void BeginFilter(PaintFilter filter)
    {
        if (_innerShapeCount + filter.Weight > _limits.MaximumShapeCount)
        {
            BeginLayer(1);
            return;
        }

        _innerShapeCount += filter.Weight;
        Open(new LayerStep(1, PaintBlendMode.Normal, false, filter));
    }

    // Everything outside of the next steps disappears from the current layer.
    public void BeginMask()
    {
        BeginLayer(1, PaintBlendMode.Mask);
    }

    // Ends the last layer, or goes back to the last save step. If nothing was drawn since then, its steps are not necessary.
    // An empty mask still matters, because it hides everything.
    public void Restore()
    {
        var (index, drawingCount) = _openSteps.Pop();
        var hasEffect = _steps[index] is LayerStep layer
            && (BlendModes.ChangesEmptyPlaces(layer.BlendMode) || layer.Filter is { HasOwnContent: true });
        if (_drawingCount == drawingCount && !hasEffect)
        {
            _steps.RemoveRange(index, _steps.Count - index);
            return;
        }

        _drawingCount++;
        _steps.Add(RestoreStep.Instance);
    }

    public void Clip(PaintRect rect, bool hasSoftEdges = true)
    {
        _steps.Add(new ClipStep(new RoundedRect(rect), false, hasSoftEdges));
    }

    public void Clip(RoundedRect shape)
    {
        _steps.Add(new ClipStep(shape, false, true));
    }

    // The edges of a rectangle are usually on whole pixels. The gaps in an underline are not, and Chrome cuts them without soft
    // edges.
    public void ClipOut(RoundedRect shape)
    {
        if (!shape.IsEmpty)
        {
            _steps.Add(new ClipStep(shape, true, shape.IsRounded));
        }
    }

    public void ClipPolygon(Vector2[] points, bool hasSoftEdges, bool isInverted = false)
    {
        _steps.Add(new PolygonClipStep(points, hasSoftEdges, isInverted));
    }

    public void ClipPaths(ImmutableArray<PaintPath> paths)
    {
        _steps.Add(new PathClipStep(paths));
    }

    public void Transform(Matrix3x2 matrix)
    {
        Transform(new Matrix4x4(matrix));
    }

    public void Transform(Matrix4x4 matrix)
    {
        if (!matrix.IsIdentity)
        {
            _steps.Add(new TransformStep(matrix));
        }
    }

    private void Open(PaintStep step)
    {
        _openSteps.Push((_steps.Count, _drawingCount));
        _steps.Add(step);
    }
}
