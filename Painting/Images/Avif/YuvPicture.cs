using System;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// A decoded picture that consists of brightness and color samples. The brightness is the plane 0,
// and the colors are the planes 1 and 2.
internal abstract class YuvPicture : IDisposable
{
    public const int PlaneCount = 3;

    public int Width { get; }

    public int Height { get; }

    // The number of bits in each sample
    public int Depth { get; }

    public PixelLayout Layout { get; }

    public ColorDescription Colors { get; }

    protected YuvPicture(int width, int height, int depth, PixelLayout layout, ColorDescription colors)
    {
        Width = width;
        Height = height;
        Depth = depth;
        Layout = layout;
        Colors = colors;
    }

    // Copies a row of a plane, which has to exist in this layout.
    public abstract void CopyRow(int plane, int row, Span<ushort> target);

    public abstract void Dispose();

    public int GetPlaneWidth(int plane)
    {
        return plane > 0 && Layout is PixelLayout.HalfSize or PixelLayout.HalfWidth
            ? Halve(Width)
            : Width;
    }

    public int GetPlaneHeight(int plane)
    {
        return plane > 0 && Layout is PixelLayout.HalfSize
            ? Halve(Height)
            : Height;
    }

    // The last sample can belong to a single pixel.
    private static int Halve(int length)
    {
        return (length / 2) + (length % 2);
    }
}
