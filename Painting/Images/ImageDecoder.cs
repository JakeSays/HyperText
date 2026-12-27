using System;
using SkiaSharp;

namespace Std.Html.Painting.Images;

// Turns the bytes of a file into an image.
internal static class ImageDecoder
{
    // The result is null if the format is unknown, the file is damaged, or the image has too many pixels.
    public static BitmapFile? Decode(ReadOnlySpan<byte> file, long maximumPixelCount)
    {
        using var data = SKData.CreateCopy(file);
        var codec = SKCodec.Create(data);

        // A small file can contain an enormous image, so the size counts before the pixels need memory.
        if (codec is null || codec.Info.Width <= 0 || codec.Info.Height <= 0 || (long)codec.Info.Width * codec.Info.Height > maximumPixelCount)
        {
            codec?.Dispose();
            return null;
        }

        if (codec.FrameCount > 1)
        {
            // The codec stays open for the other frames.
            return CreateFile(new CodecFrameDecoder(codec));
        }

        using (codec)
        {
            // If the animation is damaged, the file still contains a picture for programs that do not know animations.
            return PngAnimationReader.Read(file, codec.EncodedOrigin) is { } decoder && CreateFile(decoder) is { } image
                ? image
                : DecodeSinglePicture(codec);
        }
    }

    // Whether there is something to see. The visible part of an incomplete file is better than nothing.
    public static bool HasPixels(SKCodecResult result)
    {
        return result is SKCodecResult.Success or SKCodecResult.IncompleteInput or SKCodecResult.ErrorInInput;
    }

    // The pixels of the bitmap must not change after this.
    public static SKImage CreateImage(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        using var upright = Turn(bitmap, origin);
        var usedBitmap = upright ?? bitmap;
        usedBitmap.SetImmutable();
        return SKImage.FromBitmap(usedBitmap);
    }

    private static BitmapFile? CreateFile(FrameDecoder decoder)
    {
        if (decoder.Decode(0) is not { } firstFrame)
        {
            return null;
        }

        var animation = decoder.Durations.Length > 1
            ? new ImageAnimation(decoder, firstFrame)
            : null;
        return new BitmapFile(firstFrame, animation);
    }

    private static BitmapFile? DecodeSinglePicture(SKCodec codec)
    {
        using var colorSpace = SKColorSpace.CreateSrgb();
        var targetInfo = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace);
        using var bitmap = new SKBitmap(targetInfo);
        return HasPixels(codec.GetPixels(targetInfo, bitmap.GetPixels()))
            ? new BitmapFile(CreateImage(bitmap, codec.EncodedOrigin))
            : null;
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
