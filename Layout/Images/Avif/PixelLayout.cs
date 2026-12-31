namespace HyperText.Layout.Images.Avif;

// How many color samples there are for the samples of the brightness. The numbers are those of the
// decoder.
internal enum PixelLayout
{
    // Only brightness
    Gray = 0,

    // Half as many in both directions, "4:2:0"
    HalfSize = 1,

    // Half as many in each row, "4:2:2"
    HalfWidth = 2,

    // The same number, "4:4:4"
    FullSize = 3,
}
