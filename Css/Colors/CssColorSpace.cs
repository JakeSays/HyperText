namespace HyperText.Css.Colors;

// The meaning of the numbers in a color.
internal enum CssColorSpace : byte
{
    // The function "rgb()" with channels from 0 to 255. The function "color()" has the others up to
    // "XyzD65".
    Rgb,

    Srgb,
    SrgbLinear,
    DisplayP3,
    DisplayP3Linear,
    A98Rgb,
    ProphotoRgb,
    Rec2020,
    XyzD50,
    XyzD65,

    Lab,
    Oklab,
    Lch,
    Oklch,
    Hsl,
    Hwb,
}
