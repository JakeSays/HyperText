using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Layout.Layers;
using HyperText.Layout.Paths;
using HyperText.Painting.Filters;
using HyperText.Painting.Skia;

namespace HyperText.Painting.Display;

// Collects the steps of a display list. Steps that do not have a visible result are left out.
internal sealed class DisplayListBuilder
{
    private readonly List<PaintStep> _steps = [];

    private readonly Stack<OpenStep> _openSteps = new();
    private int _drawingCount;

    private readonly RenderingLimits _limits;

    // The number of all shapes, and of those in images and patterns
    private long _shapeCount;
    private long _innerShapeCount;
    private int _depth;

    // Whether a layer with a changed copy of its background exists
    public bool HasBackdrop { get; private set; }

    // Whether something since the last save step mixes its colors with those behind it
    public bool HasBlending => _openSteps.TryPeek(out var step) && step.HasBlending;

    // An image or a pattern that would exceed the limits is left out.
    public DisplayListBuilder(RenderingLimits limits)
    {
        _limits = limits;
    }

    public DisplayList Build()
    {
        return new DisplayList([.. _steps], _shapeCount, _depth);
    }

    public DisplayListMark Mark()
    {
        return new DisplayListMark(_steps.Count, _shapeCount, _drawingCount);
    }

    // Removes everything after a mark and returns it as a list of its own. All layers and saved
    // states since the mark must be complete.
    public DisplayList Cut(DisplayListMark start)
    {
        var content = _drawingCount == start.DrawingCount
            ? DisplayList.Empty
            : new DisplayList([.. _steps.GetRange(start.StepCount, _steps.Count - start.StepCount)], _shapeCount - start.ShapeCount, _depth);
        _steps.RemoveRange(start.StepCount, _steps.Count - start.StepCount);
        _shapeCount = start.ShapeCount;
        _drawingCount = start.DrawingCount;
        return content;
    }

    // Whether the limits allow to draw a list once more.
    public bool AllowsCopy(DisplayList list)
    {
        if (_innerShapeCount + list.ShapeCount > _limits.MaximumSvgShapeCount)
        {
            return false;
        }

        _innerShapeCount += list.ShapeCount;
        return true;
    }

