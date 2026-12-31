using System;
using HyperText.Layout.Images;
using HyperText.Layout.Images.Avif;
using HyperText.Painting.Images.Avif;
using HyperText.Style.Images;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Turns the bytes of a file into an image.
internal static class ImageDecoder
{
    public static ImageFormats Formats { get; } = new(static () => Dav1dLibrary.Current is not null);

    // The result is null if the format is unknown, the file is damaged, or the image has too many
    // pixels.
    public static BitmapFile? Decode(ReadOnlySpan<byte> file, long maximumPixelCount)
    {
        if (AvifFileReader.IsAvif(file))
        {
            return AvifFrameDecoder.Create(file, maximumPixelCount) is { } avifDecoder
                ? CreateFile(avifDecoder)
                : null;
        }

        using var data = SKData.CreateCopy(file);
        var codec = SKCodec.Create(data);

        // A small file can contain an enormous image, so the size counts before the pixels need
        // memory.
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
            var origin = codec.EncodedFormat is SKEncodedImageFormat.Png
                ? ExifDirection.FindInPng(file)
                : (PixelOrigin)codec.EncodedOrigin;

            // If the animation is damaged, the file still contains a picture for programs that do
            // not know animations.
            return PngAnimationReader.Read(file, origin) is { } decoder && CreateFile(decoder) is { } image
                ? image
                : DecodeSinglePicture(codec, data, origin);
        }
    }

    // Whether there is something to see. The visible part of an incomplete file is better than
    // nothing.
    public static bool HasPixels(SKCodecResult result)
    {
        return result is SKCodecResult.Success or SKCodecResult.IncompleteInput or SKCodecResult.ErrorInInput;
    }

    // The pixels of the bitmap must not change after this.
    public static SKImage CreateImage(SKBitmap bitmap, PixelOrigin origin)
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
            ? new FrameAnimation(decoder, firstFrame)
            : null;
        return new BitmapFile(firstFrame, animation, origin: decoder.Origin);
    }

    private static BitmapFile? DecodeSinglePicture(SKCodec codec, SKData file, PixelOrigin origin)
    {
        using var colorSpace = SKColorSpace.CreateSrgb();
        var targetInfo = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, colorSpace);
        using var bitmap = new SKBitmap(targetInfo);
        var result = codec.GetPixels(PngColors.FindFormat(file.AsSpan(), targetInfo), bitmap.GetPixels());
        if (!HasPixels(result))
        {
            return null;
        }

        var jpegFile = result is SKCodecResult.Success && IsPlainJpeg(codec)
            ? SKImage.FromEncodedData(file)
            : null;
        return new BitmapFile(CreateImage(bitmap, origin), null, jpegFile, origin, CursorFile.FindHotspot(file.AsSpan()));
    }

    // Whether other programs display the file like we do, even if they ignore the information about
    // its colors and its direction.
    private static bool IsPlainJpeg(SKCodec codec)
    {
        return codec.EncodedFormat is SKEncodedImageFormat.Jpeg
            && codec.EncodedOrigin is SKEncodedOrigin.TopLeft
            && codec.Info.ColorSpace is null or { IsSrgb: true };
    }

    // Returns null if the picture already is upright.
    private static SKBitmap? Turn(SKBitmap bitmap, PixelOrigin origin)
    {
        if (origin is PixelOrigin.TopLeft)
        {
            return null;
        }

        var width = bitmap.Width;
        var height = bitmap.Height;
        var matrix = PictureDirection.GetMatrix(origin, width, height);
        var turnedInfo = PictureDirection.SwapsSides(origin)
            ? bitmap.Info.WithSize(height, width)
            : bitmap.Info;
        var turned = new SKBitmap(turnedInfo);
        using var canvas = new SKCanvas(turned);
        canvas.Clear();
        canvas.SetMatrix(new SKMatrix(matrix.M11, matrix.M21, matrix.M31, matrix.M12, matrix.M22, matrix.M32, 0, 0, 1));
        canvas.DrawBitmap(bitmap, 0, 0);
        return turned;
    }
}
