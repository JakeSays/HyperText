using System;
using System.Buffers.Binary;
using System.Collections.Immutable;
using SkiaSharp;

namespace Std.Html.Painting.Images;

// Reads the frames of an animated PNG file. Skia only supports PNG files with a single picture, so each frame becomes a small file of its
// own, and this class combines the results.
internal sealed class PngFrameDecoder : FrameDecoder
{
    private readonly byte[] _file;
    private readonly ImmutableArray<PngFrame> _frames;
    private readonly SKEncodedOrigin _origin;
    private readonly SKColorSpace _colorSpace = SKColorSpace.CreateSrgb();

    // The data of the header for the whole image
    private readonly Range _header;

    // The blocks that all frames need, for example with the colors
    private readonly ImmutableArray<Range> _sharedChunks;

    // The state of the image before the frame with the number below
    private readonly SKBitmap _canvas;
    private int _nextIndex;

    // The loop count is null if the animation never ends.
    public PngFrameDecoder(
        byte[] file,
        Range header,
        ImmutableArray<Range> sharedChunks,
        ImmutableArray<PngFrame> frames,
        SKSizeI size,
        int? loopCount,
        SKEncodedOrigin origin)
        : base([.. ImmutableArray.CreateRange(frames, static frame => frame.Duration)], loopCount)
    {
        _file = file;
        _header = header;
        _sharedChunks = sharedChunks;
        _frames = frames;
        _origin = origin;
        _canvas = CreateBitmap(size.Width, size.Height);
    }

    protected override SKImage? DecodeFrame(int index)
    {
        if (index < _nextIndex)
        {
            _canvas.Erase(SKColors.Empty);
            _nextIndex = 0;
        }

        SKImage? image = null;
        while (image is null)
        {
            var frame = _frames[_nextIndex];
            using var previous = frame.Disposal is SKCodecAnimationDisposalMethod.RestorePrevious
                ? _canvas.Copy()
                : null;
            if (!Draw(frame))
            {
                return null;
            }

            if (_nextIndex == index)
            {
                using var copy = _canvas.Copy();
                image = ImageDecoder.CreateImage(copy, _origin);
            }

            if (previous is not null)
            {
                previous.GetPixelSpan().CopyTo(_canvas.GetPixelSpan());
            }
            else if (frame.Disposal is SKCodecAnimationDisposalMethod.RestoreBackgroundColor)
            {
                _canvas.Erase(SKColors.Empty, frame.Area);
            }

            _nextIndex++;
        }

        return image;
    }

    private bool Draw(PngFrame frame)
    {
        using var data = SKData.CreateCopy(CreateFile(frame));
        using var codec = SKCodec.Create(data);
        if (codec is null)
        {
            return false;
        }

        using var pixels = CreateBitmap(frame.Area.Width, frame.Area.Height);
        if (!ImageDecoder.HasPixels(codec.GetPixels(pixels.Info, pixels.GetPixels())))
        {
            return false;
        }

        using var canvas = new SKCanvas(_canvas);
        using var paint = new SKPaint
        {
            BlendMode = frame.ReplacesPixels
                ? SKBlendMode.Src
                : SKBlendMode.SrcOver,
        };
        canvas.DrawBitmap(pixels, frame.Area.Left, frame.Area.Top, paint);
        return true;
    }

    // A file that only contains this frame
    private byte[] CreateFile(PngFrame frame)
    {
        var header = _file[_header];
        BinaryPrimitives.WriteInt32BigEndian(header, frame.Area.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(sizeof(int)), frame.Area.Height);
        var builder = new PngFileBuilder();
        builder.Add(PngChunkType.Header, header);
        foreach (var chunk in _sharedChunks)
        {
            builder.AddCopy(_file.AsSpan(chunk));
        }

        foreach (var data in frame.Data)
        {
            builder.Add(PngChunkType.ImageData, _file.AsSpan(data));
        }

        builder.Add(PngChunkType.End, []);
        return builder.Build();
    }

    private SKBitmap CreateBitmap(int width, int height)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul, _colorSpace));
        bitmap.Erase(SKColors.Empty);
        return bitmap;
    }
}
