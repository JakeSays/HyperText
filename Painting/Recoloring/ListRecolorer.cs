using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using HyperText.Layout.Geometry;
using HyperText.Painting.Display;

namespace HyperText.Painting.Recoloring;

// Creates the dark version of the steps in a list.
internal sealed class ListRecolorer
{
    // Fills up to this width are lines and not backgrounds, in CSS pixels.
    private const float MaximumLineWidth = 4;

    // Fills up to this size are symbols, for example the bullets of a list.
    private const float MaximumSymbolSize = 16;

    // A point directly at the edge of an area can be on either side of it after a translation.
    private const float Tolerance = 0.05f;

    private readonly PageRecolorer _page;
    private readonly DarkColors _colors;
    private readonly Stack<State> _states = new();
    private readonly ImmutableArray<PaintStep>.Builder _steps;
    private readonly float _scale;
    private State _state = new(Matrix4x4.Identity, null, false);

    // The area with all points that are directly on the paper
    private PaintRect? _dependentArea;

    public BackdropMap Backdrops { get; }

    // The backdrop is behind the whole list.
    public ListRecolorer(PageRecolorer page, Backdrop backdrop, int stepCount)
    {
        _page = page;
        _colors = page.Colors;
        _scale = page.Scale;
        Backdrops = new BackdropMap(backdrop);
        _steps = ImmutableArray.CreateBuilder<PaintStep>(stepCount);
    }

    public DisplayList CreateList(DisplayList original)
    {
        return new DisplayList(_steps.DrainToImmutable(), original.ShapeCount, original.Depth);
    }

    public void Convert(PaintStep step)
    {
        switch (step)
        {
            case StoredStep stored:
                ConvertStored(stored);
                return;
            case SaveStep:
                _states.Push(_state);
                break;
            case LayerStep layer:
                // The colors of a mask are not visible, and a blend mode calculates with the
                // original ones.
                _states.Push(_state);
                _state = new State(_state.Matrix, _state.Clip, _state.KeepsColors || layer.IsLuminance || layer.BlendMode is not PaintBlendMode.Normal);
                break;
            case RestoreStep:
                _state = _states.Pop();
                break;
            case TransformStep transform:
                _state = new State(transform.Matrix * _state.Matrix, _state.Clip, _state.KeepsColors);
                break;
            case ClipStep { IsInverted: false } clip:
                _state = new State(_state.Matrix, FindVisibleRect(clip.Shape.Rect), _state.KeepsColors);
                break;
            case DrawingStep drawing when !_state.KeepsColors:
                _steps.Add(ConvertDrawing(drawing));
                return;
            default:
                break;
        }

        _steps.Add(step);
    }

    // The dark version of the list is the same as on the last page if the same color is behind it.
    private void ConvertStored(StoredStep step)
    {
        var isPlain = !_state.KeepsColors && _state.Matrix.IsIdentity && (_state.Clip is not { } clip || clip.Contains(step.Bounds));
        if (!isPlain)
        {
            ConvertSteps(step);
            return;
        }

        var recolored = step.List.Recolored;
        if (recolored is null || recolored.Recolorer != _page)
        {
            recolored = CreateRecolored(step.List, FindBackdrop(step.Bounds.Center));
        }

        if (recolored.DependentArea is { } area)
        {
            // Different colors can be behind the parts of a list.
            var backdrop = Backdrops.FindCommon(area.Move(step.Translation.X, step.Translation.Y));
            if (backdrop is null)
            {
                step.List.Recolored = recolored;
                ConvertSteps(step);
                return;
            }

            if (backdrop != recolored.Backdrop)
            {
                recolored = CreateRecolored(step.List, backdrop);
            }
        }

        step.List.Recolored = recolored;
        _steps.Add(recolored.FindStep(step));
        foreach (var filledArea in recolored.Areas)
        {
            Backdrops.Add(filledArea.Rect.Move(step.Translation.X, step.Translation.Y), filledArea.Backdrop);
        }
    }

    private RecoloredList CreateRecolored(DisplayList list, Backdrop backdrop)
    {
        var recolorer = new ListRecolorer(_page, backdrop, list.Steps.Length);
        foreach (var step in list.Steps)
        {
            recolorer.Convert(step);
        }

        return new RecoloredList(_page, backdrop, recolorer._dependentArea, recolorer.CreateList(list), recolorer.Backdrops.Areas);
    }

    private void ConvertSteps(StoredStep step)
    {
        if (step.Translation == default)
        {
            foreach (var inner in step.List.Steps)
            {
                Convert(inner);
            }

            return;
        }

        Convert(SaveStep.Instance);
        Convert(new TransformStep(Matrix4x4.CreateTranslation(new Vector3(step.Translation, 0))));
        foreach (var inner in step.List.Steps)
        {
            Convert(inner);
        }

        Convert(RestoreStep.Instance);
    }

