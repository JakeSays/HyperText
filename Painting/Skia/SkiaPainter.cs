using System;
using System.Collections.Generic;
using System.Numerics;
using HyperText.Fonts;
using HyperText.Fonts.Glyphs;
using HyperText.Layout.Geometry;
using HyperText.Layout.Paths;
using HyperText.Layout.Text;
using HyperText.Painting.Display;
using SkiaSharp;

namespace HyperText.Painting.Skia;

// Draws a display list with Skia. The canvas already has the transformation to device pixels.
internal sealed class SkiaPainter : IDisposable
{
    private readonly SKCanvas _canvas;
    private readonly SKPaint _paint = new() { IsAntialias = true };
    private readonly SKColorSpace _colorSpace = SKColorSpace.CreateSrgb();
    private readonly TextContrast _textContrast;

    // The fonts of the PDF file, or null for pixels
    private readonly PdfFonts? _pdfFonts;

    private readonly bool _isScreen;

    // Whether the canvas has the pixels of a screen. Skia can still enlarge everything else.
    private readonly bool _hasPixels;

    // Whether the soft edges of letters need a correction, as on a screen. A PDF file has their
    // outlines instead of their pixels.
    private readonly bool _adjustsText;

    // For each open save step, whether it is a layer
    private readonly Stack<bool> _isLayer = new();
    private int _openLayerCount;

    private SkiaPainter(SKCanvas canvas, PdfFonts? pdfFonts, bool isScreen, bool hasPixels)
    {
        _canvas = canvas;
        _pdfFonts = pdfFonts;
        _isScreen = isScreen;
        _hasPixels = hasPixels;
        _adjustsText = isScreen && TextContrast.IsNecessary;
        _textContrast = new TextContrast(_colorSpace);
    }

    // Draws the visible steps for the screen. After this, the state of the canvas is the same as
    // before.
    public static void Draw(SKCanvas canvas, DisplayList list)
    {
        using var painter = new SkiaPainter(canvas, null, true, true);
        painter.Draw(list);
    }

    // The same for a part of the screen that Skia first records and then enlarges or repeats
    public static void DrawForPicture(SKCanvas canvas, DisplayList list)
    {
        using var painter = new SkiaPainter(canvas, null, true, false);
        painter.Draw(list);
    }

    // The same for paper. The fonts are those of a PDF file, or null if the canvas has the pixels
    // for a printer.
    public static void DrawForPaper(SKCanvas canvas, DisplayList list, PdfFonts? pdfFonts = null)
    {
        using var painter = new SkiaPainter(canvas, pdfFonts, false, false);
        painter.Draw(list);
    }

    public void Dispose()
    {
        _paint.Dispose();
        _textContrast.Dispose();
        _colorSpace.Dispose();
    }

    private void Draw(DisplayList list)
    {
        var saveCount = _canvas.Save();
        DrawSteps(list);
        _canvas.RestoreToCount(saveCount);
    }

    private void DrawSteps(DisplayList list)
    {
        var steps = list.Entries;
        var i = 0;
        while (i < steps.Length)
        {
            var step = steps[i];
            if (TiltedPicture.NeedsPicture(step) && TiltedPicture.HasPerspective(_canvas))
            {
                var count = TiltedPicture.CountSteps(steps, i);
                TiltedPicture.Draw(_canvas, new DisplayList(steps.Slice(i, count), list.ShapeCount, list.Depth), _isScreen);
                i += count;
                continue;
            }

            Draw(step);
            i++;
        }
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
            case StoredStep stored:
                if (!_canvas.QuickReject(stored.Bounds.ToSkia()))
                {
                    _canvas.Save();
                    _canvas.Translate(stored.Translation.X, stored.Translation.Y);
                    DrawSteps(stored.List);
                    _canvas.Restore();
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
            case LinkStep link:
                AddLink(link);
                break;
            default:
                throw new ArgumentException($"The step {step.GetType().Name} is not defined.", nameof(step));
        }
    }

    private void AddLink(LinkStep link)
    {
        if (_pdfFonts is null)
        {
            return;
        }

        var area = link.Area.ToSkia();
        using var uri = link.IsInner
            ? _canvas.DrawLinkDestinationAnnotation(area, link.Uri)
            : _canvas.DrawUrlAnnotation(area, link.Uri);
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
        if (shape.Path is not null)
        {
            using var path = SkiaPaths.Create(shape.Path);
            _canvas.DrawPath(path, _paint);
            return;
        }

        if (!shape.IsRounded)
        {
            _canvas.DrawRect(shape.Rect.ToSkia(), _paint);
            return;
        }

        using var roundRect = shape.ToSkia();
        _canvas.DrawRoundRect(roundRect, _paint);
    }

    // With dashes, the start of the line matters. It is at the left end of the upper edge, as in
    // Chromium.
    private void DrawOutline(RoundedRect shape)
    {
        const uint StartOfUpperEdge = 0;
        if (_paint.PathEffect is null || shape.Path is not null)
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
            if (_adjustsText && OperatingSystem.IsLinux() && _openLayerCount == 0 && !IsLarge(step.Glyphs.Font))
            {
                // The line with a width of zero does not change the letters, but Skia then creates
                // their pictures itself instead of leaving it to FreeType. Chrome has the same
                // filter for the colored edges. Layers and large letters do not have such edges.
                _paint.Style = SKPaintStyle.StrokeAndFill;
                _paint.StrokeWidth = 0;
            }
        }

