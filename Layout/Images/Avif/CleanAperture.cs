using System.Drawing;

namespace HyperText.Layout.Images.Avif;

// The visible part of a picture, with fractions as in the file
internal readonly struct CleanAperture
{
    private readonly uint _widthNumerator;
    private readonly uint _widthDenominator;
    private readonly uint _heightNumerator;
    private readonly uint _heightDenominator;

    // The distance between the centers of the picture and its visible part
    private readonly int _horizontalNumerator;
    private readonly uint _horizontalDenominator;
    private readonly int _verticalNumerator;
    private readonly uint _verticalDenominator;

    public CleanAperture(ref BoxReader reader)
    {
        _widthNumerator = reader.ReadUInt32();
        _widthDenominator = reader.ReadUInt32();
        _heightNumerator = reader.ReadUInt32();
        _heightDenominator = reader.ReadUInt32();
        _horizontalNumerator = (int)reader.ReadUInt32();
        _horizontalDenominator = reader.ReadUInt32();
        _verticalNumerator = (int)reader.ReadUInt32();
        _verticalDenominator = reader.ReadUInt32();
    }

    // The size of the visible part. Like Chrome, we only cut off something on the right and at the
    // bottom. Any other part could hide something that the author does not know about, so the whole
    // picture is visible then.
    public Size FindSize(Size pictureSize)
    {
        return FindLength(_widthNumerator, _widthDenominator, _horizontalNumerator, _horizontalDenominator, pictureSize.Width) is { } width
            && FindLength(_heightNumerator, _heightDenominator, _verticalNumerator, _verticalDenominator, pictureSize.Height) is { } height
                ? new Size(width, height)
                : pictureSize;
    }

    // The result is null if the numbers are invalid, or if the visible part does not start at the
    // edge of the picture.
    private static int? FindLength(uint numerator, uint denominator, int distanceNumerator, uint distanceDenominator, int pictureLength)
    {
        if (denominator == 0 || distanceDenominator == 0 || numerator % denominator != 0)
        {
            return null;
        }

        var length = (long)(numerator / denominator);
        if (length == 0 || length > pictureLength)
        {
            return null;
        }

        // The start is half of the picture, plus the distance, minus half of the visible part.
        var startsAtEdge = ((pictureLength - length) * distanceDenominator) + (2L * distanceNumerator) == 0;
        return startsAtEdge
            ? (int)length
            : null;
    }
}