    private DrawingStep ConvertDrawing(DrawingStep step)
    {
        switch (step)
        {
            case GlyphStep { Fill: SolidFill { Color: var color } } glyphs:
                var textColor = glyphs.Blur > 0
                    ? FindBackdrop(step).FindShadowColor(color)
                    : FindBackdrop(step).FindTextColor(color);
                return textColor == color
                    ? step
                    : new GlyphStep(glyphs.Glyphs, glyphs.Origin, new SolidFill(textColor), glyphs.Opacity, glyphs.Stroke, glyphs.Blur, glyphs.IsShadow);
            case FillStep fill:
                return ConvertFill(fill);
            case ImageStep image:
                PrepareImage(image.Image, image.Destination);
                return step;
            case RingStep { Blur: > 0 } shadow:
                return new RingStep(shadow.Outer, shadow.Inner, FindBackdrop(step).FindShadowColor(shadow.Color), shadow.Blur);
            case RingStep ring:
                return new RingStep(ring.Outer, ring.Inner, FindBackdrop(FindEdge(ring.Outer.Rect, ring.Inner.Rect)).FindShapeColor(ring.Color));
            case OutlineStep outline:
                var edge = new Vector2(outline.Shape.Rect.Left, outline.Shape.Rect.Center.Y);
                var outlineColor = FindBackdrop(edge).FindShapeColor(outline.Color);
                return new OutlineStep(outline.Shape, outline.Width, outline.Dashes, outlineColor, outline.HasSoftEdges);
            case PolygonStep polygon:
                return new PolygonStep(polygon.Points, FindBackdrop(step).FindShapeColor(polygon.Color));
            case LineStep line:
                return new LineStep(line.Start, line.End, line.Width, line.Dashes, FindBackdrop(step).FindShapeColor(line.Color));
            case WaveStep wave:
                return new WaveStep(
                    wave.Rect,
                    wave.Start,
                    wave.Middle,
                    wave.WaveLength,
                    wave.ControlDistance,
                    wave.Thickness,
                    FindBackdrop(step).FindShapeColor(wave.Color));
            case PathStep { Fill: SolidFill { Color: var pathColor } } path:
                var newFill = new SolidFill(FindBackdrop(step).FindShapeColor(pathColor));
                return new PathStep(path.Path, newFill, path.Opacity, path.Stroke, path.HasSoftEdges);
            default:
                // Letters and shapes that consist of an image or a gradient
                return step;
        }
    }

    private FillStep ConvertFill(FillStep step)
    {
        if (step is { Blur: > 0, Fill: SolidFill { Color: var shadow } })
        {
            return new FillStep(step.Shape, new SolidFill(FindBackdrop(step).FindShadowColor(shadow)), step.Origin, step.Blur, step.HasSoftEdges);
        }

        var rect = step.Shape.Rect;
        var isLine = float.Min(rect.Width, rect.Height) <= MaximumLineWidth * _scale;
        var isSymbol = float.Max(rect.Width, rect.Height) <= MaximumSymbolSize * _scale;
        if (step.Fill is SolidFill { Color: var lineColor } && (isLine || isSymbol))
        {
            return new FillStep(step.Shape, new SolidFill(FindBackdrop(step).FindShapeColor(lineColor)), step.Origin, 0, step.HasSoftEdges);
        }

        return ConvertFill(step.Fill, rect) is { } fill
            ? new FillStep(step.Shape, fill, step.Origin, 0, step.HasSoftEdges)
            : step;
    }

    // Converts a background, and remembers it for the content in front of it. The result is null if
    // the fill stays the same.
    private PaintFill? ConvertFill(PaintFill fill, PaintRect rect)
    {
        switch (fill)
        {
            case SolidFill { Color: var color }:
                var newColor = ConvertBackground(color, FindBackdrop(rect.Center));
                AddBackground(rect, color, newColor);
                return new SolidFill(newColor);
            case GradientFill gradient:
                return ConvertGradient(gradient, rect);
            case TransformedFill transformed:
                return ConvertFill(transformed.Fill, rect) is { } inner
                    ? new TransformedFill(inner, transformed.Matrix)
                    : null;
            case PatternFill { Gradient: { } gradient } pattern:
                return new PatternFill(null, ConvertGradient(gradient, rect), pattern.Tile, pattern.Distance, pattern.IsPixelated, pattern.Source);
            case PatternFill { Image: { } image } when ImageOverview.Create(image).IsBackground:
                AddBackdrop(rect, new Backdrop(_colors));
                return null;
            default:
                return null;
        }
    }

