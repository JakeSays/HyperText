using System;
using System.Buffers.Binary;
using System.Numerics;

namespace HyperText.Painting.Images;

// Reads the start of a file with the extension "cur". It can contain the same mouse pointer in
// several sizes.
internal static class CursorFile
{
    private static ReadOnlySpan<byte> Signature => [0, 0, 2, 0];

    // The pixel of the largest picture that points at something, or null for all other formats. The
    // decoder uses the same picture.
    public static Vector2? FindHotspot(ReadOnlySpan<byte> file)
    {
        const int CountPosition = 4;
        const int HeaderLength = 6;
        const int EntryLength = 16;
        const int LeftPosition = 4;
        const int TopPosition = 6;
        if (file.Length < HeaderLength || !file.StartsWith(Signature))
        {
            return null;
        }

        Vector2? result = null;
        var largestArea = 0;
        var entries = file[HeaderLength..];
        var count = Math.Min(BinaryPrimitives.ReadUInt16LittleEndian(file[CountPosition..]), entries.Length / EntryLength);
        for (var i = 0; i < count; i++)
        {
            var entry = entries.Slice(i * EntryLength, EntryLength);
            var area = ReadLength(entry[0]) * ReadLength(entry[1]);
            if (area > largestArea)
            {
                largestArea = area;
                result = new Vector2(
                    BinaryPrimitives.ReadUInt16LittleEndian(entry[LeftPosition..]),
                    BinaryPrimitives.ReadUInt16LittleEndian(entry[TopPosition..]));
            }
        }

        return result;
    }

    // One byte is too small for 256 pixels, so zero stands for this length.
    private static int ReadLength(byte length)
    {
        const int LargestLength = 256;
        return length == 0
            ? LargestLength
            : length;
    }
}
