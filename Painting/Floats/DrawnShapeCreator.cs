using System;
using System.Numerics;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Floats;
using HyperText.Layout.Geometry;
using HyperText.Layout.Styles;
using HyperText.Painting.Backgrounds;
using HyperText.Painting.Display;
using HyperText.Painting.Skia;
using SkiaSharp;

namespace HyperText.Painting.Floats;

// Draws the paths and images of the property "shape-outside", so that text can flow around their
// visible pixels.
internal sealed class DrawnShapeCreator : FloatShapeCreator
{
    private readonly RenderingLimits _limits;

    public DrawnShapeCreator(RenderingLimits limits)
        : base(limits.MaximumImagePixelCount)
    {
        _limits = limits;
    }

    protected override ReplacedContent? FindImage(CssValue value, FloatShapeSource source)
    {
        return StyleImage.Find(value, source.Style, source.Box.Tree.Images)?.NaturalSize;
    }

    protected override byte[] DrawImage(CssValue value, FloatShapeSource source, Vector2 size, Matrix3x2 matrix, PaintRect area)
    {
        var style = source.Style;
        var list = new DisplayListBuilder(_limits);
        list.Transform(matrix);
        var destination = PaintRect.FromSize(0, 0, size.X, size.Y);
        var image = StyleImage.Find(value, style, source.Box.Tree.Images);
        if (image is { File: null })
        {
            list.Fill(destination, image.CreateFill(style, size), Vector2.Zero);
        }
        else if (image?.File?.GetImage(size, style.EffectiveZoom, style.IsDark) is { } picture)
        {
            var isPixelated = style.HasSharpPixels;
            list.Add(new ImageStep(picture, PaintRect.FromSize(0, 0, picture.Width, picture.Height), destination, isPixelated));
        }

        return Draw(list.Build(), area);
    }

    protected override byte[] DrawPath(PaintPath path, PaintRect area)
    {
        var list = new DisplayListBuilder(_limits);
        list.DrawPath(path, PaintColor.Black);
        return Draw(list.Build(), area);
    }

    private static unsafe byte[] Draw(DisplayList list, PaintRect area)
    {
        var info = new SKImageInfo((int)area.Width, (int)area.Height, SKColorType.Alpha8, SKAlphaType.Premul);
        var pixels = new byte[info.BytesSize];
        fixed (byte* start = pixels)
        {
            using var surface = SKSurface.Create(info, (IntPtr)start, info.RowBytes);
            surface.Canvas.Translate(-area.Left, -area.Top);
            SkiaPainter.Draw(surface.Canvas, list);
        }

        return pixels;
    }
}