    private GradientFill ConvertGradient(GradientFill gradient, PaintRect rect)
    {
        var backdrop = FindBackdrop(rect.Center);
        var stops = ImmutableArray.CreateBuilder<GradientStop>(gradient.Stops.Length);
        var sum = Vector4.Zero;
        var newSum = Vector4.Zero;
        foreach (var stop in gradient.Stops)
        {
            var color = ConvertBackground(stop.Color, backdrop);
            stops.Add(new GradientStop(stop.Position, color));
            sum += new Vector4(stop.Color.Channels, stop.Color.Alpha);
            newSum += new Vector4(color.Channels, color.Alpha);
        }

        if (stops.Count > 0)
        {
            AddBackground(rect, CreateAverage(sum, stops.Count), CreateAverage(newSum, stops.Count));
        }

        return gradient.WithStops(stops.DrainToImmutable());
    }

    private static PaintColor CreateAverage(Vector4 sum, int count)
    {
        var average = sum / count;
        return new PaintColor(new Vector3(average.X, average.Y, average.Z), average.W);
    }

    // A transparent color only changes what is behind it a bit, so it has to become lighter where a
    // dark one made the page darker.
    private PaintColor ConvertBackground(PaintColor color, Backdrop backdrop)
    {
        const float OpaqueAlpha = 0.9f;
        return color.Alpha >= OpaqueAlpha
            ? _colors.DarkenBackground(color)
            : backdrop.FindShapeColor(color);
    }

    private void AddBackground(PaintRect rect, PaintColor original, PaintColor current)
    {
        var backdrop = original.IsOpaque && current == _colors.DarkenBackground(original)
            ? _page.FindBackdrop(original)
            : FindBackdrop(rect.Center).Cover(original, current);
        AddBackdrop(rect, backdrop);
    }

    private void AddBackdrop(PaintRect rect, Backdrop backdrop)
    {
        Backdrops.Add(FindVisibleRect(rect), backdrop);
    }

    // A dark logo on a transparent background gets the light color that it was made for.
    private void PrepareImage(PaintImage image, PaintRect rect)
    {
        const float CornerRadius = 4;
        var overview = ImageOverview.Create(image);
        var backdrop = FindBackdrop(rect.Center);
        if (overview.NeedsLightBackground && !backdrop.IsUnchanged)
        {
            var shape = new RoundedRect(rect, new CornerRadii(CornerRadius * _scale)).ConstrainRadii();
            _steps.Add(new FillStep(shape, new SolidFill(backdrop.Original), default));
            AddBackdrop(rect, new Backdrop(_colors));
        }
        else if (overview.IsBackground)
        {
            AddBackdrop(rect, new Backdrop(_colors));
        }
    }

    // The color or image behind the middle of a step
    private Backdrop FindBackdrop(DrawingStep step)
    {
        return FindBackdrop(step.Bounds.Center);
    }

    private Backdrop FindBackdrop(Vector2 point)
    {
        var place = new PaintRect(point.X, point.Y, point.X, point.Y).Transform(_state.Matrix);
        var backdrop = Backdrops.Find(place.TopLeft);
        if (backdrop == Backdrops.Paper)
        {
            var area = place.Expand(Tolerance);
            _dependentArea = _dependentArea?.Unite(area) ?? area;
        }

        return backdrop;
    }

    // The middle of one of the sides of a border. Some sides can be missing.
    private static Vector2 FindEdge(PaintRect outer, PaintRect inner)
    {
        var center = outer.Center;
        if (inner.Left > outer.Left)
        {
            return new Vector2((outer.Left + inner.Left) / 2, center.Y);
        }

        if (inner.Right < outer.Right)
        {
            return new Vector2((outer.Right + inner.Right) / 2, center.Y);
        }

        return inner.Top > outer.Top
            ? new Vector2(center.X, (outer.Top + inner.Top) / 2)
            : new Vector2(center.X, (outer.Bottom + inner.Bottom) / 2);
    }

    // The part of an area on the page that is not cut off
    private PaintRect FindVisibleRect(PaintRect rect)
    {
        var place = rect.Transform(_state.Matrix);
        return _state.Clip is { } clip
            ? place.Intersect(clip)
            : place;
    }

    // What the save and restore steps remember
    private readonly struct State
    {
        // From the current coordinates to those of the page
        public Matrix4x4 Matrix { get; }

        // The visible area on the page, or null for all of it
        public PaintRect? Clip { get; }

        // Whether the steps stay as they are.
        public bool KeepsColors { get; }

        public State(Matrix4x4 matrix, PaintRect? clip, bool keepsColors)
        {
            Matrix = matrix;
            Clip = clip;
            KeepsColors = keepsColors;
        }
    }
}
