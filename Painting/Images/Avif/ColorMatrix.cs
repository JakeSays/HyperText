using System;
using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using HyperText.Layout.Images.Avif;

namespace HyperText.Painting.Images.Avif;

// Turns brightness and color samples into red, green and blue.
internal sealed class ColorMatrix
{
    // The results are whole numbers with this many bits after the point.
    private const int FractionBits = 16;
    private const float LargestByte = 255;
    private const int SmallDepth = 8;

    // How much the samples of each plane add to red, green and blue. The fourth number is the
    // opacity.
    private readonly Vector128<int>[] _brightness;
    private readonly Vector128<int>[] _firstColor;
    private readonly Vector128<int>[] _secondColor;

    // Whether the samples are results of a calculation with whole numbers, which other methods
    // cannot undo
    private readonly bool _isLossless;

    private ColorMatrix(Vector128<int>[] brightness, Vector128<int>[] firstColor, Vector128<int>[] secondColor, bool isLossless)
    {
        _brightness = brightness;
        _firstColor = firstColor;
        _secondColor = secondColor;
        _isLossless = isLossless;
    }

    // The result is null if browsers do not support these colors.
    public static ColorMatrix? Create(ColorDescription colors, int depth, bool isGray)
    {
        const int LosslessDepth = 10;
        const int FirstUnsupported = 10;
        var matrix = isGray
            ? MatrixCoefficients.Bt601
            : colors.Matrix;
        Vector3 brightness;
        Vector3 firstColor;
        Vector3 secondColor;
        switch (matrix)
        {
            case MatrixCoefficients.Identity:
                brightness = Vector3.UnitY;
                firstColor = Vector3.UnitZ;
                secondColor = Vector3.UnitX;
                break;
            case MatrixCoefficients.YCgCo:
                brightness = Vector3.One;
                firstColor = new Vector3(-1, 1, -1);
                secondColor = new Vector3(1, 0, -1);
                break;
            case MatrixCoefficients.LosslessYCgCo when depth != LosslessDepth:
                return null;
            case MatrixCoefficients.LosslessYCgCo:
                return new ColorMatrix([], [], [], true);
            case MatrixCoefficients.Bt709:
            case MatrixCoefficients.Unspecified:
            case MatrixCoefficients.Fcc:
            case MatrixCoefficients.Bt470BG:
            case MatrixCoefficients.Bt601:
            case MatrixCoefficients.Smpte240:
            case MatrixCoefficients.Bt2020:
            case MatrixCoefficients.ChromaDerived:
                var weights = FindWeights(matrix, colors.Primaries);
                brightness = Vector3.One;
                firstColor = new Vector3(0, -2 * weights.Z * (1 - weights.Z) / weights.Y, 2 * (1 - weights.Z));
                secondColor = new Vector3(2 * (1 - weights.X), -2 * weights.X * (1 - weights.X) / weights.Y, 0);
                break;
            default:
                // Smaller unknown numbers are reserved, and programs treat them like an unspecified
                // one.
                return (int)matrix < FirstUnsupported
                    ? Create(new ColorDescription(colors.Primaries, colors.Transfer, MatrixCoefficients.Unspecified, colors.IsFullRange), depth, isGray)
                    : null;
        }

        var range = new SampleRange(depth, colors.IsFullRange);
        var hasSignedColors = matrix is not MatrixCoefficients.Identity;
        return new ColorMatrix(
            CreateTable(brightness, depth, range, false, LargestByte),
            CreateTable(firstColor, depth, range, hasSignedColors, 0),
            CreateTable(secondColor, depth, range, hasSignedColors, 0),
            false);
    }

