namespace HyperText.Layout.Gaps;

// The items in two lines of a flexbox do not line up, so a gap in one of the lines can overlap with
// one in the other line. Both together form a window, and a rule can only end at its edges.
internal enum GapWindow : byte
{
    None,

    Start,

    End,
}
