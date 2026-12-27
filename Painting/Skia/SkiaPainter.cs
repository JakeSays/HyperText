using System;
using System.Collections.Generic;
using System.Numerics;
using SkiaSharp;
using Std.Html.Painting.Display;
using Std.Html.Painting.Geometry;

namespace Std.Html.Painting.Skia;

// Draws a display list with Skia. The canvas already has the transformation to device pixels.
internal sealed class SkiaPainter : IDisposable
{
    private readonly SKCanvas _canvas;
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly SKColorSpace _colorSpace = SKColorSpace.CreateSrgb();
    private readonly TextContrast _textContrast;

    // For each open save step, whether it is a layer
    private readonly Stack<bool> _isLayer = new();
    private int _openLayerCount;

    private SkiaPainter(SKCanvas canvas)
    {
        _canvas = canvas;
        _textContrast = new TextContrast(_colorSpace);
    }

    // Draws the visible steps. After this, the state of the canvas is the same as before.
    public static void Draw(SKCanvas canvas, DisplayList list)
    {
        using var painter = new SkiaPainter(canvas);
        var saveCount = canvas.Save();
        foreach (var step in list.Steps)
        {
            painter.Draw(step);
        }

        canvas.RestoreToCount(saveCount);
    }

    public void Dispose()
    {
        _paint.Dispose();
        _textContrast.Dispose();
        _colorSpace.Dispose();
    }

    private void Draw(PaintStep step)
    {
        switch (step)
        {
            case DrawingStep drawing:
                if (!_canvas.QuickReject(drawing.Bounds.ToSkia()))
                {
                    DrawShape(drawing);
                }

                break;
            case SaveStep:
                _canvas.Save();
                _isLayer.Push(false);
                break;
            case RestoreStep:
                _canvas.Restore();
                if (_isLayer.Pop())
                {
                    _openLayerCount--;
                }

                break;
            case ClipStep clip:
                Clip(clip);
                break;
            case PolygonClipStep clip:
                using (var path = SkiaPaths.CreatePolygon(clip.Points))
                {
                    var operation = clip.IsInverted
                        ? SKClipOperation.Difference
                        : SKClipOperation.Intersect;
                    _canvas.ClipPath(path, operation, clip.HasSoftEdges);
                }

                break;
            case PathClipStep clip:
                using (var path = SkiaPaths.Unite(clip.Paths))
                {
                    if (path is not null)
                    {
                        _canvas.ClipPath(path, SKClipOperation.Intersect, true);
                    }
                }

                break;
            case LayerStep layer:
                BeginLayer(layer);
                break;
            case TransformStep transform:
                _canvas.Concat(transform.Matrix.ToSkia());
                break;
            default:
                throw new ArgumentException($"The step {step.GetType().Name} is not defined.", nameof(step));
        }
    }

    private void DrawShape(DrawingStep step)
    {
        _paint.IsAntialias = step.HasSoftEdges;
        switch (step)
        {
            case FillStep fill:
                PrepareFill(fill.Fill, fill.Origin);
                SetBlur(fill.Blur);
                DrawShape(fill.Shape);
                break;
            case RingStep ring:
                PrepareFill(ring.Color);
                SetBlur(ring.Blur);
                using (var outer = ring.Outer.ToSkia())
                using (var inner = ring.Inner.ToSkia())
                {
                    _canvas.DrawRoundRectDifference(outer, inner, _paint);
                }

                break;
            case PolygonStep polygon:
                PrepareFill(polygon.Color);
                using (var shape = SkiaPaths.CreatePolygon(polygon.Points))
                {
                    _canvas.DrawPath(shape, _paint);
                }

                break;
            case PathStep path:
                DrawPath(path);
                break;
            case LineStep line:
                PrepareStroke(line.Color, line.Width, line.Dashes);
                _canvas.DrawLine(line.Start.ToSkia(), line.End.ToSkia(), _paint);
                break;
            case OutlineStep outline:
                PrepareStroke(outline.Color, outline.Width, outline.Dashes);
                DrawOutline(outline.Shape);
                break;
            case WaveStep wave:
                DrawWave(wave);
                break;
            case GlyphStep glyphs:
                DrawGlyphs(glyphs);
                break;
            case ImageStep image:
                DrawImage(image);
                break;
            default:
                throw new ArgumentException($"The step {step.GetType().Name} is not defined.", nameof(step));
        }
    }

