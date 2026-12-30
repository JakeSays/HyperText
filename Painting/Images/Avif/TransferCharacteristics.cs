namespace HyperText.Painting.Images.Avif;

// How the numbers of a picture relate to the light, with the numbers of the standard ITU-T H.273
internal enum TransferCharacteristics
{
    Bt709 = 1,
    Unspecified = 2,
    Gamma22 = 4,
    Gamma28 = 5,
    Bt601 = 6,
    Smpte240 = 7,
    Linear = 8,
    Srgb = 13,
    Bt2020With10Bits = 14,
    Bt2020With12Bits = 15,

    // The two functions for pictures that are brighter than white
    PerceptualQuantizer = 16,
    Smpte428 = 17,
    HybridLogGamma = 18,
}
