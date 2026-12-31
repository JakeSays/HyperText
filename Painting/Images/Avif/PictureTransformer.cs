using System.Collections.Immutable;
using System.Drawing;
using HyperText.Layout.Images;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Cuts, turns and mirrors a picture as its file demands.
internal static class PictureTransformer
{
    public static SKImage CreateImage(SKBitmap bitmap, ImmutableArray<ItemProperties> transformations)
    {
        SKImage? image = null;
        foreach (var transformation in transformations)
        {
            if (!transformation.HasTransformation)
            {
                continue;
            }

            using var previousImage = image;
            using var source = previousImage is null
                ? null
                : SKBitmap.FromImage(previousImage);
            image = Apply(source ?? bitmap, transformation);
        }

        return image ?? ImageDecoder.CreateImage(bitmap, PixelOrigin.TopLeft);
    }

    private static SKImage Apply(SKBitmap bitmap, ItemProperties transformation)
    {
        var wholeSize = new Size(bitmap.Width, bitmap.Height);
        var size = transformation.Aperture?.FindSize(wholeSize) ?? wholeSize;
        if (size == wholeSize)
        {
            return ImageDecoder.CreateImage(bitmap, transformation.Origin);
        }

        using var part = new SKBitmap(bitmap.Info.WithSize(size.Width, size.Height));
        using var canvas = new SKCanvas(part);
        canvas.Clear();
        canvas.DrawBitmap(bitmap, 0, 0);
        return ImageDecoder.CreateImage(part, transformation.Origin);
    }
}
