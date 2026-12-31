using System;
using System.Linq;
using HyperText.Painting.Images;
using SkiaSharp;

namespace HyperText.Painting.Tests.Images;

// Describes the frames of small images as text. The letters are the colors, a point is transparent,
// and a space is the end of a line.
internal static class FrameText
{
    public static string[] DescribeAll(FrameDecoder decoder)
    {
        return [.. Enumerable.Range(0, decoder.Durations.Length).Select(index => Describe(decoder, index))];
    }

    public static string Describe(FrameDecoder decoder, int index)
    {
        using var image = decoder.Decode(index)!;
        return Describe(image);
    }

    public static string Describe(SKImage image)
    {
        using var bitmap = SKBitmap.FromImage(image);
        var rows = Enumerable.Range(0, bitmap.Height)
            .Select(y => string.Concat(Enumerable.Range(0, bitmap.Width).Select(x => Describe(bitmap.GetPixel(x, y)))));
        return string.Join(' ', rows);
    }

    private static char Describe(SKColor color)
    {
        return color switch
        {
            { Alpha: 0 } => '.',
            { Red: byte.MaxValue, Green: 0, Blue: 0 } => 'r',
            { Red: 0, Green: byte.MaxValue, Blue: 0 } => 'g',
            { Red: 0, Green: 0, Blue: byte.MaxValue } => 'b',
            _ => throw new InvalidOperationException($"The image does not contain the color {color}."),
        };
    }
}