    private void DrawShape(RoundedRect shape)
    {
        if (!shape.IsRounded)
        {
            _canvas.DrawRect(shape.Rect.ToSkia(), _paint);
            return;
        }

        using var roundRect = shape.ToSkia();
        _canvas.DrawRoundRect(roundRect, _paint);
    }

    // With dashes, the start of the line matters. It is at the left end of the upper edge, as in Chromium.
    private void DrawOutline(RoundedRect shape)
    {
        const uint StartOfUpperEdge = 0;
        if (_paint.PathEffect is null)
        {
            DrawShape(shape);
            return;
        }

        using var roundRect = shape.ToSkia();
        using var path = new SKPath();
        path.AddRoundRect(roundRect, SKPathDirection.Clockwise, StartOfUpperEdge);
        _canvas.DrawPath(path, _paint);
    }

    private void DrawWave(WaveStep wave)
    {
        PrepareStroke(wave.Color, wave.Thickness, null);
        using var path = new SKPath();
        path.MoveTo(wave.Start, wave.Middle);
        for (var x = wave.Start; x < wave.Rect.Right + wave.WaveLength; x += wave.WaveLength)
        {
            var center = x + (wave.WaveLength / 2);
            path.CubicTo(
                center,
                wave.Middle + wave.ControlDistance,
                center,
                wave.Middle - wave.ControlDistance,
                x + wave.WaveLength,
                wave.Middle);
        }

        _canvas.Save();
        _canvas.ClipRect(wave.Rect.ToSkia(), SKClipOperation.Intersect, true);
        _canvas.DrawPath(path, _paint);
        _canvas.Restore();
    }

    private void DrawGlyphs(GlyphStep step)
    {
        if (step.Stroke is { } stroke)
        {
            PrepareStroke(step.Fill, step.Opacity, stroke);
        }
        else
        {
            PrepareFill(step.Fill, default, step.Opacity);
            if (TextContrast.IsNecessary && _openLayerCount == 0)
            {
                // The line without a width does not change the letters, but Skia then creates their pictures itself instead of
                // leaving it to FreeType. Its filter for the colored edges is the one of Chrome. Layers do not have such edges.
                _paint.Style = SKPaintStyle.StrokeAndFill;
                _paint.StrokeWidth = 0;
            }
        }

        if (step is { Fill: SolidFill { Color: var color }, Blur: 0 } && TextContrast.IsNecessary)
        {
            _paint.Shader = _textContrast.GetShader(color);
        }

        SetBlur(step.Blur);
        _canvas.DrawText(step.Glyphs.Blob, step.Origin.X, step.Origin.Y, _paint);
    }

    private void DrawImage(ImageStep step)
    {
        switch (step.Image)
        {
            case BitmapImage bitmap:
                PrepareFill(PaintColor.Black);
                using (var frame = bitmap.GetCurrentFrame())
                {
                    _canvas.DrawImage(
                        frame.Pixels,
                        step.Source.ToSkia(),
                        step.Destination.ToSkia(),
                        SkiaConversions.GetSampling(step.IsPixelated),
                        _paint);
                }

                break;
            case DrawnImage drawn:
                // The image touches whole pixels, even if it ends between them.
                var scale = step.Destination.Size / step.Source.Size;
                var offset = step.Destination.TopLeft - (step.Source.TopLeft * scale);
                _canvas.Save();
                _canvas.ClipRect(step.Destination.RoundUp().ToSkia());
                _canvas.Concat(SKMatrix.CreateScaleTranslation(scale.X, scale.Y, offset.X, offset.Y));
                foreach (var innerStep in drawn.Drawing.Steps)
                {
                    Draw(innerStep);
                }

                _canvas.Restore();
                break;
            default:
                throw new ArgumentException($"The image {step.Image.GetType().Name} is not defined.", nameof(step));
        }
    }

    private void Clip(ClipStep clip)
    {
        var operation = clip.IsInverted
            ? SKClipOperation.Difference
            : SKClipOperation.Intersect;
        if (!clip.Shape.IsRounded)
        {
            _canvas.ClipRect(clip.Shape.Rect.ToSkia(), operation, clip.HasSoftEdges);
            return;
        }

        using var roundRect = clip.Shape.ToSkia();
        _canvas.ClipRoundRect(roundRect, operation, clip.HasSoftEdges);
    }

