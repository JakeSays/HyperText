using System;
using System.Buffers.Binary;
using HyperText.Layout.Images.Avif;

namespace HyperText.Layout.Images;

// Finds the size of a picture in the header of its file. The pixels stay encoded. SVG files need
// styles for this, so they are not a part of this class.
internal static class ImageSizeReader
{
    private const int ByteBits = 8;
    private const int WebpHeaderLength = 12;

    // The result is null if the format is not known, if the header is damaged, or if the picture
    // has too many pixels.
    public static PictureSize? Read(ReadOnlyMemory<byte> file, long maximumPixelCount)
    {
        var bytes = file.Span;
        PictureSize? result;
        if (AvifFileReader.IsAvif(bytes))
        {
            result = ReadAvif(file, maximumPixelCount);
        }
        else if (bytes.StartsWith(PngFormat.Signature))
        {
            result = ReadPng(bytes);
        }
        else if (bytes.StartsWith("GIF87a"u8) || bytes.StartsWith("GIF89a"u8))
        {
            result = ReadGif(bytes);
        }
        else if (bytes.StartsWith("RIFF"u8) && bytes.Length >= WebpHeaderLength && bytes[8..].StartsWith("WEBP"u8))
        {
            result = ReadWebp(bytes);
        }
        else if (bytes.StartsWith("BM"u8))
        {
            const int FileHeaderLength = 14;
            result = bytes.Length > FileHeaderLength
                ? ReadBitmapHeader(bytes[FileHeaderLength..], false)
                : null;
        }
        else if (bytes.StartsWith((ReadOnlySpan<byte>)[0, 0, 1, 0]) || bytes.StartsWith((ReadOnlySpan<byte>)[0, 0, 2, 0]))
        {
            result = ReadIcon(bytes);
        }
        else
        {
            result = ReadJpeg(bytes);
        }

        return result is { Size: { Width: > 0, Height: > 0 } size } && (long)size.Width * size.Height <= maximumPixelCount
            ? result
            : null;
    }

    private static PictureSize? ReadAvif(ReadOnlyMemory<byte> file, long maximumPixelCount)
    {
        return AvifFileReader.Read(file.Span) is { } content && PictureFinder.Find(file, content, maximumPixelCount) is { } picture
            ? PictureSize.CreateUpright(picture.FindSize(), picture.FindOrigin())
            : null;
    }

    // The first block contains the size.
    private static PictureSize? ReadPng(ReadOnlySpan<byte> file)
    {
        const int TypePosition = 12;
        const int WidthPosition = 16;
        const int HeightPosition = 20;
        const int HeaderEnd = 24;
        if (file.Length < HeaderEnd || (PngChunkType)BinaryPrimitives.ReadUInt32BigEndian(file[TypePosition..]) is not PngChunkType.Header)
        {
            return null;
        }

        return PictureSize.CreateFromFile(
            BinaryPrimitives.ReadInt32BigEndian(file[WidthPosition..]),
            BinaryPrimitives.ReadInt32BigEndian(file[HeightPosition..]),
            ExifDirection.FindInPng(file));
    }

    // If the first frame is larger than the size in the header, the frame counts, as in Chrome.
    private static PictureSize? ReadGif(ReadOnlySpan<byte> file)
    {
        const int WidthPosition = 6;
        const int HeightPosition = 8;
        const int FlagsPosition = 10;
        const int HeaderLength = 13;
        const byte Extension = 0x21;
        const byte Frame = 0x2C;
        const int FrameLength = 10;
        if (file.Length < HeaderLength)
        {
            return null;
        }

        var width = (int)BinaryPrimitives.ReadUInt16LittleEndian(file[WidthPosition..]);
        var height = (int)BinaryPrimitives.ReadUInt16LittleEndian(file[HeightPosition..]);
        var position = HeaderLength + FindGifTableLength(file[FlagsPosition]);
        while (position + 1 < file.Length && file[position] == Extension)
        {
            // A block starts with its kind. Each part of its data starts with the length, and an
            // empty part ends the block.
            position += 2;
            while (position < file.Length && file[position] > 0)
            {
                position += file[position] + 1;
            }

            position++;
        }

        if (position + FrameLength > file.Length || file[position] != Frame)
        {
            // The pixels are in the frames, so nothing is visible then.
            return null;
        }

        var frame = file[(position + 1)..];
        var right = BinaryPrimitives.ReadUInt16LittleEndian(frame) + BinaryPrimitives.ReadUInt16LittleEndian(frame[4..]);
        var bottom = BinaryPrimitives.ReadUInt16LittleEndian(frame[2..]) + BinaryPrimitives.ReadUInt16LittleEndian(frame[6..]);
        return PictureSize.CreateFromFile(int.Max(width, right), int.Max(height, bottom));
    }

