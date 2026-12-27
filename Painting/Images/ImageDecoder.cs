using System;
using SkiaSharp;

namespace Std.Html.Painting.Images;

// Turns the bytes of a file into an image. An animated image only has its first picture.
internal static class ImageDecoder
{
    // The result is null if the format is unknown, the file is damaged, or the image has too many pixels.
    public static BitmapFile? Decode(ReadOnlySpan<byte> file, long maximumPixelCount)
    {
        using var data = SKData.CreateCopy(file);
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return null;
        }

        // A small file can contain an enormous image, so the size counts before the pixels need memory.
        var info = codec.Info;
        if (info.Width <= 0 || info.Height <= 0 || (long)info.Width * info.Height > maximumPixelCount)
        {
            return null;
        }

        using var colorSpace = SKColorSpace.CreateSrgb();
        var targetInfo = new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace);
        using var bitmap = new SKBitmap(targetInfo);
        var result = codec.GetPixels(targetInfo, bitmap.GetPixels());

        // The visible part of an incomplete file is better than nothing.
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput or SKCodecResult.ErrorInInput))
        {
            return null;
        }

        using var upright = Turn(bitmap, codec.EncodedOrigin);
        var usedBitmap = upright ?? bitmap;
        usedBitmap.SetImmutable();
        return new BitmapFile(SKImage.FromBitmap(usedBitmap));
    }

    // A camera stores in the file how the user held it. Returns null if the picture already is upright.
    private static SKBitmap? Turn(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft)
        {
            return null;
        }

        var width = bitmap.Width;
        var height = bitmap.Height;
        var swapsSides = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var matrix = origin switch
        {
            SKEncodedOrigin.TopLeft => SKMatrix.Identity,
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        var turnedInfo = swapsSides
            ? bitmap.Info.WithSize(height, width)
            : bitmap.Info;
        var turned = new SKBitmap(turnedInfo);
        using var canvas = new SKCanvas(turned);
        canvas.Clear();
        canvas.SetMatrix(matrix);
        canvas.DrawBitmap(bitmap, 0, 0);
        return turned;
    }
}
