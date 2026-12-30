using System.Collections.Immutable;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Cuts, turns and mirrors a picture as its file demands.
internal static class PictureTransformer
{
    // The places of the first row and column for each number of quarter turns against the clock
    private static readonly ImmutableArray<SKEncodedOrigin> Rotations =
    [
        SKEncodedOrigin.TopLeft,
        SKEncodedOrigin.LeftBottom,
        SKEncodedOrigin.BottomRight,
        SKEncodedOrigin.RightTop,
    ];

    // The same with top and bottom exchanged after the rotation
    private static readonly ImmutableArray<SKEncodedOrigin> VerticalMirrors =
    [
        SKEncodedOrigin.BottomLeft,
        SKEncodedOrigin.LeftTop,
        SKEncodedOrigin.TopRight,
        SKEncodedOrigin.RightBottom,
    ];

    // The same with left and right exchanged after the rotation
    private static readonly ImmutableArray<SKEncodedOrigin> HorizontalMirrors =
    [
        SKEncodedOrigin.TopRight,
        SKEncodedOrigin.RightBottom,
        SKEncodedOrigin.BottomLeft,
        SKEncodedOrigin.LeftTop,
    ];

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

        return image ?? ImageDecoder.CreateImage(bitmap, SKEncodedOrigin.TopLeft);
    }

    // The direction of the pixels in the file. A page can ignore it, but only if the file does not combine several steps.
    public static SKEncodedOrigin FindOrigin(ImmutableArray<ItemProperties> transformations)
    {
        ItemProperties? result = null;
        foreach (var transformation in transformations)
        {
            if (!transformation.HasTransformation)
            {
                continue;
            }

            if (result is not null)
            {
                return SKEncodedOrigin.TopLeft;
            }

            result = transformation;
        }

        return result is null
            ? SKEncodedOrigin.TopLeft
            : FindOrigin(result);
    }

    private static SKEncodedOrigin FindOrigin(ItemProperties transformation)
    {
        var origins = transformation.MirrorAxis switch
        {
            null => Rotations,
            0 => VerticalMirrors,
            _ => HorizontalMirrors,
        };
        return origins[transformation.Rotation];
    }

    private static SKImage Apply(SKBitmap bitmap, ItemProperties transformation)
    {
        var size = transformation.Aperture?.FindSize(bitmap.Info.Size) ?? bitmap.Info.Size;
        var origin = FindOrigin(transformation);
        if (size == bitmap.Info.Size)
        {
            return ImageDecoder.CreateImage(bitmap, origin);
        }

        using var part = new SKBitmap(bitmap.Info.WithSize(size));
        using var canvas = new SKCanvas(part);
        canvas.Clear();
        canvas.DrawBitmap(bitmap, 0, 0);
        return ImageDecoder.CreateImage(part, origin);
    }
}