        _canvas.Save();
        if (step.Glyphs.Pose is not GlyphPose.Turned)
        {
            _canvas.Concat(UprightGlyphs.FindTransform(step.Glyphs.Pose, step.Origin).ToSkia());
        }

        if (step.Glyphs.ColorGlyphs is { } colorGlyphs)
        {
            DrawColorGlyphs(colorGlyphs, step);
        }

        var blob = _pdfFonts is null
            ? step.Glyphs.Blob
            : _pdfFonts.FindBlob(step.Glyphs);
        if (blob is not null)
        {
            DrawBlob(blob, step);
        }

        _canvas.Restore();
    }

    private void DrawBlob(SKTextBlob blob, GlyphStep step)
    {
        using var shadowFilter = step is { IsShadow: true, Glyphs.Font.Face.HasColors: true }
            ? CreateShadowFilter()
            : null;
        if (shadowFilter is not null)
        {
            // The filter already contains the opacity of the shadow.
            _paint.Color = SKColors.Black;
            _paint.ColorFilter = shadowFilter;
        }
        else if (step is { Fill: SolidFill { Color: var color }, Blur: 0 } && _adjustsText && _textContrast.GetShader(color) is { } shader)
        {
            _paint.Shader = shader;
        }

        SetBlur(step.Blur);
        _canvas.DrawText(blob, step.Origin.X, step.Origin.Y, _paint);
        _paint.ColorFilter = null;
    }

    // Draws the glyphs whose colors Skia cannot read. The paint has the color of the text.
    private void DrawColorGlyphs(ColorGlyphRun glyphs, GlyphStep step)
    {
        if (!step.IsShadow)
        {
            using var transparentLayer = _paint.Color.Alpha < byte.MaxValue
                ? new SKPaint { Color = SKColors.Black.WithAlpha(_paint.Color.Alpha) }
                : null;
            DrawColorGlyphs(glyphs, step, _paint.Color, transparentLayer);
            return;
        }

        using var filter = CreateShadowFilter();
        using var blur = step.Blur > 0
            ? SKImageFilter.CreateBlur(step.Blur, step.Blur)
            : null;
        using var layer = new SKPaint { ColorFilter = filter, ImageFilter = blur };
        DrawColorGlyphs(glyphs, step, SKColors.Black, layer);
    }

    private void DrawColorGlyphs(ColorGlyphRun glyphs, GlyphStep step, SKColor textColor, SKPaint? layer)
    {
        if (_hasPixels)
        {
            glyphs.DrawPixels(_canvas, step.Origin, textColor, layer);
        }
        else
        {
            glyphs.DrawShapes(_canvas, step.Origin, textColor, layer);
        }
    }

    // Colorful glyphs keep their shape, but everything has the current color.
    private SKColorFilter CreateShadowFilter()
    {
        return SKColorFilter.CreateBlendMode(_paint.Color, SKBlendMode.SrcIn);
    }

    // Whether the letters are so large on the screen that Skia only draws gray edges
    private bool IsLarge(SizedFont font)
    {
        const float MaximumSize = 48;
        var matrix = _canvas.TotalMatrix;
        var scale = (matrix.ScaleX * matrix.ScaleY) - (matrix.SkewX * matrix.SkewY);
        return MathF.Abs(scale) * font.Size * font.Size > MaximumSize * MaximumSize;
    }

    private void DrawImage(ImageStep step)
    {
        switch (step.Image)
        {
            case BitmapImage bitmap:
                PrepareFill(PaintColor.Black);
                using (var frame = bitmap.GetCurrentFrame())
                {
                    if (step.IsSeparate)
                    {
                        _canvas.DrawPart(frame.Pixels, step.Source, step.Destination, step.IsPixelated, _paint);
                        break;
                    }

                    var pixels = _pdfFonts is null
                        ? frame.Pixels
                        : bitmap.JpegFile ?? frame.Pixels;
                    _canvas.DrawImage(
                        pixels,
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
                DrawSteps(drawn.GetCurrentDrawing());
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
        if (clip.Shape.Path is not null)
        {
            using var path = SkiaPaths.Create(clip.Shape.Path);
            _canvas.ClipPath(path, operation, clip.HasSoftEdges);
            return;
        }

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
        _isLayer.Push(true);
        _openLayerCount++;
        if (layer.Backdrop is not { } backdrop)
        {
            _canvas.SaveLayer(paint);
            return;
        }

        _canvas.SaveLayer(new SKCanvasSaveLayerRec
        {
            Paint = paint,
            Backdrop = filters.GetFilter(backdrop.Filter),
        });

        // The filter alone cannot leave out the corners of the box.
        _canvas.Save();
        Clip(new ClipStep(backdrop.Shape, true, true));
        _canvas.Clear(SKColors.Transparent);
        _canvas.Restore();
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
