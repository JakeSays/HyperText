using System;
using HyperText.Layout.Images;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Reads the frames of files whose animations Skia supports, which are GIF and WebP.
internal sealed class CodecFrameDecoder : FrameDecoder
{
    private const int NoFrame = -1;

    private readonly SKCodec _codec;
    private readonly SKColorSpace _colorSpace = SKColorSpace.CreateSrgb();
    private readonly SKImageInfo _format;
    private readonly SKCodecFrameInfo[] _frames;

    // The last frame that the following ones can start with, and its number
    private SKBitmap? _base;
    private int _baseIndex = NoFrame;

    // The object is the owner of the codec from now on.
    public CodecFrameDecoder(SKCodec codec)
        : base(
            Array.ConvertAll(codec.FrameInfo, static frame => TimeSpan.FromMilliseconds(frame.Duration)),
            GetLoopCount(codec),
            (PixelOrigin)codec.EncodedOrigin)
    {
        _codec = codec;
        _format = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul, _colorSpace);
        _frames = codec.FrameInfo;
    }

    protected override SKImage? DecodeFrame(int index)
    {
        var requiredIndex = _frames[index].RequiredFrame;
        var usesBase = requiredIndex != NoFrame && _base is not null && _baseIndex >= requiredIndex && _baseIndex < index;
        var bitmap = new SKBitmap(_format);
        if (usesBase)
        {
            _base!.GetPixelSpan().CopyTo(bitmap.GetPixelSpan());
        }
        else
        {
            bitmap.Erase(SKColors.Empty);
        }

        // The codec reads all frames that this one needs, unless it starts with the base.
        var startIndex = usesBase
            ? _baseIndex
            : NoFrame;
        var result = _codec.GetPixels(_format, bitmap.GetPixels(), new SKCodecOptions(index, startIndex));
        if (!ImageDecoder.HasPixels(result))
        {
            bitmap.Dispose();
            return null;
        }

        var image = ImageDecoder.CreateImage(bitmap, Origin);
        if (_frames[index].DisposalMethod is SKCodecAnimationDisposalMethod.RestorePrevious)
        {
            // The next frame continues with the one before this.
            bitmap.Dispose();
            return image;
        }

        _base?.Dispose();
        _base = bitmap;
        _baseIndex = index;
        return image;
    }

    // The number of repetitions does not include the first time, and it is negative for an
    // animation that never ends.
    private static int? GetLoopCount(SKCodec codec)
    {
        return codec.RepetitionCount < 0
            ? null
            : codec.RepetitionCount + 1;
    }
}
