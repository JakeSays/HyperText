using System;

namespace HyperText.Painting.Images;

/// <summary>
/// Converts images for other programs. Many mail programs cannot display AVIF or WebP files, for
/// example.
/// </summary>
public static class ImageConverter
{
    /// <summary>
    /// Converts an image into a PNG file. The image is upright, and its colors are those in a
    /// document.
    /// </summary>
    /// <param name="data">
    /// The bytes of a file in one of the formats that a document can display, except for SVG.
    /// </param>
    /// <param name="limits">
    /// The limit for the number of pixels, or null for the default limits.
    /// </param>
    /// <returns>
    /// The PNG file, which contains the first picture of an animation. The result is null if the
    /// format is unknown, the file is damaged or the image has too many pixels. AVIF files also
    /// need the native library <c>dav1d</c>.
    /// </returns>
    public static byte[]? ConvertToPng(ReadOnlySpan<byte> data, RenderingLimits? limits = null)
    {
        var usedLimits = limits ?? RenderingLimits.Default;
        return ImageDecoder.Decode(data, usedLimits.MaximumImagePixelCount)?.Encode();
    }
}