    // The table with the colors of all frames is optional.
    private static int FindGifTableLength(byte flags)
    {
        const int TableFlag = 0x80;
        const int SizeMask = 7;
        const int BytesPerColor = 3;
        return (flags & TableFlag) != 0
            ? BytesPerColor << ((flags & SizeMask) + 1)
            : 0;
    }

    private static PictureSize? ReadWebp(ReadOnlySpan<byte> file)
    {
        const int NameLength = 4;
        const int ChunkHeaderLength = 8;
        PictureSize? result = null;
        var origin = PixelOrigin.TopLeft;
        var rest = file[WebpHeaderLength..];
        while (rest.Length > ChunkHeaderLength)
        {
            var name = rest[..NameLength];
            var length = BinaryPrimitives.ReadUInt32LittleEndian(rest[NameLength..]);
            var data = rest[ChunkHeaderLength..];
            if (length > data.Length)
            {
                // The start of incomplete pixels is enough.
                length = (uint)data.Length;
            }

            var content = data[..(int)length];
            if (name.SequenceEqual("VP8X"u8))
            {
                result ??= ReadWebpCanvas(content);
            }
            else if (name.SequenceEqual("VP8 "u8))
            {
                result ??= ReadLossyWebp(content);
            }
            else if (name.SequenceEqual("VP8L"u8))
            {
                result ??= ReadLosslessWebp(content);
            }
            else if (name.SequenceEqual("EXIF"u8))
            {
                origin = ExifDirection.Read(content);
            }

            // Each block starts at an even position.
            var nextPosition = (int)length + ((int)length & 1);
            rest = nextPosition < data.Length
                ? data[nextPosition..]
                : [];
        }

        return result is { Size: var size }
            ? PictureSize.CreateFromFile(size.Width, size.Height, origin)
            : null;
    }

    // A file with animations or camera data starts with this block. It contains both lengths minus
    // one, in three bytes each.
    private static PictureSize? ReadWebpCanvas(ReadOnlySpan<byte> content)
    {
        const int WidthPosition = 4;
        const int HeightPosition = 7;
        const int ContentLength = 10;
        return content.Length < ContentLength
            ? null
            : PictureSize.CreateFromFile(ReadThreeBytes(content[WidthPosition..]) + 1, ReadThreeBytes(content[HeightPosition..]) + 1);
    }

    private static PictureSize? ReadLossyWebp(ReadOnlySpan<byte> content)
    {
        const int MarkPosition = 3;
        const int WidthPosition = 6;
        const int HeightPosition = 8;
        const int HeaderLength = 10;

        // The upper two bits contain a scale that browsers ignore.
        const int LengthMask = 0x3FFF;
        return content.Length >= HeaderLength && content[MarkPosition..].StartsWith((ReadOnlySpan<byte>)[0x9D, 0x01, 0x2A])
            ? PictureSize.CreateFromFile(
                BinaryPrimitives.ReadUInt16LittleEndian(content[WidthPosition..]) & LengthMask,
                BinaryPrimitives.ReadUInt16LittleEndian(content[HeightPosition..]) & LengthMask)
            : null;
    }

    private static PictureSize? ReadLosslessWebp(ReadOnlySpan<byte> content)
    {
        const byte Mark = 0x2F;
        const int LengthBits = 14;
        const uint LengthMask = (1 << LengthBits) - 1;
        if (content.Length <= sizeof(uint) || content[0] != Mark)
        {
            return null;
        }

        var bits = BinaryPrimitives.ReadUInt32LittleEndian(content[1..]);
        return PictureSize.CreateFromFile((int)(bits & LengthMask) + 1, (int)((bits >> LengthBits) & LengthMask) + 1);
    }

    private static int ReadThreeBytes(ReadOnlySpan<byte> data)
    {
        return data[0] | (data[1] << ByteBits) | (data[2] << (2 * ByteBits));
    }

