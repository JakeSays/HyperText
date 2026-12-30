namespace HyperText.Style.Animations;

// How the values between two others are found
internal enum InterpolationKind : byte
{
    // The value jumps in the middle of the time.
    Discrete,

    // Numbers, lengths, colors, and everything that consists of these
    Usual,

    // The same, but the result is a whole number.
    Integer,

    // Lists that repeat until both have the same length
    RepeatedList,

    // The lines between columns or rows, whose lists can contain the function "repeat()"
    GapList,

    // The rows or columns of a grid, each for itself
    GridTracks,

    // Shadows, with an invisible one for each that is missing
    Shadows,

    Filters,

    Transform,

    Translation,

    Rotation,

    Scale,

    // A point with two or three coordinates
    Origin,

    // The logarithm of the relation between width and height changes evenly.
    AspectRatio,

    // The curve of a round corner
    CornerShape,

    // Two images that cover each other
    Images,

    // A visible element stays visible until the very end.
    Visibility,

    // The same for an element that is displayed. Transitions need the word "allow-discrete" for it.
    Display,

    // A color or a reference to a gradient
    Paint,

    // Two palettes of a font with colors
    FontPalette,

    // The word "normal" counts as an angle of zero.
    FontStyle,

    // How much of the brightness of a screen an image can use
    DynamicRange,
}
