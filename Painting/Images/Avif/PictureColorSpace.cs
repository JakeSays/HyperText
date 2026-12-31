using System;
using System.Numerics;
using HyperText.Layout.Images.Avif;
using SkiaSharp;

namespace HyperText.Painting.Images.Avif;

// Finds what red, green and blue of a picture look like.
internal static class PictureColorSpace
{
    public static SKColorSpace Create(ColorDescription colors)
    {
        return SKColorSpace.CreateRgb(FindTransfer(colors.Transfer), FindPrimaries(colors.Primaries)) ?? SKColorSpace.CreateSrgb();
    }

    // The result is null if the profile is damaged, or if it is for another kind of colors, for
    // example those of a printer.
    public static SKColorSpace? ReadProfile(ReadOnlySpan<byte> file)
    {
        // SkiaSharp reports a damaged profile with an exception if this step is missing.
        using var profile = SKColorSpaceIccProfile.Create(file);
        return profile is null
            ? null
            : SKColorSpace.CreateIcc(profile);
    }

    // The coordinates are those of red, green, blue and white in the standard ITU-T H.273.
    public static SKColorSpaceXyz FindPrimaries(ColorPrimaries primaries)
    {
        const float EqualWhite = 1 / 3f;
        return primaries switch
        {
            ColorPrimaries.Bt709 or ColorPrimaries.Unspecified => SKColorSpaceXyz.Srgb,
            ColorPrimaries.Bt470M => CreatePrimaries(0.67f, 0.33f, 0.21f, 0.71f, 0.14f, 0.08f, 0.31f, 0.316f),
            ColorPrimaries.Bt470BG => CreatePrimaries(0.64f, 0.33f, 0.29f, 0.60f, 0.15f, 0.06f, 0.3127f, 0.329f),
            ColorPrimaries.Bt601 or ColorPrimaries.Smpte240 => CreatePrimaries(0.63f, 0.34f, 0.31f, 0.595f, 0.155f, 0.07f, 0.3127f, 0.329f),
            ColorPrimaries.Film => CreatePrimaries(0.681f, 0.319f, 0.243f, 0.692f, 0.145f, 0.049f, 0.31f, 0.316f),
            ColorPrimaries.Bt2020 => SKColorSpaceXyz.Rec2020,
            ColorPrimaries.Xyz => CreatePrimaries(1, 0, 0, 1, 0, 0, EqualWhite, EqualWhite),
            ColorPrimaries.Smpte431 => CreatePrimaries(0.68f, 0.32f, 0.265f, 0.69f, 0.15f, 0.06f, 0.314f, 0.351f),
            ColorPrimaries.DisplayP3 => SKColorSpaceXyz.DisplayP3,
            ColorPrimaries.Ebu3213 => CreatePrimaries(0.63f, 0.34f, 0.295f, 0.605f, 0.155f, 0.077f, 0.3127f, 0.329f),

            // The file contains a number that is not defined.
            _ => SKColorSpaceXyz.Srgb,
        };
    }

    // The matrix multiplies a row with three colors, and turns those with some primary colors into
    // others.
    public static Matrix4x4 CreateMatrix(SKColorSpaceXyz source, SKColorSpaceXyz target)
    {
        const int Size = 3;
        var values = SKColorSpaceXyz.Concat(target.Invert(), source).Values;
        var matrix = Matrix4x4.Identity;
        for (var row = 0; row < Size; row++)
        {
            for (var column = 0; column < Size; column++)
            {
                matrix[column, row] = values[(row * Size) + column];
            }
        }

        return matrix;
    }

    public static SKColorSpaceTransferFn FindTransfer(TransferCharacteristics transfer)
    {
        const float Gamma28 = 2.8f;
        return transfer switch
        {
            // Screens display television pictures like all others, so all browsers treat them the
            // same.
            TransferCharacteristics.Bt709
                or TransferCharacteristics.Unspecified
                or TransferCharacteristics.Bt601
                or TransferCharacteristics.Srgb
                or TransferCharacteristics.Bt2020With10Bits
                or TransferCharacteristics.Bt2020With12Bits
                or TransferCharacteristics.PerceptualQuantizer
                or TransferCharacteristics.HybridLogGamma => SKColorSpaceTransferFn.Srgb,
            TransferCharacteristics.Gamma22 => SKColorSpaceTransferFn.TwoDotTwo,
            TransferCharacteristics.Gamma28 => new SKColorSpaceTransferFn(Gamma28, 1, 0, 0, 0, 0, 0),
            TransferCharacteristics.Smpte240 => new SKColorSpaceTransferFn(2.222222222222f, 0.899626676224f, 0.100373323776f, 0.25f, 0.091286342118f, 0, 0),
            TransferCharacteristics.Linear => SKColorSpaceTransferFn.Linear,
            TransferCharacteristics.Smpte428 => new SKColorSpaceTransferFn(2.6f, 1.034080527699f, 0, 0, 0, 0, 0),

            // The file contains a number that is not defined.
            _ => SKColorSpaceTransferFn.Srgb,
        };
    }

    private static SKColorSpaceXyz CreatePrimaries(
        float redX,
        float redY,
        float greenX,
        float greenY,
        float blueX,
        float blueY,
        float whiteX,
        float whiteY)
    {
        return new SKColorSpacePrimaries(redX, redY, greenX, greenY, blueX, blueY, whiteX, whiteY).ToColorSpaceXyz();
    }
}
