using System;
using System.Linq;
using System.Numerics;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Turns an HDR picture into the variant that its author intends for a usual screen. The calculation
// is that of Skia.
internal sealed class GainMapColors : LightConverter
{
    private const int FactorCount = 4096;

    private readonly LightReader _reader;

    // The numbers of the gain map in the size of the main picture, and those for the current row
    private readonly ScaledRows _rows;
    private readonly Vector4[] _numbers;

    // The factors for all numbers between 0 and 1
    private readonly float[] _redFactors;
    private readonly float[] _greenFactors;
    private readonly float[] _blueFactors;
    private readonly Vector3 _baseOffset;
    private readonly Vector3 _otherOffset;

    // From the colors of the light to those for the calculation, and from these to the ones of the
    // screen
    private readonly Matrix4x4 _toMapColors;
    private readonly Matrix4x4 _toScreenColors;

    public GainMapColors(GainMap map, LightReader reader, ScaledRows rows, int width, SKColorSpaceXyz primaries)
    {
        _reader = reader;
        _rows = rows;
        _numbers = new Vector4[width];
        var red = map.Channels[0];
        var green = map.Channels[1];
        var blue = map.Channels[2];
        _redFactors = CreateFactors(red);
        _greenFactors = CreateFactors(green);
        _blueFactors = CreateFactors(blue);
        _baseOffset = new Vector3(red.BaseOffset, green.BaseOffset, blue.BaseOffset);
        _otherOffset = new Vector3(red.OtherOffset, green.OtherOffset, blue.OtherOffset);
        _toMapColors = PictureColorSpace.CreateMatrix(SKColorSpaceXyz.Rec2020, primaries);
        _toScreenColors = PictureColorSpace.CreateMatrix(primaries, SKColorSpaceXyz.Srgb);
    }

    public override void ConvertRow(int row, ReadOnlySpan<Vector4> source, Span<uint> target)
    {
        _rows.Read(row, _numbers);
        for (var i = 0; i < target.Length; i++)
        {
            var light = Vector3.Transform(_reader.ReadLight(source[i]), _toMapColors);
            light = ((light + _baseOffset) * FindFactors(_numbers[i])) - _otherOffset;
            target[i] = CreatePixel(Vector3.Transform(light, _toScreenColors));
        }
    }

    private static float[] CreateFactors(GainMapChannel channel)
    {
        return [.. Enumerable.Range(0, FactorCount).Select(number => channel.FindFactor(number / (FactorCount - 1f)))];
    }

    private Vector3 FindFactors(Vector4 numbers)
    {
        var places = Vector4.Round(numbers * (FactorCount - 1));
        return new Vector3(_redFactors[(int)places.X], _greenFactors[(int)places.Y], _blueFactors[(int)places.Z]);
    }
}
