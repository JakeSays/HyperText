namespace HyperText.Layout.Blocks;

// Where the content of a block or table cell is, if the box is higher than its content.
internal enum ContentAlignment
{
    Start,

    // The first line is beside the first lines of the other cells in the row.
    Baseline,

    // The safe variants never move content above the start of the box.
    SafeCenter,
    UnsafeCenter,
    SafeEnd,
    UnsafeEnd,
}
