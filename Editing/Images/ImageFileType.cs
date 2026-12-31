using System;
using HyperText.Layout.Images.Avif;
using HyperText.Layout.Svg;

namespace HyperText.Editing.Images;

// The formats of pictures in mail. Only the content of a file matters, because its name and its
// header are often wrong.
internal sealed class ImageFileType
{
    private static readonly ImageFileType Png = new("image/png", "png");
    private static readonly ImageFileType Jpeg = new("image/jpeg", "jpg");
    private static readonly ImageFileType Gif = new("image/gif", "gif");
    private static readonly ImageFileType WebP = new("image/webp", "webp");
    private static readonly ImageFileType Avif = new("image/avif", "avif");
    private static readonly ImageFileType Bitmap = new("image/bmp", "bmp");
    private static readonly ImageFileType Icon = new("image/x-icon", "ico");
    private static readonly ImageFileType Svg = new("image/svg+xml", "svg");

    public string MediaType { get; }

    // The usual end of the file name after the dot
    public string Extension { get; }

    private ImageFileType(string mediaType, string extension)
    {
        MediaType = mediaType;
        Extension = extension;
    }

    // Returns null if the file is not a picture that browsers know.
    public static ImageFileType? Find(ReadOnlySpan<byte> file)
    {
        ReadOnlySpan<byte> jpegStart = [0xFF, 0xD8, 0xFF];
        ReadOnlySpan<byte> pngStart = [0x89, (byte)'P', (byte)'N', (byte)'G'];
        ReadOnlySpan<byte> iconStart = [0, 0, 1, 0];
        if (file.StartsWith(pngStart))
        {
            return Png;
        }

        if (file.StartsWith(jpegStart))
        {
            return Jpeg;
        }

        if (file.StartsWith("GIF8"u8))
        {
            return Gif;
        }

        if (file.StartsWith(iconStart))
        {
            return Icon;
        }

        if (file.StartsWith("BM"u8))
        {
            return Bitmap;
        }

        const int FormatStart = 8;
        if (file.StartsWith("RIFF"u8) && file.Length > FormatStart && file[FormatStart..].StartsWith("WEBP"u8))
        {
            return WebP;
        }

        if (AvifFileReader.IsAvif(file))
        {
            return Avif;
        }

        return IsSvg(file)
            ? Svg
            : null;
    }

    // The root element can be behind comments and a doctype.
    private static bool IsSvg(ReadOnlySpan<byte> file)
    {
        const int MaximumStartLength = 4096;
        var start = file[..int.Min(file.Length, MaximumStartLength)];
        return SvgFileReader.IsCandidate(start) && start.IndexOf("<svg"u8) >= 0;
    }
}