    // The samples for a color of an author with 16 bits for red, green and blue
    public static Vector3 FindSamples(ColorDescription colors, int depth, ImmutableArray<ushort> color)
    {
        var red = color[0] / (float)ushort.MaxValue;
        var green = color[1] / (float)ushort.MaxValue;
        var blue = color[2] / (float)ushort.MaxValue;
        var range = new SampleRange(depth, colors.IsFullRange);
        if (colors.Matrix is MatrixCoefficients.Identity)
        {
            return new Vector3(range.CreateBrightness(green), range.CreateBrightness(blue), range.CreateBrightness(red));
        }

        if (colors.Matrix is MatrixCoefficients.YCgCo)
        {
            const int GreenWeight = 2;
            const int WeightSum = 4;
            return new Vector3(
                range.CreateBrightness((red + (GreenWeight * green) + blue) / WeightSum),
                range.CreateColor(((GreenWeight * green) - red - blue) / WeightSum),
                range.CreateColor((red - blue) / 2));
        }

        var weights = FindWeights(colors.Matrix, colors.Primaries);
        var brightness = (weights.X * red) + (weights.Y * green) + (weights.Z * blue);
        return new Vector3(
            range.CreateBrightness(brightness),
            range.CreateColor((blue - brightness) / (2 * (1 - weights.Z))),
            range.CreateColor((red - brightness) / (2 * (1 - weights.X))));
    }

    // Each result consists of the bytes red, green, blue and 255.
    public void ConvertRow(ReadOnlySpan<ushort> brightness, ReadOnlySpan<ushort> firstColor, ReadOnlySpan<ushort> secondColor, Span<uint> target)
    {
        if (_isLossless)
        {
            ConvertLosslessRow(brightness, firstColor, secondColor, target);
            return;
        }

        var maximum = Vector128.Create((int)LargestByte);
        for (var i = 0; i < target.Length; i++)
        {
            var sum = _brightness[brightness[i]] + _firstColor[firstColor[i]] + _secondColor[secondColor[i]];
            var pixel = Vector128.Min(Vector128.Max(sum >> FractionBits, Vector128<int>.Zero), maximum);
            var halves = Vector128.Narrow(pixel, pixel);
            target[i] = Vector128.Narrow(halves, halves).AsUInt32().ToScalar();
        }
    }

    // Each result consists of red, green and blue, which are between 0 and 1.
    public void ConvertRow(ReadOnlySpan<ushort> brightness, ReadOnlySpan<ushort> firstColor, ReadOnlySpan<ushort> secondColor, Span<Vector4> target)
    {
        const float Scale = LargestByte * (1 << FractionBits);
        if (_isLossless)
        {
            var bytes = new uint[target.Length];
            ConvertLosslessRow(brightness, firstColor, secondColor, bytes);
            for (var i = 0; i < target.Length; i++)
            {
                var pixel = Vector128.CreateScalar(bytes[i]).AsByte();
                target[i] = new Vector4(pixel[0], pixel[1], pixel[2], 0) / LargestByte;
            }

            return;
        }

        for (var i = 0; i < target.Length; i++)
        {
            var sum = _brightness[brightness[i]] + _firstColor[firstColor[i]] + _secondColor[secondColor[i]];
            target[i] = Vector4.Clamp(Vector128.ConvertToSingle(sum).AsVector4() / Scale, Vector4.Zero, Vector4.One);
        }
    }

    private static void ConvertLosslessRow(ReadOnlySpan<ushort> brightness, ReadOnlySpan<ushort> firstColor, ReadOnlySpan<ushort> secondColor, Span<uint> target)
    {
        const int Center = 512;
        var bytes = MemoryMarshal.AsBytes(target);
        for (var i = 0; i < target.Length; i++)
        {
            var first = firstColor[i] - Center;
            var second = secondColor[i] - Center;
            var sum = brightness[i] - (first >> 1);
            var blue = sum - (second >> 1);
            var pixel = bytes.Slice(i * sizeof(uint), sizeof(uint));
            pixel[0] = ClampToByte(blue + second);
            pixel[1] = ClampToByte(sum + first);
            pixel[2] = ClampToByte(blue);
            pixel[3] = byte.MaxValue;
        }
    }

    private static byte ClampToByte(int value)
    {
        return (byte)Math.Clamp(value, byte.MinValue, byte.MaxValue);
    }

