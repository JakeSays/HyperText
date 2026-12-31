namespace HyperText.Painting.Display;

// How a layer changes what is behind it.
internal enum PaintBlendMode : byte
{
    Normal,

    // Keeps only what is behind the visible parts of the layer.
    Mask,

    // The next modes combine the layers of a mask. The source is the new layer, and the destination
    // is everything below.
    Clear,
    Copy,
    SourceIn,
    SourceOut,
    SourceAtop,
    DestinationOver,
    DestinationOut,
    DestinationAtop,
    ExclusiveOr,
    Multiply,
    Screen,
    Overlay,
    Darken,
    Lighten,
    ColorDodge,
    ColorBurn,
    HardLight,
    SoftLight,
    Difference,
    Exclusion,
    Hue,
    Saturation,
    Color,
    Luminosity,
    Add,
}
