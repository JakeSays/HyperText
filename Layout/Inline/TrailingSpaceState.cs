namespace HyperText.Layout.Inline;

// What is known about spaces at the end of a line while the line grows.
internal enum TrailingSpaceState : byte
{
    // The line is empty, so spaces disappear.
    Leading,

    // The line does not end with a space.
    None,

    // The end of the line changed, and nobody has looked at it yet.
    Unknown,

    // The line ends with a space that disappears if the line really ends there.
    Collapsible,

    // That space is already removed.
    Collapsed,

    // The line ends with a space that stays there.
    Preserved,
}
