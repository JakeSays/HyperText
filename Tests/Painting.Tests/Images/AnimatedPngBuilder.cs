using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using HyperText.Layout.Images;
using HyperText.Painting.Images;
using SkiaSharp;

namespace HyperText.Painting.Tests.Images;

// Creates animated PNG files whose frames are rectangles with a single color.
internal sealed class AnimatedPngBuilder
{
    public const byte KeepFrame = 0;
    public const byte ClearFrame = 1;
    public const byte RestorePreviousFrame = 2;

    private readonly PngFileBuilder _file = new();
    private readonly SKSizeI _size;
    private uint _nextNumber;
    private bool _hasImage;

    public AnimatedPngBuilder(int width, int height, uint frameCount, uint loopCount)
    {
        _size = new SKSizeI(width, height);
        _file.Add(PngChunkType.Header, [.. GetBytes((uint)width), .. GetBytes((uint)height), 8, 6, 0, 0, 0]);
        _file.Add(PngChunkType.AnimationControl, [.. GetBytes(frameCount), .. GetBytes(loopCount)]);
    }

    // The picture for programs that do not know animations, if it is not the first frame
    public AnimatedPngBuilder AddHiddenImage(SKColor color)
    {
        _hasImage = true;
        _file.Add(PngChunkType.ImageData, Compress(color, _size));
        return this;
    }

    // A frame that covers all of the image
    public AnimatedPngBuilder Add(SKColor color, ushort duration)
    {
        return Add(color, SKRectI.Create(_size), duration, 1000, KeepFrame, false);
    }

    public AnimatedPngBuilder Add(SKColor color, SKRectI area, byte disposal, bool replacesPixels)
    {
        return Add(color, area, 20, 1000, disposal, replacesPixels);
    }

    // The duration is a fraction of a second.
    public AnimatedPngBuilder Add(SKColor color, SKRectI area, ushort duration, ushort divisor, byte disposal, bool replacesPixels)
    {
        var blending = replacesPixels
            ? (byte)0
            : (byte)1;
        _file.Add(
            PngChunkType.FrameControl,
            [
                .. GetBytes(_nextNumber++),
                .. GetBytes((uint)area.Width),
                .. GetBytes((uint)area.Height),
                .. GetBytes((uint)area.Left),
                .. GetBytes((uint)area.Top),
                .. GetBytes(((uint)duration << 16) | divisor),
                disposal,
                blending,
            ]);
        var pixels = Compress(color, area.Size);
        if (!_hasImage)
        {
            _hasImage = true;
            _file.Add(PngChunkType.ImageData, pixels);
            return this;
        }

        // Large frames consist of several blocks, and one of them can be empty.
        var middle = pixels.Length / 2;
        _file.Add(PngChunkType.FrameData, [.. GetBytes(_nextNumber++), .. pixels[..middle]]);
        _file.Add(PngChunkType.FrameData, GetBytes(_nextNumber++));
        _file.Add(PngChunkType.FrameData, [.. GetBytes(_nextNumber++), .. pixels[middle..]]);
        return this;
    }

    public byte[] Build()
    {
        _file.Add(PngChunkType.End, []);
        return _file.Build();
    }

    private static byte[] GetBytes(uint number)
    {
        var bytes = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(bytes, number);
        return bytes;
    }

    // Each line starts with the number of its filter, which is zero here.
    private static byte[] Compress(SKColor color, SKSizeI size)
    {
        using var stream = new MemoryStream();
        using (var compressor = new ZLibStream(stream, CompressionLevel.Optimal, true))
        {
            for (var y = 0; y < size.Height; y++)
            {
                compressor.WriteByte(0);
                for (var x = 0; x < size.Width; x++)
                {
                    compressor.Write([color.Red, color.Green, color.Blue, color.Alpha]);
                }
            }
        }

        return stream.ToArray();
    }
}
