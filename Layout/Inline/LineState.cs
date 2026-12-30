namespace HyperText.Layout.Inline;

internal enum LineState : byte
{
    // The line still has room.
    Continue,

    // The line is full, but the spaces and end tags that follow still belong to it.
    Trailing,

    // The line is too wide, and ends at the first opportunity.
    Overflow,

    Done,
}
