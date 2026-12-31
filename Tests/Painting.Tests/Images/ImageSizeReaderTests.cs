using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Drawing;
using HyperText.Layout.Images;
using HyperText.Painting.Images;
using SkiaSharp;
using Xunit;

namespace HyperText.Painting.Tests.Images;

// The layout only reads the header of an image. The size has to be that of the decoded image.
public sealed class ImageSizeReaderTests
{
    private const int Width = 37;
    private const int Height = 21;
    private const long MaximumPixelCount = 1_000_000;

    public static TheoryData<string> Formats => ["png", "jpeg", "webp", "lossless-webp", "gif", "bmp", "old-bmp", "turned-bmp", "ico", "avif", "animated-png"];

    [Theory]
    [MemberData(nameof(Formats))]
    public void SizeIsThatOfDecodedImage(string format)
    {
        var file = Create(format);
        var size = ImageSizeReader.Read(file, MaximumPixelCount);
        Assert.Equal(FindDecodedSize(file), size?.Size);
        Assert.NotNull(size);
        Assert.Equal(PixelOrigin.TopLeft, size.Value.Origin);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void LimitForPixelsCounts(string format)
    {
        var file = Create(format);
        var size = Assert.NotNull(ImageSizeReader.Read(file, MaximumPixelCount)).Size;
        Assert.NotNull(ImageSizeReader.Read(file, size.Width * size.Height));
        Assert.Null(ImageSizeReader.Read(file, (size.Width * size.Height) - 1));
    }

    // The end of the file can be missing, and the header can contain anything. The reader must not
    // fail, and it must not find another size than the decoder.
    [Theory]
    [MemberData(nameof(Formats))]
    public void DamagedFilesAreHarmless(string format)
    {
        const int Seed = 5;
        const int VariantCount = 3000;
        const int HeaderLength = 100;
        var file = Create(format);
        for (var length = 0; length < file.Length; length++)
        {
            Check(file[..length]);
        }

        var random = new Random(Seed);
        for (var i = 0; i < VariantCount; i++)
        {
            var variant = (byte[])file.Clone();
            for (var j = 0; j <= random.Next(3); j++)
            {
                variant[random.Next(Math.Min(HeaderLength, variant.Length))] = (byte)random.Next(256);
            }

            Check(variant);
        }

        static void Check(byte[] variant)
        {
            var size = ImageSizeReader.Read(variant, MaximumPixelCount);
            if (size is not null && FindDecodedSize(variant) is { } decodedSize)
            {
                Assert.Equal(decodedSize, size.Value.Size);
            }
        }
    }

    // Cameras store the pixels as they are, together with the direction for the display.
    [Theory]
    [InlineData("jpeg")]
    [InlineData("webp")]
    [InlineData("png")]
    public void DirectionTurnsSize(string format)
    {
        const int DirectionCount = 8;
        const int FirstTurnedDirection = 5;
        for (var direction = 1; direction <= DirectionCount; direction++)
        {
            var file = AddDirection(format, Create(format), direction);
            var size = Assert.NotNull(ImageSizeReader.Read(file, MaximumPixelCount));
            var expected = direction >= FirstTurnedDirection
                ? new Size(Height, Width)
                : new Size(Width, Height);
            Assert.Equal((PixelOrigin)direction, size.Origin);
            Assert.Equal(expected, size.Size);
            Assert.Equal(new Size(Width, Height), size.OriginalSize);
            if (format is not "webp")
            {
                // The decoder does not turn WebP files, as in Chrome.
                Assert.Equal(FindDecodedSize(file), size.Size);
            }
        }
    }

    [Theory]
    [InlineData(40, 10, 5, 5, 40, 30, 45, 35)]
    [InlineData(40, 50, 5, 5, 10, 10, 40, 50)]
    public void LargeFrameEnlargesGif(int width, int height, int left, int top, int frameWidth, int frameHeight, int expectedWidth, int expectedHeight)
    {
        var file = new GifBuilder(width, height, null).Add(1, 0, left, top, frameWidth, frameHeight, GifBuilder.KeepFrame).Build();
        var size = Assert.NotNull(ImageSizeReader.Read(file, MaximumPixelCount)).Size;
        Assert.Equal(new Size(expectedWidth, expectedHeight), size);
        Assert.Equal(FindDecodedSize(file), size);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AvifFileCanTurnPicture(int count)
    {
        // Only the upper half is visible.
        var aperture = AvifBuilder.CreateAperture(32, 16, 0, -16);
        var file = new AvifBuilder().AddPicture("quarters.obu", 32, 32, aperture, AvifBuilder.CreateRotation(count)).Build();
        var size = Assert.NotNull(ImageSizeReader.Read(file, MaximumPixelCount)).Size;
        var expected = count % 2 == 0
            ? new Size(32, 16)
            : new Size(16, 32);
        Assert.Equal(expected, size);
        Assert.Equal(FindDecodedSize(file), size);
    }

    [Fact]
    public void LargestIconCounts()
    {
        var file = CreateIcon([CreatePixels(16, 16), CreatePixels(48, 40), CreatePixels(32, 32)]);
        var size = Assert.NotNull(ImageSizeReader.Read(file, MaximumPixelCount)).Size;
        Assert.Equal(new Size(48, 40), size);
        Assert.Equal(FindDecodedSize(file), size);
    }

    [Fact]
    public void OtherFilesHaveNoSize()
    {
        Assert.Null(ImageSizeReader.Read("no image"u8.ToArray(), MaximumPixelCount));
        Assert.Null(ImageSizeReader.Read("<svg xmlns='http://www.w3.org/2000/svg' width='5' height='5'/>"u8.ToArray(), MaximumPixelCount));
        Assert.Null(ImageSizeReader.Read(default, MaximumPixelCount));
    }

    private static Size? FindDecodedSize(byte[] file)
    {
        return ImageDecoder.Decode(file, MaximumPixelCount)?.GetImage(default, 1, false) is { } image
            ? new Size((int)image.Width, (int)image.Height)
            : null;
    }

    private static byte[] Create(string format)
    {
        return format switch
        {
            "png" => Encode(SKEncodedImageFormat.Png),
            "jpeg" => Encode(SKEncodedImageFormat.Jpeg),
            "webp" => Encode(SKEncodedImageFormat.Webp),
            "lossless-webp" => EncodeLosslessWebp(),
            "gif" => new GifBuilder(Width, Height, 0).Add(1, 100).Add(2, 100).Build(),
            "bmp" => [.. CreateBitmapHeader(), .. CreatePixels(Width, Height)],
            "old-bmp" => CreateOldBitmap(),
            "turned-bmp" => [.. CreateBitmapHeader(), .. CreatePixels(Width, -Height)],
            "ico" => CreateIcon([CreatePixels(Width, Height)]),
            "avif" => new AvifBuilder().AddPicture("quarters.obu", 32, 32).Build(),
            "animated-png" => new AnimatedPngBuilder(Width, Height, 2, 0).Add(SKColors.Red, 100).Add(SKColors.Blue, 100).Build(),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "The format is not defined."),
        };
    }

    private static byte[] Encode(SKEncodedImageFormat format)
    {
        const int Quality = 80;
        using var bitmap = CreateBitmap();
        using var data = bitmap.Encode(format, Quality);
        return data.ToArray();
    }

    private static byte[] EncodeLosslessWebp()
    {
        const int Effort = 50;
        using var bitmap = CreateBitmap();
        using var pixels = bitmap.PeekPixels();
        using var data = pixels.Encode(new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossless, Effort))!;
        return data.ToArray();
    }