    public void Add(DrawingStep step)
    {
        if (step.InnerDrawing is { } drawing)
        {
            if (_innerShapeCount + drawing.ShapeCount > _limits.MaximumSvgShapeCount || drawing.Depth >= _limits.MaximumSvgImageDepth)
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

    // Draws everything in another list at the current place.
    public void Add(DisplayList list)
    {
        if (list.Entries.IsEmpty)
        {
            return;
        }

        _shapeCount += list.ShapeCount;
        _depth = int.Max(_depth, list.Depth);
        _drawingCount++;
        _steps.AddRange(list.Entries);
    }

    // The same for a list that can be at another place.
    public void Add(StoredStep step)
    {
        _shapeCount += step.List.ShapeCount;
        _depth = int.Max(_depth, step.List.Depth);
        _drawingCount++;
        _steps.Add(step);
    }

    public void Add(LinkStep link)
    {
        if (!link.Area.IsEmpty)
        {
            _drawingCount++;
            _steps.Add(link);
        }
    }

    public void Fill(PaintRect rect, PaintColor color)
    {
        Fill(new RoundedRect(rect), color);
    }

    public void Fill(RoundedRect shape, PaintColor color, float blur = 0, bool hasSoftEdges = true)
    {
        if (!shape.IsEmpty && !color.IsTransparent)
        {
            Add(new FillStep(shape.FixPath(), new SolidFill(color), default, blur, hasSoftEdges));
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

        if ((outer.NeedsPath || inner.NeedsPath) && SkiaPaths.Subtract(outer.CreatePath(), [inner.CreatePath()]) is { } path)
        {
            Fill(new RoundedRect(outer.Rect, path), color, blur);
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
            Add(new OutlineStep(shape.FixPath(), width, dashes, color, hasSoftEdges));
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

    // The filter changes the next steps after they are complete. It counts like the shapes of an
    // image.
    public void BeginFilter(PaintFilter filter)
    {
        if (_innerShapeCount + filter.Weight > _limits.MaximumSvgShapeCount)
        {
            BeginLayer(1);
            return;
        }

        _innerShapeCount += filter.Weight;
        Open(new LayerStep(1, PaintBlendMode.Normal, false, filter));
    }

    // The next steps are on top of a changed copy of everything that is below them.
    public void BeginLayer(float opacity, PaintBlendMode blendMode, Backdrop backdrop)
    {
        if (_innerShapeCount + backdrop.Filter.Weight > _limits.MaximumSvgShapeCount)
        {
            BeginLayer(opacity, blendMode);
            return;
        }

        _innerShapeCount += backdrop.Filter.Weight;
        HasBackdrop = true;
        Open(new LayerStep(opacity, blendMode, backdrop: new Backdrop(backdrop.Filter, backdrop.Shape.FixPath())));
    }

    // If a layer since the last save step has a backdrop, the save step becomes a layer. The
    // backdrop then only contains what was drawn since that step.
    public void LimitBackdrops()
    {
        if (!HasBackdrop)
        {
            return;
        }

        var index = _openSteps.Peek().Index;
        if (_steps[index] is SaveStep && _steps.FindIndex(index, static step => step is LayerStep { Backdrop: not null }) >= 0)
        {
            _steps[index] = new LayerStep(1, PaintBlendMode.Normal);
        }
    }

    // If something since the last save step mixes its colors with those behind it, the save step
    // becomes a layer. The colors from before that step do not count then.
    public void IsolateBlending()
    {
        var openStep = _openSteps.Peek();
        if (openStep.HasBlending && _steps[openStep.Index] is SaveStep)
        {
            _steps[openStep.Index] = new LayerStep(1, PaintBlendMode.Normal);
            _openSteps.Pop();
            _openSteps.Push(new OpenStep(openStep.Index, openStep.DrawingCount, false));
        }
    }

    // Everything outside the next steps disappears from the current layer.
    public void BeginMask()
    {
        BeginLayer(1, PaintBlendMode.Mask);
    }

    // Ends the last layer, or goes back to the last save step. If nothing was drawn since then, its
    // steps are not necessary. An empty mask still matters, because it hides everything.
    public void Restore()
    {
        var openStep = _openSteps.Pop();
        var index = openStep.Index;
        var hasEffect = _steps[index] is LayerStep layer
            && (BlendModes.ChangesEmptyPlaces(layer.BlendMode) || layer is { Filter.HasOwnContent: true } or { Backdrop: not null });
        if (_drawingCount == openStep.DrawingCount && !hasEffect)
        {
            _steps.RemoveRange(index, _steps.Count - index);
            return;
        }

        if (_steps[index] is LayerStep { BlendMode: not (PaintBlendMode.Normal or PaintBlendMode.Mask) } || (openStep.HasBlending && _steps[index] is SaveStep))
        {
            MarkBlending();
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
        _steps.Add(new ClipStep(shape.FixPath(), false, true));
    }

    public void Clip(BoxClip clip)
    {
        Clip(clip.GetArea());
    }

    // The edges of a rectangle are usually on whole pixels. The gaps in an underline are not, but
    // their edges are not soft in Chrome.
    public void ClipOut(RoundedRect shape)
    {
        if (!shape.IsEmpty)
        {
            _steps.Add(new ClipStep(shape.FixPath(), true, shape.IsRounded));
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
        _openSteps.Push(new OpenStep(_steps.Count, _drawingCount, false));
        _steps.Add(step);
    }

    private void MarkBlending()
    {
        if (_openSteps.TryPop(out var outerStep))
        {
            _openSteps.Push(new OpenStep(outerStep.Index, outerStep.DrawingCount, true));
        }
    }

    // A save step or layer whose end is still missing
    private readonly struct OpenStep
    {
        public int Index { get; }

        // The number of drawing steps before it
        public int DrawingCount { get; }

        // Whether something in it mixes its colors with those behind it
        public bool HasBlending { get; }

        public OpenStep(int index, int drawingCount, bool hasBlending)
        {
            Index = index;
            DrawingCount = drawingCount;
            HasBlending = hasBlending;
        }
    }
}
