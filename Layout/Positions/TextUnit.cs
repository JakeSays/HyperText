namespace HyperText.Layout.Positions;

// How much of a text a single step of the selection contains.
internal enum TextUnit : byte
{
    Letter,
    Word,

    // Everything between two line breaks, whether the lines wrap or not
    Paragraph,
}