    private static SKBitmap CreateBitmap()
    {
        var bitmap = new SKBitmap(Width, Height);
        bitmap.Erase(SKColors.Green);
        return bitmap;
    }

    private static byte[] CreateBitmapHeader()
    {
        const int PixelPosition = 54;
        var header = new byte[14];
        "BM"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(2), PixelPosition + (Width * Height * 4));
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(10), PixelPosition);
        return header;
    }

    // The header with 40 bytes, and four bytes for each pixel. If the height is negative, the first
    // row is at the top.
    private static byte[] CreatePixels(int width, int height)
    {
        const int HeaderLength = 40;
        const short BitsPerPixel = 32;
        var result = new byte[HeaderLength + (width * Math.Abs(height) * 4)];
        BinaryPrimitives.WriteInt32LittleEndian(result, HeaderLength);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(4), width);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(8), height);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(12), 1);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(14), BitsPerPixel);
        return result;
    }

    // The header with 12 bytes, and three bytes for each pixel
    private static byte[] CreateOldBitmap()
    {
        const int HeaderLength = 12;
        const int PixelPosition = 26;
        const int RowLength = ((Width * 3) + 3) / 4 * 4;
        const short BitsPerPixel = 24;
        var result = new byte[PixelPosition + (RowLength * Height)];
        CreateBitmapHeader().CopyTo(result, 0);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(2), result.Length);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(10), PixelPosition);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(14), HeaderLength);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(18), Width);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(20), Height);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(22), 1);
        BinaryPrimitives.WriteInt16LittleEndian(result.AsSpan(24), BitsPerPixel);
        return result;
    }

    // In an icon, a mask with one bit for each pixel follows after the pixels, and the height
    // contains both.
    private static byte[] CreateIcon(List<byte[]> pictures)
    {
        const int HeaderLength = 6;
        const int EntryLength = 16;
        const int BitsPerRowUnit = 32;
        var entries = new List<byte>();
        var data = new List<byte>();
        foreach (var picture in pictures)
        {
            var width = BinaryPrimitives.ReadInt32LittleEndian(picture.AsSpan(4));
            var height = BinaryPrimitives.ReadInt32LittleEndian(picture.AsSpan(8));
            BinaryPrimitives.WriteInt32LittleEndian(picture.AsSpan(8), 2 * height);
            byte[] content = [.. picture, .. new byte[(width + BitsPerRowUnit - 1) / BitsPerRowUnit * 4 * height]];
            var entry = new byte[EntryLength];
            entry[0] = (byte)width;
            entry[1] = (byte)height;
            entry[4] = 1;
            entry[6] = BitsPerRowUnit;
            BinaryPrimitives.WriteInt32LittleEndian(entry.AsSpan(8), content.Length);
            BinaryPrimitives.WriteInt32LittleEndian(entry.AsSpan(12), HeaderLength + (EntryLength * pictures.Count) + data.Count);
            entries.AddRange(entry);
            data.AddRange(content);
        }

        return [0, 0, 1, 0, (byte)pictures.Count, 0, .. entries, .. data];
    }

    private static byte[] AddDirection(string format, byte[] file, int direction)
    {
        // The list has one entry: the direction as a short number.
        byte[] description = [.. "II"u8, 42, 0, 8, 0, 0, 0, 1, 0, 0x12, 0x01, 3, 0, 1, 0, 0, 0, (byte)direction, 0, 0, 0, 0, 0, 0, 0];
        switch (format)
        {
            case "jpeg":
                byte[] segment = [.. "Exif\0\0"u8, .. description];
                return [0xFF, 0xD8, 0xFF, 0xE1, 0, (byte)(segment.Length + 2), .. segment, .. file[2..]];
            case "webp":
                const int WebpHeaderLength = 12;
                const byte ExifFlag = 8;
                byte[] canvas = [.. "VP8X"u8, 10, 0, 0, 0, ExifFlag, 0, 0, 0, Width - 1, 0, 0, Height - 1, 0, 0];
                byte[] content = [.. "WEBP"u8, .. canvas, .. file[WebpHeaderLength..], .. "EXIF"u8, (byte)description.Length, 0, 0, 0, .. description];
                var length = new byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(length, content.Length);
                return [.. "RIFF"u8, .. length, .. content];
            case "png":
                // The block follows after the header with its fixed length.
                const int HeaderEnd = 33;
                return [.. file[..HeaderEnd], .. CreatePngBlock("eXIf"u8, description), .. file[HeaderEnd..]];
            default:
                throw new ArgumentOutOfRangeException(nameof(format), format, "The format does not contain a direction.");
        }
    }

    private static byte[] CreatePngBlock(ReadOnlySpan<byte> type, byte[] content)
    {
        byte[] checkedPart = [.. type, .. content];
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, content.Length);
        var checksum = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(checksum, FindChecksum(checkedPart));
        return [.. length, .. checkedPart, .. checksum];
    }

    private static uint FindChecksum(byte[] data)
    {
        const uint Polynomial = 0xEDB88320;
        const int BitsPerByte = 8;
        var result = uint.MaxValue;
        foreach (var value in data)
        {
            result ^= value;
            for (var i = 0; i < BitsPerByte; i++)
            {
                result = (result & 1) == 0
                    ? result >> 1
                    : (result >> 1) ^ Polynomial;
            }
        }

        return ~result;
    }
}
