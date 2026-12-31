using System;
using System.Drawing;
using System.Numerics;
using HyperText.Css.Values;
using HyperText.Layout.Boxes;
using HyperText.Layout.Geometry;
using HyperText.Layout.Images;
using HyperText.Layout.Pages;
using HyperText.Layout.Paths;

namespace HyperText.Layout.Floats;

// Calculates the shapes for the property "shape-outside" if the application draws the page itself.
// The pixels of an image come from the application.
internal sealed class CalculatedShapeCreator : FloatShapeCreator
{
    private readonly PageSettings _settings;

    public CalculatedShapeCreator(PageSettings settings)
        : base(settings.Limits.MaximumImagePixelCount)
    {
        _settings = settings;
    }

    protected override ReplacedContent? FindImage(CssValue value, FloatShapeSource source)
    {
        return FindStyledImage(value, source)?.NaturalSize;
    }

    protected override byte[]? DrawImage(CssValue value, FloatShapeSource source, Vector2 size, Matrix3x2 matrix, PaintRect area)
    {
        var pixelSize = new Size((int)size.X, (int)size.Y);
        if (pixelSize is not { Width: > 0, Height: > 0 }
            || (long)pixelSize.Width * pixelSize.Height > _settings.Limits.MaximumImagePixelCount
            || !Matrix3x2.Invert(matrix, out var inverse)
            || FindStyledImage(value, source)?.FindOpacity(pixelSize, _settings.Host) is not { } findOpacity)
        {
            return null;
        }

        const float HalfPixel = 0.5f;
        var width = (int)area.Width;
        var height = (int)area.Height;
        var pixels = new byte[(long)width * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                // The image only moves by whole pixels and only has right angles, so each pixel of
                // the area is one of the image.
                var point = Vector2.Transform(new Vector2(area.Left + x + HalfPixel, area.Top + y + HalfPixel), inverse);
                var imageX = (int)MathF.Floor(point.X);
                var imageY = (int)MathF.Floor(point.Y);
                if (imageX >= 0 && imageY >= 0 && imageX < pixelSize.Width && imageY < pixelSize.Height)
                {
                    pixels[((long)y * width) + x] = (byte)MathF.Round(float.Clamp(findOpacity(imageX, imageY), 0, 1) * byte.MaxValue);
                }
            }
        }

        return pixels;
    }

    protected override byte[] DrawPath(PaintPath path, PaintRect area)
    {
        return PathRasterizer.FindCoverage(path, area);
    }

    private static StyledImage? FindStyledImage(CssValue value, FloatShapeSource source)
    {
        return StyledImage.Find(value, source.Style, (SizedImageStore)source.Box.Tree.Images);
    }
}
