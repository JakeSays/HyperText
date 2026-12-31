using System;
using System.Numerics;

namespace HyperText.Painting.Images.Avif;

// Reads the rows of a picture in the size of another one. The results are mixtures of the closest
// pixels.
internal sealed class ScaledRows
{
    private const float Half = 0.5f;

    private readonly PictureRows _rows;
    private readonly int _height;

    // The left one of the two closest pixels for each column, and how much the right one counts
    private readonly int[] _columns;
    private readonly float[] _weights;

    // The last two rows of the picture, and the number of the second one
    private Vector4[] _upperRow;
    private Vector4[] _lowerRow;
    private int _lastNumber = -1;

    public ScaledRows(PictureRows rows, int width, int height)
    {
        _rows = rows;
        _height = height;
        _columns = new int[width];
        _weights = new float[width];
        for (var i = 0; i < width; i++)
        {
            var place = FindPlace(i, width, rows.Width);
            _columns[i] = (int)place;
            _weights[i] = place - _columns[i];
        }

        _upperRow = new Vector4[rows.Width];
        _lowerRow = new Vector4[rows.Width];
    }

    // The rows have to be in their order from top to bottom.
    public void Read(int row, Span<Vector4> target)
    {
        var place = FindPlace(row, _height, _rows.Height);
        var upperNumber = (int)place;
        var lowerNumber = Math.Min(upperNumber + 1, _rows.Height - 1);
        while (_lastNumber < lowerNumber)
        {
            // The older one of the two rows is not necessary anymore.
            (_upperRow, _lowerRow) = (_lowerRow, _upperRow);
            _lastNumber++;
            _rows.Read(_lastNumber, _lowerRow);
        }

        var upperRow = upperNumber == lowerNumber
            ? _lowerRow
            : _upperRow;
        var lastColumn = _rows.Width - 1;
        for (var i = 0; i < target.Length; i++)
        {
            var left = _columns[i];
            var right = Math.Min(left + 1, lastColumn);
            var upper = Vector4.Lerp(upperRow[left], upperRow[right], _weights[i]);
            var lower = Vector4.Lerp(_lowerRow[left], _lowerRow[right], _weights[i]);
            target[i] = Vector4.Lerp(upper, lower, place - upperNumber);
        }
    }

    // The number of a pixel stands for its center.
    private static float FindPlace(int number, int length, int sourceLength)
    {
        return Math.Clamp(((number + Half) * sourceLength / length) - Half, 0, sourceLength - 1);
    }
}
