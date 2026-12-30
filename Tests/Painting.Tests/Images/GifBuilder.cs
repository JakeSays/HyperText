using System.IO;

namespace HyperText.Painting.Tests.Images;

// Creates GIF files whose frames are rectangles with a single color. The colors have the numbers 0 for black, 1 for red, 2 for green and
// 3 for blue.
internal sealed class GifBuilder
{
    public const int KeepFrame = 1;
    public const int ClearFrame = 2;
    public const int RestorePreviousFrame = 3;

    private readonly MemoryStream _stream = new();
    private readonly BinaryWriter _writer;
    private readonly int _width;
    private readonly int _height;

    // The file plays once if the number of repetitions is null, and forever if it is zero.
    public GifBuilder(int width, int height, int? repetitions)
    {
        const byte GlobalPaletteWithFourColors = 0x81;
        _writer = new BinaryWriter(_stream);
        _width = width;
        _height = height;
        _writer.Write("GIF89a"u8);
        _writer.Write((ushort)width);
        _writer.Write((ushort)height);
        _writer.Write(GlobalPaletteWithFourColors);
        _writer.Write((byte)0);
        _writer.Write((byte)0);
        _writer.Write([0, 0, 0, 0xFF, 0, 0, 0, 0xFF, 0, 0, 0, 0xFF]);
        if (repetitions is { } count)
        {
            _writer.Write([0x21, 0xFF, 0x0B]);
            _writer.Write("NETSCAPE2.0"u8);
            _writer.Write([3, 1]);
            _writer.Write((ushort)count);
            _writer.Write((byte)0);
        }
    }

    // A frame that covers all of the image
    public GifBuilder Add(int color, int milliseconds)
    {
        return Add(color, milliseconds, 0, 0, _width, _height, KeepFrame);
    }

    public GifBuilder Add(int color, int milliseconds, int left, int top, int width, int height, int disposal)
    {
        const int MillisecondsPerUnit = 10;
        _writer.Write([0x21, 0xF9, 4]);
        _writer.Write((byte)(disposal << 2));
        _writer.Write((ushort)(milliseconds / MillisecondsPerUnit));
        _writer.Write((byte)0);
        _writer.Write((byte)0);

        _writer.Write((byte)0x2C);
        _writer.Write((ushort)left);
        _writer.Write((ushort)top);
        _writer.Write((ushort)width);
        _writer.Write((ushort)height);
        _writer.Write((byte)0);
        WritePixels(color, width * height);
        return this;
    }

    public byte[] Build()
    {
        const byte End = 0x3B;
        _writer.Write(End);
        _writer.Flush();
        return _stream.ToArray();
    }

    // The format compresses pixels, and the codes become longer with each of them. Starting again after every second pixel keeps all codes
    // at three bits.
    private void WritePixels(int color, int count)
    {
        const byte ColorBits = 2;
        const int CodeBits = 3;
        const int StartCode = 4;
        const int EndCode = 5;
        const int MaximumBlockLength = 255;
        const int ByteBits = 8;
        using var bytes = new MemoryStream();
        var buffer = 0;
        var bufferedBits = 0;

        void WriteCode(int code)
        {
            buffer |= code << bufferedBits;
            bufferedBits += CodeBits;
            while (bufferedBits >= ByteBits)
            {
                bytes.WriteByte((byte)buffer);
                buffer >>= ByteBits;
                bufferedBits -= ByteBits;
            }
        }

        for (var i = 0; i < count; i++)
        {
            if (i % 2 == 0)
            {
                WriteCode(StartCode);
            }

            WriteCode(color);
        }

        WriteCode(EndCode);
        bytes.WriteByte((byte)buffer);

        _writer.Write(ColorBits);
        var data = bytes.ToArray();
        for (var start = 0; start < data.Length; start += MaximumBlockLength)
        {
            var length = int.Min(MaximumBlockLength, data.Length - start);
            _writer.Write((byte)length);
            _writer.Write(data, start, length);
        }

        _writer.Write((byte)0);
    }
}