    private void BeginLayer(LayerStep layer)
    {
        using var filter = layer.IsLuminance
            ? SKColorFilter.CreateLumaColor()
            : null;
        using var filters = new SkiaFilters();
        using var paint = new SKPaint
        {
            ImageFilter = filters.GetFilter(layer.Filter),
            ColorF = new SKColorF(0, 0, 0, layer.Opacity),
            BlendMode = layer.BlendMode.ToSkia(),
            ColorFilter = filter,
        };
        _canvas.SaveLayer(paint);
        _isLayer.Push(true);
        _openLayerCount++;
    }

    private void DrawPath(PathStep step)
    {
        if (step.Stroke is { } stroke)
        {
            PrepareStroke(step.Fill, step.Opacity, stroke);
        }
        else
        {
            PrepareFill(step.Fill, default, step.Opacity);
        }

        switch (step.Path.Shape)
        {
            case PathShape.Rectangle:
                _canvas.DrawRect(step.Path.FindBounds().ToSkia(), _paint);
                break;
            case PathShape.Ellipse:
                _canvas.DrawOval(step.Path.FindBounds().ToSkia(), _paint);
                break;
            case PathShape.Other:
                using (var path = SkiaPaths.Create(step.Path))
                {
                    _canvas.DrawPath(path, _paint);
                }

                break;
            default:
                throw new ArgumentException($"The shape {step.Path.Shape} is not defined.", nameof(step));
        }
    }

    private void PrepareFill(PaintColor color)
    {
        _paint.Style = SKPaintStyle.Fill;
        _paint.PathEffect = null;
        SetColor(color);
    }

    private void PrepareFill(PaintFill fill, Vector2 origin, float opacity = 1)
    {
        _paint.Style = SKPaintStyle.Fill;
        _paint.PathEffect = null;
        SetFill(fill, origin, opacity);
    }

    private void PrepareStroke(PaintColor color, float width, DashPattern? dashes)
    {
        _paint.Style = SKPaintStyle.Stroke;
        _paint.StrokeWidth = width;
        _paint.StrokeMiter = StrokeStyle.DefaultMiterLimit;
        _paint.StrokeJoin = SKStrokeJoin.Miter;
        _paint.StrokeCap = dashes is { IsRound: true }
            ? SKStrokeCap.Round
            : SKStrokeCap.Butt;
        using var effect = dashes is { } pattern
            ? SKPathEffect.CreateDash([pattern.Length, pattern.Gap], 0)
            : null;
        _paint.PathEffect = effect;
        SetColor(color);
    }

    private void PrepareStroke(PaintFill fill, float opacity, StrokeStyle stroke)
    {
        _paint.Style = SKPaintStyle.Stroke;
        _paint.StrokeWidth = stroke.Width;
        _paint.StrokeMiter = stroke.MiterLimit;
        _paint.StrokeJoin = stroke.Join.ToSkia();
        _paint.StrokeCap = stroke.Cap.ToSkia();
        using var effect = CreatePathEffect(stroke);
        _paint.PathEffect = effect;
        SetFill(fill, default, opacity);
    }

    private static SKPathEffect? CreatePathEffect(StrokeStyle stroke)
    {
        if (stroke.CornerRadius > 0)
        {
            return SKPathEffect.CreateCorner(stroke.CornerRadius);
        }

        return stroke.Dashes.IsEmpty
            ? null
            : SKPathEffect.CreateDash([.. stroke.Dashes], stroke.DashOffset);
    }

    private void SetFill(PaintFill fill, Vector2 origin, float opacity)
    {
        if (fill is SolidFill { Color: var color })
        {
            SetColor(color.WithAlpha(color.Alpha * opacity));
            return;
        }

        SetColor(PaintColor.Black.WithAlpha(opacity));
        using var shader = SkiaShaders.Create(fill, origin);
        _paint.Shader = shader;
    }

    private void SetColor(PaintColor color)
    {
        _paint.MaskFilter = null;
        _paint.Shader = null;
        _paint.SetColor(color.ToSkia(), _colorSpace);
    }

    private void SetBlur(float blur)
    {
        if (blur > 0)
        {
            using var filter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur);
            _paint.MaskFilter = filter;
        }
    }
}