    // The oldest variant of the format has short numbers. In a file with icons, the height also
    // contains a mask.
    private static PictureSize? ReadBitmapHeader(ReadOnlySpan<byte> header, bool isIcon)
    {
        const uint OldHeaderLength = 12;
        const int WidthPosition = 4;
        const int OldHeightPosition = 6;
        const int HeightPosition = 8;
        if (header.Length < OldHeaderLength)
        {
            return null;
        }

        int width;
        int height;
        if (BinaryPrimitives.ReadUInt32LittleEndian(header) == OldHeaderLength)
        {
            width = BinaryPrimitives.ReadUInt16LittleEndian(header[WidthPosition..]);
            height = BinaryPrimitives.ReadUInt16LittleEndian(header[OldHeightPosition..]);
        }
        else
        {
            width = BinaryPrimitives.ReadInt32LittleEndian(header[WidthPosition..]);
            height = BinaryPrimitives.ReadInt32LittleEndian(header[HeightPosition..]);
        }

        if (height < 0 && height != int.MinValue)
        {
            // The first row of the file is at the top.
            height = -height;
        }

        var pictureHeight = isIcon
            ? height / 2
            : height;
        return PictureSize.CreateFromFile(width, pictureHeight);
    }

    // The file can contain the same icon in several sizes, and the largest one counts. The size is
    // that of the picture itself, because the list can be wrong.
    private static PictureSize? ReadIcon(ReadOnlySpan<byte> file)
    {
        const int CountPosition = 4;
        const int HeaderLength = 6;
        const int EntryLength = 16;
        const int OffsetPosition = 12;
        if (file.Length < HeaderLength)
        {
            return null;
        }

        PictureSize? result = null;
        var largestArea = 0L;
        var entries = file[HeaderLength..];
        var count = Math.Min(BinaryPrimitives.ReadUInt16LittleEndian(file[CountPosition..]), entries.Length / EntryLength);
        for (var i = 0; i < count; i++)
        {
            var offset = BinaryPrimitives.ReadUInt32LittleEndian(entries[((i * EntryLength) + OffsetPosition)..]);
            if (offset >= file.Length)
            {
                continue;
            }

            var picture = file[(int)offset..];
            var size = picture.StartsWith(PngFormat.Signature)
                ? ReadPng(picture)
                : ReadBitmapHeader(picture, true);
            if (size is { Size: { Width: > 0, Height: > 0 } iconSize } && (long)iconSize.Width * iconSize.Height > largestArea)
            {
                largestArea = (long)iconSize.Width * iconSize.Height;
                result = size;
            }
        }

        return result;
    }

    // The file consists of segments. Each one starts with a mark, and nearly all of them contain
    // their length.
    private static PictureSize? ReadJpeg(ReadOnlySpan<byte> file)
    {
        const byte MarkStart = 0xFF;
        const byte FileStart = 0xD8;
        const byte PixelStart = 0xDA;
        const byte CameraData = 0xE1;
        const int FrameLength = 7;
        if (file.Length < 2 || file[0] != MarkStart || file[1] != FileStart)
        {
            return null;
        }

        PictureSize? result = null;
        var origin = PixelOrigin.TopLeft;
        var rest = file[2..];
        while (true)
        {
            // Any number of bytes with this value can be before a mark.
            var start = rest.IndexOf(MarkStart);
            if (start < 0)
            {
                break;
            }

            rest = rest[start..].TrimStart(MarkStart);
            if (rest.Length <= sizeof(ushort) || rest[0] == PixelStart)
            {
                break;
            }

            var mark = rest[0];
            if (!HasLength(mark))
            {
                rest = rest[1..];
                continue;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(rest[1..]);
            if (length < sizeof(ushort) || length >= rest.Length)
            {
                break;
            }

            var content = rest[(1 + sizeof(ushort))..(1 + length)];
            var signature = "Exif\0\0"u8;
            if (mark == CameraData && content.StartsWith(signature))
            {
                origin = ExifDirection.Read(content[signature.Length..]);
            }
            else if (IsFrame(mark) && content.Length >= FrameLength - 1)
            {
                // The first byte is the number of bits for each sample, and the height comes before
                // the width.
                var height = BinaryPrimitives.ReadUInt16BigEndian(content[1..]);
                result ??= PictureSize.CreateFromFile(BinaryPrimitives.ReadUInt16BigEndian(content[3..]), height);
            }

            rest = rest[(1 + length)..];
        }

        return result is { Size: var size }
            ? PictureSize.CreateFromFile(size.Width, size.Height, origin)
            : null;
    }

    // Marks for synchronization only consist of the mark itself.
    private static bool HasLength(byte mark)
    {
        return mark is not (0x00 or 0x01 or (>= 0xD0 and <= 0xD9));
    }

    // The mark also decides about the compression. The numbers between them have other meanings.
    private static bool IsFrame(byte mark)
    {
        return mark is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);
    }
}
