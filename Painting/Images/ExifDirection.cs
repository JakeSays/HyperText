using System;
using System.Buffers.Binary;
using SkiaSharp;

namespace HyperText.Painting.Images;

// Finds the direction of a picture in the data that a camera stores. Skia only does this for some formats, and PNG is not one of them.
internal static class ExifDirection
{
    private const int NumberSize = sizeof(uint);

    // The result is the usual direction if the file does not contain another one.
    public static SKEncodedOrigin FindInPng(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith(PngFileBuilder.Signature))
        {
            return SKEncodedOrigin.TopLeft;
        }

        // Each block consists of the length, the type, the data and a checksum.
        var rest = file[PngFileBuilder.Signature.Length..];
        while (rest.Length > 2 * NumberSize)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(rest);
            var type = (PngChunkType)BinaryPrimitives.ReadUInt32BigEndian(rest[NumberSize..]);
            var content = rest[(2 * NumberSize)..];

            // As the standard demands, the data does not count behind the pixels.
            if (type is PngChunkType.ImageData || length + NumberSize > content.Length)
            {
                break;
            }

            if (type is PngChunkType.CameraData)
            {
                return Read(content[..(int)length]);
            }

            rest = content[((int)length + NumberSize)..];
        }

        return SKEncodedOrigin.TopLeft;
    }

    // The data has the format of a TIFF file, whose numbers can start with either end. It begins with a list of entries.
    private static SKEncodedOrigin Read(ReadOnlySpan<byte> data)
    {
        const int HeaderSize = 8;
        const int EntrySize = 12;
        const int ValueOffset = 8;
        const ushort DirectionTag = 0x0112;
        var isLittleEndian = data.StartsWith("II"u8);
        if (data.Length < HeaderSize || !(isLittleEndian || data.StartsWith("MM"u8)))
        {
            return SKEncodedOrigin.TopLeft;
        }

        var listStart = isLittleEndian
            ? BinaryPrimitives.ReadUInt32LittleEndian(data[NumberSize..])
            : BinaryPrimitives.ReadUInt32BigEndian(data[NumberSize..]);
        if (listStart > (uint)data.Length - sizeof(ushort))
        {
            return SKEncodedOrigin.TopLeft;
        }

        var list = data[(int)listStart..];
        var count = ReadShortNumber(list, isLittleEndian);
        var entries = list[sizeof(ushort)..];
        for (var i = 0; i < count && entries.Length >= EntrySize; i++)
        {
            if (ReadShortNumber(entries, isLittleEndian) == DirectionTag)
            {
                var direction = (SKEncodedOrigin)ReadShortNumber(entries[ValueOffset..], isLittleEndian);
                return Enum.IsDefined(direction)
                    ? direction
                    : SKEncodedOrigin.TopLeft;
            }

            entries = entries[EntrySize..];
        }

        return SKEncodedOrigin.TopLeft;
    }

    private static ushort ReadShortNumber(ReadOnlySpan<byte> data, bool isLittleEndian)
    {
        return isLittleEndian
            ? BinaryPrimitives.ReadUInt16LittleEndian(data)
            : BinaryPrimitives.ReadUInt16BigEndian(data);
    }
}
