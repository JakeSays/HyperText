using System;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// Reads the color samples of a picture. If there are fewer of them than pixels, the results are
// mixtures of the closest ones.
internal sealed class ColorRows
{
    // The number of bits in the samples of the most exact pictures
    private const int LargestDepth = 12;

    // A sample at the place of the pixel counts three times as much as the next one.
    private const int NearWeight = 3;

    // The sum of all weights is 16.
    private const int WeightBits = 4;
    private const int Rounding = 1 << (WeightBits - 1);

    private readonly YuvPicture _picture;
    private readonly int _plane;

    // The last two rows of samples, and their numbers
    private ushort[] _firstRow;
    private ushort[] _secondRow;
    private int _firstNumber = -1;
    private int _secondNumber = -1;

    public ColorRows(YuvPicture picture, int plane)
    {
        _picture = picture;
        _plane = plane;
        var width = picture.Layout is PixelLayout.Gray
            ? 0
            : picture.GetPlaneWidth(plane);
        _firstRow = new ushort[width];
        _secondRow = new ushort[width];
    }

    // The rows have to be in their order from top to bottom.
    public void Read(int row, Span<ushort> target)
    {
        switch (_picture.Layout)
        {
            case PixelLayout.Gray:
                // The number in the center stands for gray.
                target.Fill((ushort)(1 << (_picture.Depth - 1)));
                break;
            case PixelLayout.FullSize:
                _picture.CopyRow(_plane, row, target);
                break;
            case PixelLayout.HalfWidth:
                var samples = GetRow(row);
                Mix(samples, samples, target);
                break;
            case PixelLayout.HalfSize when _picture.Depth == LargestDepth:
                // Chrome does not mix the samples of these pictures.
                Repeat(GetRow(row / 2), target);
                break;
            case PixelLayout.HalfSize:
                var nearRow = row / 2;
                var farRow = row % 2 == 0
                    ? nearRow - 1
                    : nearRow + 1;
                var near = GetRow(nearRow);
                Mix(near, GetRow(Math.Clamp(farRow, 0, _picture.GetPlaneHeight(_plane) - 1)), target);
                break;
            default:
                throw new InvalidOperationException($"The layout {_picture.Layout} is not defined.");
        }
    }

    private ushort[] GetRow(int number)
    {
        if (number == _firstNumber)
        {
            return _firstRow;
        }

        if (number != _secondNumber)
        {
            // The older one of the two rows is not necessary anymore.
            (_firstRow, _secondRow) = (_secondRow, _firstRow);
            _firstNumber = _secondNumber;
            _picture.CopyRow(_plane, number, _secondRow);
            _secondNumber = number;
        }

        return _secondRow;
    }

    private static void Repeat(ushort[] samples, Span<ushort> target)
    {
        for (var i = 0; i < target.Length; i++)
        {
            target[i] = samples[i / 2];
        }
    }

    private static void Mix(ushort[] near, ushort[] far, Span<ushort> target)
    {
        // Like in Chrome, the last pixel of a row with an odd length only depends on its own
        // sample.
        var last = target.Length - 1;
        for (var i = 0; i < target.Length; i++)
        {
            var place = i / 2;
            var next = i % 2 == 0
                ? place - 1
                : place + 1;
            if (i == 0 || i == last)
            {
                next = place;
            }

            var nearSum = (NearWeight * near[place]) + far[place];
            var nextSum = (NearWeight * near[next]) + far[next];
            target[i] = (ushort)(((NearWeight * nearSum) + nextSum + Rounding) >> WeightBits);
        }
    }
}
