using System;
using System.Numerics;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Turns the numbers of a picture into the light that they stand for. The results are red, green and
// blue of the standard ITU-R BT.2020, and 1 is white.
internal sealed class LightReader
{
    // The brightness of white paper in an HDR picture, in candela per square meter
    public const float WhiteBrightness = 203;

    // The brightest light of the function "hybrid log-gamma" on a usual HDR screen
    public const float UsualPeak = 1000;

    // The brightest light of the function "perceptual quantizer"
    private const float LargestPeak = 10000;
    private const int SignalCount = 4096;

    // The light for each number
    private readonly float[] _light = new float[SignalCount];
    private readonly bool _isHybridLogGamma;
    private readonly Matrix4x4 _toWideColors;

    public LightReader(ColorDescription colors)
    {
        _isHybridLogGamma = colors.Transfer is TransferCharacteristics.HybridLogGamma;
        _toWideColors = PictureColorSpace.CreateMatrix(PictureColorSpace.FindPrimaries(colors.Primaries), SKColorSpaceXyz.Rec2020);
        var function = PictureColorSpace.FindTransfer(colors.Transfer);
        for (var i = 0; i < SignalCount; i++)
        {
            var signal = i / (SignalCount - 1f);
            _light[i] = colors.Transfer switch
            {
                TransferCharacteristics.PerceptualQuantizer => ReadPerceptualQuantizer(signal) * LargestPeak / WhiteBrightness,
                TransferCharacteristics.HybridLogGamma => ReadHybridLogGamma(signal),
                _ => function.Transform(signal),
            };
        }
    }

    public LightReader(SKColorSpace profile)
    {
        _toWideColors = PictureColorSpace.CreateMatrix(profile.ToColorSpaceXyz(), SKColorSpaceXyz.Rec2020);
        var function = profile.GetNumericalTransferFunction();
        for (var i = 0; i < SignalCount; i++)
        {
            _light[i] = function.Transform(i / (SignalCount - 1f));
        }
    }

    // The parameter contains red, green and blue between 0 and 1.
    public Vector3 ReadLight(Vector4 signals)
    {
        var light = Vector3.Transform(new Vector3(ReadLight(signals.X), ReadLight(signals.Y), ReadLight(signals.Z)), _toWideColors);
        return _isHybridLogGamma
            ? light * FindSurroundingsFactor(light)
            : light;
    }

    private float ReadLight(float signal)
    {
        return _light[(int)MathF.Round(Math.Clamp(signal, 0, 1) * (SignalCount - 1))];
    }

    // The function of the standard SMPTE ST 2084
    private static float ReadPerceptualQuantizer(float signal)
    {
        const float C1 = 107 / 128f;
        const float C2 = 2413 / 128f;
        const float C3 = 2392 / 128f;
        const float M1 = 1305 / 8192f;
        const float M2 = 2523 / 32f;
        var power = MathF.Pow(signal, 1 / M2);
        return MathF.Pow(Math.Max(power - C1, 0) / (C2 - (C3 * power)), 1 / M1);
    }

    // The function of the standard ITU-R BT.2100
    private static float ReadHybridLogGamma(float signal)
    {
        const float A = 0.17883277f;
        const float B = 0.28466892f;
        const float C = 0.55991073f;
        const float Half = 0.5f;
        const float LowerScale = 3;
        const float UpperScale = 12;
        return signal <= Half
            ? signal * signal / LowerScale
            : (MathF.Exp((signal - C) / A) + B) / UpperScale;
    }

    // A screen in a dark room has more contrast than the original. The standard ITU-R BT.2100
    // defines this for the function above.
    private static float FindSurroundingsFactor(Vector3 light)
    {
        const float RedWeight = 0.2627f;
        const float GreenWeight = 0.678f;
        const float BlueWeight = 0.0593f;
        const float Gamma = 1.2f;
        var brightness = Vector3.Dot(light, new Vector3(RedWeight, GreenWeight, BlueWeight));
        return UsualPeak / WhiteBrightness * MathF.Pow(Math.Max(brightness, 0), Gamma - 1);
    }
}
