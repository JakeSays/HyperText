using System;
using System.Numerics;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// Reads the rows of a decoded picture as red, green and blue. They have to be in their order from
// top to bottom.
internal sealed class PictureRows
{
    private readonly YuvPicture _picture;
    private readonly ColorMatrix _matrix;
    private readonly ColorRows _firstRows;
    private readonly ColorRows _secondRows;
    private readonly ushort[] _brightness;
    private readonly ushort[] _firstColor;
    private readonly ushort[] _secondColor;

    public int Width => _picture.Width;

    public int Height => _picture.Height;

    private PictureRows(YuvPicture picture, ColorMatrix matrix)
    {
        _picture = picture;
        _matrix = matrix;
        _firstRows = new ColorRows(picture, 1);
        _secondRows = new ColorRows(picture, 2);
        _brightness = new ushort[picture.Width];
        _firstColor = new ushort[picture.Width];
        _secondColor = new ushort[picture.Width];
    }

    // The result is null if browsers do not support the colors of the picture.
    public static PictureRows? Create(YuvPicture picture, ColorDescription colors)
    {
        return ColorMatrix.Create(colors, picture.Depth, picture.Layout is PixelLayout.Gray) is { } matrix
            ? new PictureRows(picture, matrix)
            : null;
    }

    // Each result consists of the bytes red, green, blue and 255.
    public void Read(int row, Span<uint> target)
    {
        ReadSamples(row);
        _matrix.ConvertRow(_brightness, _firstColor, _secondColor, target);
    }

    // Each result consists of red, green and blue, which are between 0 and 1.
    public void Read(int row, Span<Vector4> target)
    {
        ReadSamples(row);
        _matrix.ConvertRow(_brightness, _firstColor, _secondColor, target);
    }

    private void ReadSamples(int row)
    {
        _picture.CopyRow(0, row, _brightness);
        _firstRows.Read(row, _firstColor);
        _secondRows.Read(row, _secondColor);
    }
}
