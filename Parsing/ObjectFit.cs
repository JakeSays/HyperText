namespace HyperText.Parsing;

// How an image fills a box whose shape is different.
internal enum ObjectFit
{
    // Stretched to the size of the box.
    Fill,

    // As large as possible, but completely inside.
    Contain,

    // As small as possible, but covering the whole box.
    Cover,

    // Its own size.
    None,

    // Its own size, or the result of Contain if that is smaller.
    ScaleDown,
}
