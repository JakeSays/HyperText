namespace HyperText.Css.Properties;

// The sides, directions and corners of a box. The first ones are always at the same place. For all
// others, the place depends on the direction of the text.
internal enum CssLogicalSide : byte
{
    Top,
    Right,
    Bottom,
    Left,
    Horizontal,
    Vertical,
    TopLeft,
    TopRight,
    BottomRight,
    BottomLeft,

    // The start and the end of a block and of a line
    BlockStart,
    BlockEnd,
    InlineStart,
    InlineEnd,
    Block,
    Inline,

    // The first word is the end of the block direction, and the second one that of the line
    // direction.
    StartStart,
    StartEnd,
    EndStart,
    EndEnd,
}
