namespace HyperText.Layout.Backgrounds;

// How the place of a background relates to its images
internal enum BackgroundAreaKind : byte
{
    // A whole box. The images fit exactly between its borders.
    Box,

    // A part of a larger background, such as a cell in a row, or the part of a box on one page
    Part,

    // The part of an inline element in one of several lines. The images relate to a single line
    // that contains all parts.
    LinePart,

    // The background of the whole document. The property "background-clip" does not have an effect
    // there.
    Document,

    // A whole sheet of paper. Neither "background-clip" nor round corners have an effect there.
    Paper,
}
