namespace HyperText.Style.Selectors;

// The parts of a scroll bar. Besides the usual two buttons, a style sheet can display two more, so
// that both are at the same end.
internal enum ScrollbarPart
{
    None,

    // Everything together
    Bar,
    StartBackButton,
    StartForwardButton,

    // The way of the thumb, which consists of the two parts beside the thumb
    Track,
    BackTrack,
    Thumb,
    ForwardTrack,
    EndBackButton,
    EndForwardButton,
}
