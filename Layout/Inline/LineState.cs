namespace Std.Html.Layout.Inline;

internal enum LineState : byte
{
    // The line still has room.
    Continue,

    // The line is full, but takes the spaces and end tags that follow.
    Trailing,

    // The line is too wide, and ends at the first opportunity.
    Overflow,

    Done,
}
