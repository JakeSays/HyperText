namespace HyperText.Layout.Images.Avif;

// How brightness and color samples become red, green and blue, with the numbers of the standard
// ITU-T H.273
internal enum MatrixCoefficients
{
    // The samples already are green, blue and red.
    Identity = 0,
    Bt709 = 1,
    Unspecified = 2,
    Fcc = 4,
    Bt470BG = 5,
    Bt601 = 6,
    Smpte240 = 7,
    YCgCo = 8,
    Bt2020 = 9,

    // The primary colors determine the numbers.
    ChromaDerived = 12,

    // A variant that does not lose information
    LosslessYCgCo = 16,
}