    // How much red, green and blue there is in the brightness
    private static Vector3 FindWeights(MatrixCoefficients matrix, ColorPrimaries primaries)
    {
        return matrix switch
        {
            MatrixCoefficients.Bt709 => CreateWeights(0.2126f, 0.0722f),
            MatrixCoefficients.Fcc => CreateWeights(0.30f, 0.11f),
            MatrixCoefficients.Unspecified or MatrixCoefficients.Bt470BG or MatrixCoefficients.Bt601 => CreateWeights(0.299f, 0.114f),
            MatrixCoefficients.Smpte240 => CreateWeights(0.212f, 0.087f),
            MatrixCoefficients.Bt2020 => CreateWeights(0.2627f, 0.0593f),
            MatrixCoefficients.ChromaDerived => FindWeights(primaries),

            // The file contains a number that is not defined, or one for which a calculation with
            // whole numbers replaces the weights.
            _ => CreateWeights(0.299f, 0.114f),
        };
    }

    // The results of the calculation in section 8 of the standard ITU-T H.273
    private static Vector3 FindWeights(ColorPrimaries primaries)
    {
        return primaries switch
        {
            ColorPrimaries.Bt709 or ColorPrimaries.Unspecified or ColorPrimaries.Xyz => CreateWeights(0.2126f, 0.0722f),
            ColorPrimaries.Bt470M => CreateWeights(0.299f, 0.1146f),
            ColorPrimaries.Bt470BG => CreateWeights(0.222f, 0.0713f),
            ColorPrimaries.Bt601 or ColorPrimaries.Smpte240 => CreateWeights(0.212f, 0.087f),
            ColorPrimaries.Film => CreateWeights(0.2536f, 0.06808f),
            ColorPrimaries.Bt2020 => CreateWeights(0.2627f, 0.0593f),
            ColorPrimaries.Smpte431 => CreateWeights(0.2095f, 0.0689f),
            ColorPrimaries.DisplayP3 => CreateWeights(0.229f, 0.0793f),
            ColorPrimaries.Ebu3213 => CreateWeights(0.2318f, 0.096f),

            // The file contains a number that is not defined.
            _ => CreateWeights(0.2126f, 0.0722f),
        };
    }

    private static Vector3 CreateWeights(float red, float blue)
    {
        return new Vector3(red, 1 - red - blue, blue);
    }

    private static Vector128<int>[] CreateTable(Vector3 weights, int depth, SampleRange range, bool isSigned, float opacity)
    {
        const float Half = 0.5f;
        const float Scale = 1 << FractionBits;
        var table = new Vector128<int>[1 << depth];

        // The numbers are never enough for a larger picture, but a damaged one must not lead to a
        // place outside of the table.
        for (var i = 0; i < table.Length; i++)
        {
            var value = isSigned
                ? range.ReadColor(i)
                : range.ReadBrightness(i);
            var sum = new Vector4(weights * value * LargestByte, opacity) * Scale;

            // The table for the brightness also contains the half that is necessary for rounding.
            var rounding = opacity > 0
                ? Half * Scale
                : 0;
            table[i] = Vector128.ConvertToInt32((sum + new Vector4(rounding, rounding, rounding, 0)).AsVector128());
        }

        return table;
    }

    // What the smallest and the largest numbers in a plane mean
    private readonly struct SampleRange
    {
        private const float LimitedBrightness = 219;
        private const float LimitedColor = 224;
        private const float LimitedStart = 16;

        private readonly float _brightnessStart;
        private readonly float _brightnessLength;
        private readonly float _colorLength;
        private readonly float _colorCenter;
        private readonly float _maximum;

        public SampleRange(int depth, bool isFull)
        {
            float scale = 1 << (depth - SmallDepth);
            _maximum = (1 << depth) - 1;
            _colorCenter = 1 << (depth - 1);
            _brightnessStart = isFull
                ? 0
                : LimitedStart * scale;
            _brightnessLength = isFull
                ? _maximum
                : LimitedBrightness * scale;
            _colorLength = isFull
                ? _maximum
                : LimitedColor * scale;
        }

        public float ReadBrightness(int sample)
        {
            return (sample - _brightnessStart) / _brightnessLength;
        }

        public float ReadColor(int sample)
        {
            return (sample - _colorCenter) / _colorLength;
        }

        public float CreateBrightness(float value)
        {
            return Math.Clamp(MathF.Round((value * _brightnessLength) + _brightnessStart), 0, _maximum);
        }

        public float CreateColor(float value)
        {
            return Math.Clamp(MathF.Round((value * _colorLength) + _colorCenter), 0, _maximum);
        }
    }
}
