namespace HyperText.Layout.Layers;

// What a layer consists of
internal enum PaintLayerKind
{
    Box,

    // A part of an inline element in one line
    InlineElement,

    // An inline element that is not in any line, because everything in it is absolute. Its effects
    // still apply to these boxes.
    EmptyElement,

    // The scroll bars of a box, which are above everything in it
    Scrollbars,
}
